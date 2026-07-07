using Contracts;
using MassTransit;
using NotificationService.BLL.Interface;
using LogContext = Serilog.Context.LogContext;

namespace NotificationService.Consumers
{
    // Saga step 4 (failure/compensation path): final status received -> create notification log.
    public class OrderCancelledConsumer : IConsumer<OrderCancelled>
    {
        private readonly INotificationBLL _notificationBLL;
        private readonly ILogger<OrderCancelledConsumer> _logger;

        public OrderCancelledConsumer(INotificationBLL notificationBLL, ILogger<OrderCancelledConsumer> logger)
        {
            _notificationBLL = notificationBLL;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<OrderCancelled> context)
        {
            var message = context.Message;

            using (LogContext.PushProperty("CorrelationId", message.CorrelationId))
            {
                _logger.LogWarning(
                    "[CorrelationId {CorrelationId}] Received OrderCancelled for OrderId {OrderId}: {Reason}",
                    message.CorrelationId, message.OrderId, message.Reason);

                var created = await _notificationBLL.CreateSagaNotification(
                    message.OrderId,
                    "OrderCancelled",
                    $"user:{message.UserId}",
                    "Your order was cancelled",
                    $"Order {message.OrderId} for {message.Quantity} ticket(s) of GiftId {message.GiftId} was cancelled: {message.Reason}");

                _logger.LogWarning(
                    "[CorrelationId {CorrelationId}] OrderCancelled notification for OrderId {OrderId} created: {Created}",
                    message.CorrelationId, message.OrderId, created);
            }
        }
    }
}
