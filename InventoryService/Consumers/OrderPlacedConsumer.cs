using Contracts;
using InventoryService.BLL.Interface;
using InventoryService.Models;
using MassTransit;
using LogContext = Serilog.Context.LogContext;

namespace InventoryService.Consumers
{
    // Saga step 2: OrderPlaced -> reserve or reject -> publish InventoryReserved/InventoryRejected.
    public class OrderPlacedConsumer : IConsumer<OrderPlaced>
    {
        private readonly IInventoryBLL _inventoryBLL;
        private readonly ILogger<OrderPlacedConsumer> _logger;

        public OrderPlacedConsumer(IInventoryBLL inventoryBLL, ILogger<OrderPlacedConsumer> logger)
        {
            _inventoryBLL = inventoryBLL;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<OrderPlaced> context)
        {
            var message = context.Message;

            using (LogContext.PushProperty("CorrelationId", message.CorrelationId))
            {
                _logger.LogInformation(
                    "[CorrelationId {CorrelationId}] Received OrderPlaced for OrderId {OrderId}, GiftId {GiftId}, Quantity {Quantity}",
                    message.CorrelationId, message.OrderId, message.GiftId, message.Quantity);

                var reservation = await _inventoryBLL.ReserveOrReject(message.OrderId, message.GiftId, message.Quantity);

                if (reservation.Outcome == ReservationOutcome.Reserved)
                {
                    _logger.LogInformation(
                        "[CorrelationId {CorrelationId}] Reserved {Quantity} of GiftId {GiftId} for OrderId {OrderId} -> publishing InventoryReserved",
                        message.CorrelationId, message.Quantity, message.GiftId, message.OrderId);

                    await context.Publish(new InventoryReserved(message.OrderId, message.GiftId, message.Quantity, message.CorrelationId));
                }
                else
                {
                    var reason = $"Insufficient stock for GiftId {message.GiftId} (requested {message.Quantity})";

                    _logger.LogWarning(
                        "[CorrelationId {CorrelationId}] Rejected OrderId {OrderId}: {Reason} -> publishing InventoryRejected",
                        message.CorrelationId, message.OrderId, reason);

                    await context.Publish(new InventoryRejected(message.OrderId, message.GiftId, message.Quantity, reason, message.CorrelationId));
                }
            }
        }
    }
}
