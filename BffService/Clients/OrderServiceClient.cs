using System.Net;
using System.Net.Http.Json;
using BffService.Models.External;

namespace BffService.Clients
{
    // Calls OrderService directly on the internal network — it's a single
    // instance, so no load balancing is needed for this call.
    public class OrderServiceClient : IOrderServiceClient
    {
        private readonly HttpClient _httpClient;

        public OrderServiceClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<OrderResponse?> GetOrder(int id)
        {
            var response = await _httpClient.GetAsync($"api/orders/{id}");

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<OrderResponse>();
        }
    }
}
