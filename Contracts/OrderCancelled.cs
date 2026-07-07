namespace Contracts
{
    // Published by OrderService after InventoryRejected (compensation).
    // Final "failure" status. Consumed by NotificationService.
    public record OrderCancelled(int OrderId, int UserId, int GiftId, int Quantity, string Reason, Guid CorrelationId);
}
