using Microsoft.EntityFrameworkCore;
using InventoryService.DAL.Interface;
using InventoryService.Models;

namespace InventoryService.DAL
{
    public class InventoryDAL : IInventoryDAL
    {
        private readonly InventoryDbContext _dbContext;

        public InventoryDAL(InventoryDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<InventoryItem?> Get(int giftId)
        {
            return await _dbContext.InventoryItems
                .AsNoTracking()
                .FirstOrDefaultAsync(i => i.GiftId == giftId);
        }

        public async Task<InventoryReservation?> GetReservation(int orderId)
        {
            return await _dbContext.InventoryReservations
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.OrderId == orderId);
        }

        // Decrement + ledger insert commit together in one SaveChangesAsync —
        // same atomicity pattern as the monolith's original purchase flow.
        public async Task<InventoryReservation> ReserveOrReject(int orderId, int giftId, int quantity)
        {
            var item = await _dbContext.InventoryItems.FirstOrDefaultAsync(i => i.GiftId == giftId);

            var outcome = (item != null && item.AvailableTickets >= quantity)
                ? ReservationOutcome.Reserved
                : ReservationOutcome.Rejected;

            if (outcome == ReservationOutcome.Reserved)
            {
                item!.AvailableTickets -= quantity;
            }

            var reservation = new InventoryReservation
            {
                OrderId = orderId,
                GiftId = giftId,
                Quantity = quantity,
                Outcome = outcome
            };

            await _dbContext.InventoryReservations.AddAsync(reservation);
            await _dbContext.SaveChangesAsync();

            return reservation;
        }
    }
}
