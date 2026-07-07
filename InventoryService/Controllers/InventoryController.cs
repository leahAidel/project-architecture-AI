using Microsoft.AspNetCore.Mvc;
using InventoryService.BLL.Interface;
using InventoryService.Models.DTO;

namespace InventoryService.Controllers
{
    // Read-only inventory visibility only. No reserve/release/commit,
    // no decrement — those remain owned by the monolith for now.
    [Route("api/inventory")]
    [ApiController]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryBLL _inventoryBLL;

        public InventoryController(IInventoryBLL inventoryBLL)
        {
            _inventoryBLL = inventoryBLL;
        }

        [HttpGet("{giftId}")]
        public async Task<IActionResult> Get(int giftId)
        {
            var item = await _inventoryBLL.Get(giftId);

            if (item == null)
                return NotFound();

            return Ok(new InventoryDTO
            {
                GiftId = item.GiftId,
                AvailableTickets = item.AvailableTickets
            });
        }

        [HttpPost("validate")]
        public async Task<IActionResult> Validate([FromBody] InventoryValidationRequestDTO request)
        {
            try
            {
                var result = await _inventoryBLL.Validate(request.GiftId, request.RequestedQuantity);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}
