namespace BffService.Models.External
{
    // Mirrors InventoryService's GET /api/inventory/{giftId} response shape.
    public class InventoryResponse
    {
        public int GiftId { get; set; }
        public int AvailableTickets { get; set; }
    }
}
