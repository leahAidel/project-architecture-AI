using OrderService.Models;

namespace OrderService.DAL.Interface
{
    public interface IOrderDAL
    {
        Task<List<Order>> Get();
        Task<Order?> Get(int id);
        Task<Order> Create(Order order);
        Task UpdateStatus(int id, OrderStatus status);
    }
}
