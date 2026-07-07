namespace BffService.Models.External
{
    // Mirrors OrderService's GET /api/orders/{id} response shape.
    public class OrderResponse
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int GiftId { get; set; }
        public string? GiftName { get; set; }
    }
}
