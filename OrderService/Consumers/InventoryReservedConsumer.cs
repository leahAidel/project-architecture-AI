using Contracts;
using MassTransit;
using OrderService.BLL.Interface;
using LogContext = Serilog.Context.LogContext;

namespace OrderService.Consumers
{
    // Saga step 3 (success path): InventoryReserved -> confirm order -> publish OrderConfirmed.
    public class InventoryReservedConsumer : IConsumer<InventoryReserved>
    {
        private readonly IOrderBLL _orderBLL;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<InventoryReservedConsumer> _logger;

        public InventoryReservedConsumer(IOrderBLL orderBLL, IPublishEndpoint publishEndpoint, ILogger<InventoryReservedConsumer> logger)
        {
            _orderBLL = orderBLL;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<InventoryReserved> context)
        {
            var message = context.Message;

            using (LogContext.PushProperty("CorrelationId", message.CorrelationId))
            {
                _logger.LogInformation(
                    "[CorrelationId {CorrelationId}] Received InventoryReserved for OrderId {OrderId}",
                    message.CorrelationId, message.OrderId);

                var transitioned = await _orderBLL.ConfirmOrder(message.OrderId);

                _logger.LogInformation(
                    "[CorrelationId {CorrelationId}] OrderId {OrderId} confirmed (fresh transition: {Transitioned}) -> publishing OrderConfirmed",
                    message.CorrelationId, message.OrderId, transitioned);

                await _publishEndpoint.Publish(new OrderConfirmed(
                    message.OrderId,
                    (await _orderBLL.Get(message.OrderId))!.UserId,
                    message.GiftId,
                    message.Quantity,
                    message.CorrelationId));
            }
        }
    }
}
