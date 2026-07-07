namespace BffService.Models.External
{
    // Mirrors ProductCatalogService's GET /api/gifts/{id} response shape.
    public class GiftResponse
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Price { get; set; }
        public int AvailableTickets { get; set; }
        public string? ImageUrl { get; set; }
        public string? Category { get; set; }
        public string? SponsorName { get; set; }
        public Dictionary<string, string>? Attributes { get; set; }
    }
}
