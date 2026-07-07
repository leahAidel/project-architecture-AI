using Microsoft.EntityFrameworkCore;
using InventoryService.Models;

namespace InventoryService.DAL
{
    // Owns its own database (InventoryServiceDb) — no longer points at the
    // monolith's shared database (per Phase 2 database-per-service migration).
    public class InventoryDbContext : DbContext
    {
        public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
            : base(options)
        {
        }

        public DbSet<InventoryItem> InventoryItems { get; set; }
        public DbSet<InventoryReservation> InventoryReservations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<InventoryItem>()
                .HasIndex(i => i.GiftId)
                .IsUnique();

            modelBuilder.Entity<InventoryReservation>()
                .HasIndex(r => r.OrderId)
                .IsUnique();

            modelBuilder.Entity<InventoryItem>().HasData(
                new InventoryItem { Id = 1, GiftId = 1, AvailableTickets = 10 },
                new InventoryItem { Id = 2, GiftId = 2, AvailableTickets = 5 },
                new InventoryItem { Id = 3, GiftId = 3, AvailableTickets = 8 }
            );
        }
    }
}
