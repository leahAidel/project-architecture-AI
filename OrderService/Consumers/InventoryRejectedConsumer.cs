using Contracts;
using MassTransit;
using OrderService.BLL.Interface;
using LogContext = Serilog.Context.LogContext;

namespace OrderService.Consumers
{
    // Saga step 3 (failure/compensation path): InventoryRejected -> cancel order -> publish OrderCancelled.
    public class InventoryRejectedConsumer : IConsumer<InventoryRejected>
    {
        private readonly IOrderBLL _orderBLL;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<InventoryRejectedConsumer> _logger;

        public InventoryRejectedConsumer(IOrderBLL orderBLL, IPublishEndpoint publishEndpoint, ILogger<InventoryRejectedConsumer> logger)
        {
            _orderBLL = orderBLL;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<InventoryRejected> context)
        {
            var message = context.Message;

            using (LogContext.PushProperty("CorrelationId", message.CorrelationId))
            {
                _logger.LogWarning(
                    "[CorrelationId {CorrelationId}] Received InventoryRejected for OrderId {OrderId}: {Reason}",
                    message.CorrelationId, message.OrderId, message.Reason);

                var transitioned = await _orderBLL.CancelOrder(message.OrderId);

                _logger.LogWarning(
                    "[CorrelationId {CorrelationId}] OrderId {OrderId} cancelled/compensated (fresh transition: {Transitioned}) -> publishing OrderCancelled",
                    message.CorrelationId, message.OrderId, transitioned);

                await _publishEndpoint.Publish(new OrderCancelled(
                    message.OrderId,
                    (await _orderBLL.Get(message.OrderId))!.UserId,
                    message.GiftId,
                    message.Quantity,
                    message.Reason,
                    message.CorrelationId));
            }
        }
    }
}
