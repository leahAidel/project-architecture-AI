using NotificationService.Models;

namespace NotificationService.DAL.Interface
{
    public interface INotificationDAL
    {
        Task Add(NotificationLog log);

        // Returns false if a log for this (OrderId, Type) already exists —
        // the idempotency guard for saga-driven notifications.
        Task<bool> AddIdempotent(NotificationLog log);
        Task<List<NotificationLog>> Get();
        Task<NotificationLog?> Get(string id);
        Task EnsureIndexesAsync();
    }
}
