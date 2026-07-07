namespace ProductCatalogService.Models.DTO
{
    // Read-only response shape for catalog endpoints. Unlike the monolith's
    // GiftDTO (a write DTO with validation attributes), this is output-only.
    public class GiftDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Price { get; set; }
        public int AvailableTickets { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? SponsorName { get; set; }
        public Dictionary<string, string>? Attributes { get; set; }
    }
}
