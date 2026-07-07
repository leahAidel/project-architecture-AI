namespace OrderService.Models.DTO
{
    // Read-only response shape for order visibility endpoints.
    public class OrderDTO
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int GiftId { get; set; }
        public string? GiftName { get; set; }
        public int Quantity { get; set; }
        public string? Status { get; set; }
    }
}
