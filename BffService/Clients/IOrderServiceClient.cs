using BffService.Models.External;

namespace BffService.Clients
{
    public interface IOrderServiceClient
    {
        Task<OrderResponse?> GetOrder(int id);
    }
}
