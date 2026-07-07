using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ProductCatalogService.Configuration;
using ProductCatalogService.DAL.Interface;
using ProductCatalogService.Models;

namespace ProductCatalogService.DAL
{
    public class GiftDAL : IGiftDAL
    {
        private readonly IMongoCollection<Gift> _collection;
        private readonly IDistributedCache _cache;
        private readonly ILogger<GiftDAL> _logger;

        // Cache-aside: short TTL rather than write-triggered invalidation,
        // because ProductCatalogService has no write endpoint of its own
        // (writes still live in the monolith, in a separate database) — see
        // docs/phase-4-messaging-saga-cache.md for the full reasoning.
        private static readonly DistributedCacheEntryOptions CacheOptions = new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        };

        private const string AllGiftsCacheKey = "gifts:all";
        private static string GiftCacheKey(int id) => $"gift:{id}";

        public GiftDAL(IOptions<MongoSettings> settings, IDistributedCache cache, ILogger<GiftDAL> logger)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _collection = database.GetCollection<Gift>(settings.Value.CollectionName);
            _cache = cache;
            _logger = logger;
        }

        public async Task<List<Gift>> Get()
        {
            var cached = await _cache.GetStringAsync(AllGiftsCacheKey);

            if (cached != null)
            {
                _logger.LogInformation("Cache HIT for {CacheKey}", AllGiftsCacheKey);
                return JsonSerializer.Deserialize<List<Gift>>(cached) ?? new List<Gift>();
            }

            _logger.LogInformation("Cache MISS for {CacheKey}", AllGiftsCacheKey);

            var gifts = await _collection.Find(_ => true).ToListAsync();

            await _cache.SetStringAsync(AllGiftsCacheKey, JsonSerializer.Serialize(gifts), CacheOptions);

            return gifts;
        }

        public async Task<Gift?> Get(int id)
        {
            var cacheKey = GiftCacheKey(id);
            var cached = await _cache.GetStringAsync(cacheKey);

            if (cached != null)
            {
                _logger.LogInformation("Cache HIT for {CacheKey}", cacheKey);
                return JsonSerializer.Deserialize<Gift>(cached);
            }

            _logger.LogInformation("Cache MISS for {CacheKey}", cacheKey);

            var gift = await _collection.Find(g => g.Id == id).FirstOrDefaultAsync();

            if (gift != null)
                await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(gift), CacheOptions);

            return gift;
        }

        // Mongo has no schema migrations — this is the equivalent "safe startup
        // migration" for a document store: seed only if the collection is empty.
        public async Task SeedIfEmptyAsync()
        {
            var existingCount = await _collection.CountDocumentsAsync(FilterDefinition<Gift>.Empty);

            if (existingCount > 0)
                return;

            var seedGifts = new List<Gift>
            {
                new()
                {
                    Id = 1,
                    Name = "Weekend Getaway",
                    Description = "A relaxing weekend trip for two",
                    Price = 50,
                    AvailableTickets = 10,
                    ImageUrl = "",
                    Category = Gift.GiftCategory.Vacation,
                    SponsorName = "Demo Sponsor",
                    Attributes = new Dictionary<string, string>
                    {
                        ["Destination"] = "Mountain Resort",
                        ["Nights"] = "2"
                    }
                },
                new()
                {
                    Id = 2,
                    Name = "Home Theater System",
                    Description = "5.1 surround sound system",
                    Price = 75,
                    AvailableTickets = 5,
                    ImageUrl = "",
                    Category = Gift.GiftCategory.Furniture,
                    SponsorName = "Demo Sponsor",
                    Attributes = new Dictionary<string, string>
                    {
                        ["Material"] = "Wood/Metal",
                        ["Warranty"] = "2 years"
                    }
                },
                new()
                {
                    Id = 3,
                    Name = "Mountain Bike",
                    Description = "All-terrain mountain bike",
                    Price = 60,
                    AvailableTickets = 8,
                    ImageUrl = "",
                    Category = Gift.GiftCategory.Other,
                    SponsorName = "Demo Sponsor",
                    Attributes = new Dictionary<string, string>
                    {
                        ["FrameSize"] = "Medium",
                        ["Color"] = "Black"
                    }
                }
            };

            await _collection.InsertManyAsync(seedGifts);
        }
    }
}
