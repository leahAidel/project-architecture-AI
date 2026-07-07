using System.Net;
using System.Net.Http.Json;

namespace OrderService.Clients
{
    // Looks up the gift name to snapshot on a new order. Calls ProductCatalogService
    // through the Gateway — it runs as 2 load-balanced replicas with no single
    // internal hostname, so this reuses the Gateway's round robin instead of
    // re-implementing load balancing here (same reasoning as BffService).
    public class ProductCatalogClient : IProductCatalogClient
    {
        private class GiftResponse
        {
            public string? Name { get; set; }
        }

        private readonly HttpClient _httpClient;

        public ProductCatalogClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<string?> GetGiftName(int giftId)
        {
            var response = await _httpClient.GetAsync($"api/gifts/{giftId}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            var gift = await response.Content.ReadFromJsonAsync<GiftResponse>();
            return gift?.Name;
        }
    }
}
