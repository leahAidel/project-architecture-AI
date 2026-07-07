namespace Contracts
{
    // Published by OrderService after InventoryReserved. Final "success" status.
    // Consumed by NotificationService.
    public record OrderConfirmed(int OrderId, int UserId, int GiftId, int Quantity, Guid CorrelationId);
}
