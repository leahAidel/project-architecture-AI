using Microsoft.EntityFrameworkCore;
using OrderService.DAL.Interface;
using OrderService.Models;

namespace OrderService.DAL
{
    public class OrderDAL : IOrderDAL
    {
        private readonly OrderDbContext _dbContext;

        public OrderDAL(OrderDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Order>> Get()
        {
            return await _dbContext.Orders
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Order?> Get(int id)
        {
            return await _dbContext.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<Order> Create(Order order)
        {
            await _dbContext.Orders.AddAsync(order);
            await _dbContext.SaveChangesAsync();
            return order;
        }

        public async Task UpdateStatus(int id, OrderStatus status)
        {
            var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return;

            order.Status = status;
            await _dbContext.SaveChangesAsync();
        }
    }
}
