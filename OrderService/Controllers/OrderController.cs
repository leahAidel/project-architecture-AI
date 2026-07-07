using Microsoft.AspNetCore.Mvc;
using OrderService.BLL.Interface;
using OrderService.Clients;
using OrderService.Models;
using OrderService.Models.DTO;

namespace OrderService.Controllers
{
    [Route("api/orders")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly IOrderBLL _orderBLL;
        private readonly IProductCatalogClient _productCatalogClient;

        public OrderController(IOrderBLL orderBLL, IProductCatalogClient productCatalogClient)
        {
            _orderBLL = orderBLL;
            _productCatalogClient = productCatalogClient;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var orders = await _orderBLL.Get();
            return Ok(orders.Select(ToDto));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var order = await _orderBLL.Get(id);

            if (order == null)
                return NotFound();

            return Ok(ToDto(order));
        }

        // Saga entry point: creates the order (Pending) and publishes OrderPlaced.
        // The client gets an immediate "accepted" response — confirmation/
        // cancellation happens asynchronously via the InventoryReserved/Rejected
        // -> OrderConfirmed/Cancelled choreography.
        [HttpPost]
        public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequestDTO request)
        {
            if (request.Quantity <= 0)
                return BadRequest("Quantity must be greater than 0");

            var giftName = await _productCatalogClient.GetGiftName(request.GiftId);

            if (giftName == null)
                return NotFound($"Gift {request.GiftId} not found");

            // Reuse the HTTP request's correlation id (set by the Gateway/BFF
            // middleware) as the saga's CorrelationId — see docs/phase-5-observability.md.
            var correlationId = HttpContext.Items["CorrelationId"] is string raw && Guid.TryParse(raw, out var parsed)
                ? parsed
                : Guid.NewGuid();

            var order = await _orderBLL.PlaceOrder(request.UserId, request.GiftId, giftName, request.Quantity, correlationId);

            return AcceptedAtAction(nameof(Get), new { id = order.Id }, ToDto(order));
        }

        // Debug/verification utility only — re-publishes OrderPlaced for an
        // existing order to demonstrate idempotent duplicate-message handling.
        // Not part of the real order flow.
        [HttpPost("{id}/replay-placed")]
        public async Task<IActionResult> ReplayPlaced(int id)
        {
            try
            {
                await _orderBLL.RepublishOrderPlaced(id);
                return Ok(new { message = $"Replayed OrderPlaced for OrderId {id}" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        private static OrderDTO ToDto(Order order) => new()
        {
            Id = order.Id,
            UserId = order.UserId,
            GiftId = order.GiftId,
            GiftName = order.GiftName,
            Quantity = order.Quantity,
            Status = order.Status.ToString()
        };
    }
}
