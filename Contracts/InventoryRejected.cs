namespace Contracts
{
    // Published by InventoryService when stock was insufficient.
    // Consumed by OrderService to compensate (cancel the order).
    public record InventoryRejected(int OrderId, int GiftId, int Quantity, string Reason, Guid CorrelationId);
}
