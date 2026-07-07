using MongoDB.Bson.Serialization.Attributes;

namespace ProductCatalogService.Models
{
    // Mongo document for ProductCatalogService's own store (ProductCatalogServiceDb).
    // SponsorName is embedded/denormalized instead of a separate Sponsor collection +
    // relational join — the natural document-model way to model display-only data.
    // Attributes demonstrates the document model's other main strength: different
    // gift categories can carry different extra fields without a schema migration.
    public class Gift
    {
        // Plain int business key used as Mongo's _id (not an ObjectId) so the
        // API response shape (numeric "id") never had to change.
        [BsonId]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Price { get; set; }
        public int AvailableTickets { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public GiftCategory Category { get; set; }
        public string SponsorName { get; set; } = string.Empty;
        public Dictionary<string, string> Attributes { get; set; } = new();

        public enum GiftCategory
        {
            Vacation = 1,
            Furniture = 2,
            Clothing = 3,
            Toys = 4,
            Beauty = 5,
            Other = 6,
            Car = 7
        }
    }
}
