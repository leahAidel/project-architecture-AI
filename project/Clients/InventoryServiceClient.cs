using System.Net;
using System.Net.Http.Json;
using project.Models.DTO;

namespace project.Clients
{
    public class InventoryServiceClient : IInventoryServiceClient
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<InventoryServiceClient> _logger;

        public InventoryServiceClient(HttpClient httpClient, ILogger<InventoryServiceClient> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task ValidateAvailability(int giftId, int quantity)
        {
            HttpResponseMessage response;

            try
            {
                response = await _httpClient.PostAsJsonAsync("api/inventory/validate", new
                {
                    GiftId = giftId,
                    RequestedQuantity = quantity
                });
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "InventoryService unreachable during validation. GiftId: {GiftId}, Quantity: {Quantity}. Falling back to monolith-only validation.",
                    giftId, quantity);
                return;
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new InvalidOperationException("Gift not found by InventoryService");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                var message = await response.Content.ReadAsStringAsync();
                throw new ArgumentException(string.IsNullOrWhiteSpace(message) ? "Invalid inventory validation request" : message);
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "InventoryService returned unexpected status {StatusCode} during validation. GiftId: {GiftId}, Quantity: {Quantity}. Falling back to monolith-only validation.",
                    response.StatusCode, giftId, quantity);
                return;
            }

            var result = await response.Content.ReadFromJsonAsync<InventoryValidationResponseDTO>();

            if (result != null && !result.IsAvailable)
            {
                throw new InvalidOperationException("Not enough tickets available for this gift");
            }
        }
    }
}
