using Microsoft.EntityFrameworkCore;
using OrderService.Models;

namespace OrderService.DAL
{
    // Owns its own database (OrderServiceDb) — no longer points at the
    // monolith's shared database (per Phase 2 database-per-service migration).
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options)
            : base(options)
        {
        }

        public DbSet<Order> Orders { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Order>().HasData(
                new Order
                {
                    Id = 1, UserId = 2, GiftId = 1, GiftName = "Weekend Getaway",
                    Quantity = 1, Status = OrderStatus.Confirmed,
                    CorrelationId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Order
                {
                    Id = 2, UserId = 2, GiftId = 1, GiftName = "Weekend Getaway",
                    Quantity = 1, Status = OrderStatus.Confirmed,
                    CorrelationId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                },
                new Order
                {
                    Id = 3, UserId = 3, GiftId = 2, GiftName = "Spa Day",
                    Quantity = 1, Status = OrderStatus.Confirmed,
                    CorrelationId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}
