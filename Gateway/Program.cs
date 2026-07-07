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

// All client traffic enters here — routing only. Aggregation logic lives in
// the BFF, not the gateway (see docs/phase-3-gateway-bff.md).
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

// Correlation ID: the Gateway is the entry point, so it mints the id for the
// whole journey (unless the caller already supplied one). Set on the request
// so YARP forwards it to whichever service the route targets (see
// docs/phase-5-observability.md).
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

app.MapGet("/health", () => Results.Ok("Gateway is running"));

app.MapReverseProxy();

app.Run();
