using NotificationService.BLL.Interface;
using NotificationService.DAL.Interface;
using NotificationService.Models;
using NotificationService.Models.DTO;

namespace NotificationService.BLL
{
    public class NotificationBLL : INotificationBLL
    {
        private readonly INotificationDAL _notificationDAL;
        private readonly ILogger<NotificationBLL> _logger;

        public NotificationBLL(INotificationDAL notificationDAL, ILogger<NotificationBLL> logger)
        {
            _notificationDAL = notificationDAL;
            _logger = logger;
        }

        // Creates a log record only — does not send any real email/SMS.
        public async Task<NotificationLog> CreateTestNotification(CreateNotificationRequestDTO request)
        {
            var log = new NotificationLog
            {
                Type = request.Type,
                Recipient = request.Recipient,
                Subject = request.Subject,
                Message = request.Message,
                CreatedAt = DateTime.UtcNow,
                Status = "Created"
            };

            await _notificationDAL.Add(log);

            return log;
        }

        public async Task<List<NotificationLog>> Get() => await _notificationDAL.Get();

        public async Task<NotificationLog?> Get(string id) => await _notificationDAL.Get(id);

        public async Task<bool> CreateSagaNotification(int orderId, string type, string recipient, string subject, string message)
        {
            var log = new NotificationLog
            {
                OrderId = orderId,
                Type = type,
                Recipient = recipient,
                Subject = subject,
                Message = message,
                CreatedAt = DateTime.UtcNow,
                Status = "Created"
            };

            var inserted = await _notificationDAL.AddIdempotent(log);

            if (!inserted)
            {
                _logger.LogWarning(
                    "Duplicate {Type} notification for OrderId {OrderId} ignored (already recorded)",
                    type, orderId);
            }

            return inserted;
        }
    }
}
