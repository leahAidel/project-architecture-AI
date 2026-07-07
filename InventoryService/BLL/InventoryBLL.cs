using InventoryService.BLL.Interface;
using InventoryService.DAL.Interface;
using InventoryService.Models;
using InventoryService.Models.DTO;
using Microsoft.Extensions.Logging;

namespace InventoryService.BLL
{
    public class InventoryBLL : IInventoryBLL
    {
        private readonly IInventoryDAL _inventoryDAL;
        private readonly ILogger<InventoryBLL> _logger;

        public InventoryBLL(IInventoryDAL inventoryDAL, ILogger<InventoryBLL> logger)
        {
            _inventoryDAL = inventoryDAL;
            _logger = logger;
        }

        public async Task<InventoryItem?> Get(int giftId) => await _inventoryDAL.Get(giftId);

        public async Task<InventoryValidationResponseDTO> Validate(int giftId, int requestedQuantity)
        {
            if (requestedQuantity <= 0)
                throw new ArgumentException("RequestedQuantity must be greater than 0");

            var item = await _inventoryDAL.Get(giftId);

            if (item == null)
                throw new KeyNotFoundException("Gift not found");

            return new InventoryValidationResponseDTO
            {
                GiftId = item.GiftId,
                RequestedQuantity = requestedQuantity,
                AvailableTickets = item.AvailableTickets,
                IsAvailable = item.AvailableTickets >= requestedQuantity
            };
        }

        // Idempotency: if an OrderId already has a reservation ledger entry,
        // this is a duplicate/redelivered OrderPlaced message — replay the
        // stored outcome instead of checking/decrementing stock again.
        public async Task<InventoryReservation> ReserveOrReject(int orderId, int giftId, int quantity)
        {
            var existing = await _inventoryDAL.GetReservation(orderId);

            if (existing != null)
            {
                _logger.LogWarning(
                    "Duplicate OrderPlaced ignored for OrderId {OrderId} — replaying stored outcome {Outcome}",
                    orderId, existing.Outcome);

                return existing;
            }

            var reservation = await _inventoryDAL.ReserveOrReject(orderId, giftId, quantity);

            _logger.LogInformation(
                "OrderId {OrderId}, GiftId {GiftId}, Quantity {Quantity} -> {Outcome}",
                orderId, giftId, quantity, reservation.Outcome);

            return reservation;
        }
    }
}
