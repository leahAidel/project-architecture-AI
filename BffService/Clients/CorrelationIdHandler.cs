namespace BffService.Clients
{
    // Copies the current request's correlation id onto outgoing HttpClient
    // calls (OrderService, InventoryService, and the Gateway), so it survives
    // every hop the BFF makes (see docs/phase-5-observability.md).
    public class CorrelationIdHandler : DelegatingHandler
    {
        private const string CorrelationIdHeader = "X-Correlation-Id";
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CorrelationIdHandler(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var correlationId = _httpContextAccessor.HttpContext?.Items["CorrelationId"] as string;

            if (!string.IsNullOrEmpty(correlationId))
            {
                request.Headers.Remove(CorrelationIdHeader);
                request.Headers.Add(CorrelationIdHeader, correlationId);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
