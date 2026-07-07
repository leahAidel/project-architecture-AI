using Contracts;
using MassTransit;
using NotificationService.BLL.Interface;
using LogContext = Serilog.Context.LogContext;

namespace NotificationService.Consumers
{
    // Saga step 4 (success path): final status received -> create notification log.
    public class OrderConfirmedConsumer : IConsumer<OrderConfirmed>
    {
        private readonly INotificationBLL _notificationBLL;
        private readonly ILogger<OrderConfirmedConsumer> _logger;

        public OrderConfirmedConsumer(INotificationBLL notificationBLL, ILogger<OrderConfirmedConsumer> logger)
        {
            _notificationBLL = notificationBLL;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<OrderConfirmed> context)
        {
            var message = context.Message;

            using (LogContext.PushProperty("CorrelationId", message.CorrelationId))
            {
                _logger.LogInformation(
                    "[CorrelationId {CorrelationId}] Received OrderConfirmed for OrderId {OrderId}",
                    message.CorrelationId, message.OrderId);

                var created = await _notificationBLL.CreateSagaNotification(
                    message.OrderId,
                    "OrderConfirmed",
                    $"user:{message.UserId}",
                    "Your order is confirmed",
                    $"Order {message.OrderId} for {message.Quantity} ticket(s) of GiftId {message.GiftId} has been confirmed.");

                _logger.LogInformation(
                    "[CorrelationId {CorrelationId}] OrderConfirmed notification for OrderId {OrderId} created: {Created}",
                    message.CorrelationId, message.OrderId, created);
            }
        }
    }
}
