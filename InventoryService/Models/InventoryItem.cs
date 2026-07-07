namespace InventoryService.Models
{
    // Owned entity for InventoryService's own database (InventoryServiceDb).
    // GiftId is a plain reference to a ProductCatalogService/monolith gift —
    // no FK/navigation, since InventoryService no longer stores any gift data.
    public class InventoryItem
    {
        public int Id { get; set; }
        public int GiftId { get; set; }
        public int AvailableTickets { get; set; }
    }
}
