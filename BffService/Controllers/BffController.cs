using Microsoft.AspNetCore.Mvc;
using BffService.Clients;
using BffService.Models.DTO;

namespace BffService.Controllers
{
    [Route("bff")]
    [ApiController]
    public class BffController : ControllerBase
    {
        private readonly IOrderServiceClient _orderServiceClient;
        private readonly IProductCatalogClient _productCatalogClient;
        private readonly IInventoryServiceClient _inventoryServiceClient;
        private readonly ILogger<BffController> _logger;

        public BffController(
            IOrderServiceClient orderServiceClient,
            IProductCatalogClient productCatalogClient,
            IInventoryServiceClient inventoryServiceClient,
            ILogger<BffController> logger)
        {
            _orderServiceClient = orderServiceClient;
            _productCatalogClient = productCatalogClient;
            _inventoryServiceClient = inventoryServiceClient;
            _logger = logger;
        }

        // Aggregated "Order Details" endpoint — combines OrderService,
        // ProductCatalogService, and InventoryService into a single response.
        [HttpGet("orders/{id}")]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            var order = await _orderServiceClient.GetOrder(id);

            if (order == null)
                return NotFound($"Order {id} not found");

            var giftTask = _productCatalogClient.GetGift(order.GiftId);
            var inventoryTask = _inventoryServiceClient.GetInventory(order.GiftId);

            await Task.WhenAll(giftTask, inventoryTask);

            var gift = giftTask.Result;
            var inventory = inventoryTask.Result;

            if (gift == null)
                _logger.LogWarning("BFF: ProductCatalogService has no gift {GiftId} for order {OrderId}", order.GiftId, id);

            if (inventory == null)
                _logger.LogWarning("BFF: InventoryService has no record for gift {GiftId} for order {OrderId}", order.GiftId, id);

            var details = new OrderDetailsDTO
            {
                OrderId = order.Id,
                UserId = order.UserId,
                GiftId = order.GiftId,
                OrderGiftName = order.GiftName,
                CatalogGiftName = gift?.Name,
                Description = gift?.Description,
                Price = gift?.Price,
                Category = gift?.Category,
                SponsorName = gift?.SponsorName,
                Attributes = gift?.Attributes,
                CurrentAvailableTickets = inventory?.AvailableTickets
            };

            return Ok(details);
        }
    }
}
