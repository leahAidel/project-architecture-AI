namespace InventoryService.Models.DTO
{
    // Read-only response shape for inventory visibility endpoints.
    public class InventoryDTO
    {
        public int GiftId { get; set; }
        public int AvailableTickets { get; set; }
    }
}
