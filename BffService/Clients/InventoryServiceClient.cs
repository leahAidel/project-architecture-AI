using System.Net;
using System.Net.Http.Json;
using BffService.Models.External;

namespace BffService.Clients
{
    // Calls InventoryService directly on the internal network — single
    // instance, no load balancing needed for this call.
    public class InventoryServiceClient : IInventoryServiceClient
    {
        private readonly HttpClient _httpClient;

        public InventoryServiceClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<InventoryResponse?> GetInventory(int giftId)
        {
            var response = await _httpClient.GetAsync($"api/inventory/{giftId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<InventoryResponse>();
        }
    }
}
