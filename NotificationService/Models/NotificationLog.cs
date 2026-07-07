using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace NotificationService.Models
{
    public class NotificationLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        public string Type { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Status { get; set; } = string.Empty;

        // Set only for saga-driven notifications (OrderConfirmed/OrderCancelled).
        // A unique index on (OrderId, Type) is the idempotency guard against
        // duplicate/redelivered messages — see docs/phase-4-messaging-saga-cache.md.
        public int? OrderId { get; set; }
    }
}
