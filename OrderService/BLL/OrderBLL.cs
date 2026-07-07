using Contracts;
using MassTransit;
using OrderService.BLL.Interface;
using OrderService.DAL.Interface;
using OrderService.Models;

namespace OrderService.BLL
{
    public class OrderBLL : IOrderBLL
    {
        private readonly IOrderDAL _orderDAL;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<OrderBLL> _logger;

        public OrderBLL(IOrderDAL orderDAL, IPublishEndpoint publishEndpoint, ILogger<OrderBLL> logger)
        {
            _orderDAL = orderDAL;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
        }

        public async Task<List<Order>> Get() => await _orderDAL.Get();

        public async Task<Order?> Get(int id) => await _orderDAL.Get(id);

        // Saga step 1: create the order (Pending) and publish OrderPlaced.
        // correlationId is the id established at the Gateway for this HTTP
        // request — reusing it (rather than minting a new one here) is what
        // lets the whole saga be traced by one id, from the original client
        // request through every RabbitMQ message (see docs/phase-5-observability.md).
        public async Task<Order> PlaceOrder(int userId, int giftId, string giftName, int quantity, Guid correlationId)
        {
            var order = new Order
            {
                UserId = userId,
                GiftId = giftId,
                GiftName = giftName,
                Quantity = quantity,
                Status = OrderStatus.Pending,
                CorrelationId = correlationId,
                CreatedAt = DateTime.UtcNow
            };

            var created = await _orderDAL.Create(order);

            _logger.LogInformation(
                "[CorrelationId {CorrelationId}] OrderId {OrderId} created (Pending) -> publishing OrderPlaced",
                created.CorrelationId, created.Id);

            await _publishEndpoint.Publish(new OrderPlaced(created.Id, created.UserId, created.GiftId, created.Quantity, created.CorrelationId));

            return created;
        }

        // Idempotent: only transitions out of Pending once. A duplicate/redelivered
        // InventoryReserved for an already-Confirmed (or Cancelled) order is a no-op.
        public async Task<bool> ConfirmOrder(int orderId)
        {
            var order = await _orderDAL.Get(orderId);

            if (order == null)
            {
                _logger.LogWarning("ConfirmOrder: OrderId {OrderId} not found", orderId);
                return false;
            }

            if (order.Status != OrderStatus.Pending)
            {
                _logger.LogWarning(
                    "ConfirmOrder: OrderId {OrderId} already in terminal state {Status} — duplicate message ignored",
                    orderId, order.Status);
                return false;
            }

            await _orderDAL.UpdateStatus(orderId, OrderStatus.Confirmed);
            return true;
        }

        // Compensation. Same idempotency guard as ConfirmOrder.
        public async Task<bool> CancelOrder(int orderId)
        {
            var order = await _orderDAL.Get(orderId);

            if (order == null)
            {
                _logger.LogWarning("CancelOrder: OrderId {OrderId} not found", orderId);
                return false;
            }

            if (order.Status != OrderStatus.Pending)
            {
                _logger.LogWarning(
                    "CancelOrder: OrderId {OrderId} already in terminal state {Status} — duplicate message ignored",
                    orderId, order.Status);
                return false;
            }

            await _orderDAL.UpdateStatus(orderId, OrderStatus.Cancelled);
            return true;
        }

        // Debug/verification utility only — manually re-publishes OrderPlaced for
        // an existing order (same OrderId/CorrelationId) to prove consumers handle
        // redelivered messages idempotently. Not used by the real order flow.
        public async Task RepublishOrderPlaced(int orderId)
        {
            var order = await _orderDAL.Get(orderId)
                ?? throw new KeyNotFoundException($"Order {orderId} not found");

            _logger.LogWarning(
                "[CorrelationId {CorrelationId}] Manually replaying OrderPlaced for OrderId {OrderId} (idempotency test)",
                order.CorrelationId, order.Id);

            await _publishEndpoint.Publish(new OrderPlaced(order.Id, order.UserId, order.GiftId, order.Quantity, order.CorrelationId));
        }
    }
}
