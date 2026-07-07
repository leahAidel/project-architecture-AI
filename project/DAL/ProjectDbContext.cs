using Microsoft.EntityFrameworkCore;
using project.Models;

namespace project.DAL
{
    public class ProjectDbContext: DbContext
    {
        public ProjectDbContext(DbContextOptions<ProjectDbContext> options):
            base(options)
        {
            
        }
        public DbSet<Sponsor> Sponsors { get; set; }
        public DbSet<Gift> Gifts { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Card> Cards { get; set; }
        public DbSet<BasketItem> BasketItems { get; set; }
        public DbSet<Raffle> Raffles { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>(entity =>
            {
                // אימייל ייחודי
                entity.HasIndex(u => u.Email)
                      .IsUnique();

                // שמירת Role כמחרוזת
                entity.Property(u => u.Role)
                      .HasConversion<string>();
            });

            modelBuilder.Entity<Card>()
                .HasOne(c => c.Gift)
                .WithMany(g => g.Cards)
                .HasForeignKey(c => c.GiftId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<BasketItem>()
                .HasIndex(b => new { b.UserId, b.GiftId })
                .IsUnique();

            modelBuilder.Entity<Raffle>()
                .HasOne(r => r.gift)
                .WithMany(g => g.Winners)
                .HasForeignKey(r => r.GiftId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
