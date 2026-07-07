namespace OrderService.Models.DTO
{
    public class PlaceOrderRequestDTO
    {
        public int UserId { get; set; }
        public int GiftId { get; set; }
        public int Quantity { get; set; }
    }
}
