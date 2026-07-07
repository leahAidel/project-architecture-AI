namespace Contracts
{
    // Published by OrderService when a new order is created (Status: Pending).
    // Consumed by InventoryService to attempt a reservation.
    public record OrderPlaced(int OrderId, int UserId, int GiftId, int Quantity, Guid CorrelationId);
}
