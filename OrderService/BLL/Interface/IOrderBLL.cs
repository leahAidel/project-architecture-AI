using OrderService.Models;

namespace OrderService.BLL.Interface
{
    public interface IOrderBLL
    {
        Task<List<Order>> Get();
        Task<Order?> Get(int id);
        Task<Order> PlaceOrder(int userId, int giftId, string giftName, int quantity, Guid correlationId);
        Task<bool> ConfirmOrder(int orderId);
        Task<bool> CancelOrder(int orderId);
        Task RepublishOrderPlaced(int orderId);
    }
}
