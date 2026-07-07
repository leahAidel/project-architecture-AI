using Microsoft.OpenApi.Models;
using ProductCatalogService.BLL;
using ProductCatalogService.BLL.Interface;
using ProductCatalogService.Configuration;
using ProductCatalogService.DAL;
using ProductCatalogService.DAL.Interface;
using Serilog;
using Serilog.Context;

var builder = WebApplication.CreateBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(
        Path.Combine(Directory.GetCurrentDirectory(), "Logs", "log-.txt"),
        rollingInterval: RollingInterval.Day,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level}] {Message}{NewLine}{Exception}")
    .WriteTo.Seq(builder.Configuration["Seq:Url"] ?? "http://localhost:5341")
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.

builder.Services.AddControllers();

// Owns its own database (ProductCatalogServiceDb) — MongoDB document store.
// A catalog with varying attributes per gift category is a natural fit for a
// document model (see docs/adr/ADR-003-Polyglot-Persistence.md).
builder.Services.Configure<MongoSettings>(builder.Configuration.GetSection("MongoSettings"));
builder.Services.AddSingleton<IGiftDAL, GiftDAL>();
builder.Services.AddSingleton<IGiftBLL, GiftBLL>();

// Redis distributed cache — cache-aside pattern in GiftDAL, TTL-based
// invalidation (see docs/phase-4-messaging-saga-cache.md).
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"];
    options.InstanceName = "productcatalog:";
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ProductCatalogService",
        Version = "v1"
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<IGiftDAL>().SeedIfEmptyAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Identifies which replica served the request — proves load balancing across
// the 2 ProductCatalogService instances (see docs/phase-3-gateway-bff.md).
var instanceName = builder.Configuration["INSTANCE_NAME"] ?? Environment.MachineName;
app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Served-By"] = instanceName;
        return Task.CompletedTask;
    });
    await next();
});

app.UseHttpsRedirection();

// Correlation ID: reuse the incoming id (from the Gateway) if present, else
// mint one. See docs/phase-5-observability.md.
const string correlationIdHeader = "X-Correlation-Id";
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers.TryGetValue(correlationIdHeader, out var existing) && !string.IsNullOrWhiteSpace(existing)
        ? existing.ToString()
        : Guid.NewGuid().ToString();

    context.Request.Headers[correlationIdHeader] = correlationId;
    context.Items["CorrelationId"] = correlationId;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers[correlationIdHeader] = correlationId;
        return Task.CompletedTask;
    });

    using (LogContext.PushProperty("CorrelationId", correlationId))
    {
        await next();
    }
});

app.UseSerilogRequestLogging();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/health", () => Results.Ok("ProductCatalogService is running"));

app.Run();
