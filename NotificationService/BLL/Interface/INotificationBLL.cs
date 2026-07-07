using NotificationService.Models;
using NotificationService.Models.DTO;

namespace NotificationService.BLL.Interface
{
    public interface INotificationBLL
    {
        Task<NotificationLog> CreateTestNotification(CreateNotificationRequestDTO request);
        Task<List<NotificationLog>> Get();
        Task<NotificationLog?> Get(string id);

        // Returns false if this (orderId, type) was already recorded — the
        // idempotency guard for saga-driven notifications.
        Task<bool> CreateSagaNotification(int orderId, string type, string recipient, string subject, string message);
    }
}
