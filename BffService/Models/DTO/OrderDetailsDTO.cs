namespace BffService.Models.DTO
{
    // Aggregated response combining OrderService + ProductCatalogService + InventoryService.
    // Aggregation logic lives entirely here in the BFF, not in the Gateway.
    public class OrderDetailsDTO
    {
        public int OrderId { get; set; }
        public int UserId { get; set; }
        public int GiftId { get; set; }

        // From OrderService (its own snapshot)
        public string? OrderGiftName { get; set; }

        // From ProductCatalogService (current catalog data, via the Gateway's
        // load-balanced route)
        public string? CatalogGiftName { get; set; }
        public string? Description { get; set; }
        public int? Price { get; set; }
        public string? Category { get; set; }
        public string? SponsorName { get; set; }
        public Dictionary<string, string>? Attributes { get; set; }

        // From InventoryService (current availability)
        public int? CurrentAvailableTickets { get; set; }
    }
}
