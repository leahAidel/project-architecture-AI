namespace Contracts
{
    // Published by InventoryService when stock was sufficient and reserved.
    // Consumed by OrderService to confirm the order.
    public record InventoryReserved(int OrderId, int GiftId, int Quantity, Guid CorrelationId);
}
