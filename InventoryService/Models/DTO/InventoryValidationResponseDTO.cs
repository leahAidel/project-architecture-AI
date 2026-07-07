namespace InventoryService.Models.DTO
{
    public class InventoryValidationResponseDTO
    {
        public int GiftId { get; set; }
        public int RequestedQuantity { get; set; }
        public int AvailableTickets { get; set; }
        public bool IsAvailable { get; set; }
    }
}
