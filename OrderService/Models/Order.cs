namespace OrderService.Models
{
    public enum OrderStatus
    {
        Pending = 1,
        Confirmed = 2,
        Cancelled = 3
    }

    // Owned entity for OrderService's own database (OrderServiceDb).
    // GiftName is a snapshot taken at order time so OrderService doesn't need
    // to join/call ProductCatalogService just to display an order.
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int GiftId { get; set; }
        public string GiftName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        // Ties every saga message for this order together across services and
        // the broker — the same id is carried on OrderPlaced, InventoryReserved/
        // Rejected, and OrderConfirmed/Cancelled.
        public Guid CorrelationId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
