using System.Net;
using System.Net.Http.Json;
using BffService.Models.External;

namespace BffService.Clients
{
    // Calls ProductCatalogService through the Gateway rather than directly —
    // ProductCatalogService runs as two load-balanced replicas with no single
    // internal hostname, so the BFF reuses the Gateway's YARP round-robin
    // cluster instead of re-implementing load balancing itself.
    public class ProductCatalogClient : IProductCatalogClient
    {
        private readonly HttpClient _httpClient;

        public ProductCatalogClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<GiftResponse?> GetGift(int id)
        {
            var response = await _httpClient.GetAsync($"api/gifts/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<GiftResponse>();
        }
    }
}
