using Microsoft.Extensions.Options;
using MongoDB.Driver;
using NotificationService.Configuration;
using NotificationService.DAL.Interface;
using NotificationService.Models;

namespace NotificationService.DAL
{
    public class NotificationDAL : INotificationDAL
    {
        private readonly IMongoCollection<NotificationLog> _collection;

        public NotificationDAL(IOptions<MongoSettings> settings)
        {
            var client = new MongoClient(settings.Value.ConnectionString);
            var database = client.GetDatabase(settings.Value.DatabaseName);
            _collection = database.GetCollection<NotificationLog>(settings.Value.CollectionName);
        }

        public async Task Add(NotificationLog log)
        {
            await _collection.InsertOneAsync(log);
        }

        public async Task<bool> AddIdempotent(NotificationLog log)
        {
            try
            {
                await _collection.InsertOneAsync(log);
                return true;
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                return false;
            }
        }

        public async Task<List<NotificationLog>> Get()
        {
            return await _collection.Find(_ => true).ToListAsync();
        }

        public async Task<NotificationLog?> Get(string id)
        {
            return await _collection.Find(n => n.Id == id).FirstOrDefaultAsync();
        }

        // Mongo has no schema migrations — indexes are ensured at startup instead.
        // Partial: only applies when OrderId is present, so the existing
        // manual test notifications (no OrderId) never collide.
        public async Task EnsureIndexesAsync()
        {
            var indexKeys = Builders<NotificationLog>.IndexKeys
                .Ascending(n => n.OrderId)
                .Ascending(n => n.Type);

            var indexOptions = new CreateIndexOptions<NotificationLog>
            {
                Unique = true,
                PartialFilterExpression = Builders<NotificationLog>.Filter.Exists(n => n.OrderId)
            };

            await _collection.Indexes.CreateOneAsync(new CreateIndexModel<NotificationLog>(indexKeys, indexOptions));
        }
    }
}
