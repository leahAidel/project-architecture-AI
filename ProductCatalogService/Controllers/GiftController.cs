using Microsoft.AspNetCore.Mvc;
using ProductCatalogService.BLL.Interface;
using ProductCatalogService.Models;
using ProductCatalogService.Models.DTO;

namespace ProductCatalogService.Controllers
{
    // Read-only catalog endpoints only. No create/update/delete, no purchase,
    // no AvailableTickets modification — those remain owned by the monolith.
    [Route("api/gifts")]
    [ApiController]
    public class GiftController : ControllerBase
    {
        private readonly IGiftBLL _giftBLL;

        public GiftController(IGiftBLL giftBLL)
        {
            _giftBLL = giftBLL;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var gifts = await _giftBLL.Get();
            return Ok(gifts.Select(ToDto));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var gift = await _giftBLL.Get(id);

            if (gift == null)
                return NotFound();

            return Ok(ToDto(gift));
        }

        private static GiftDTO ToDto(Gift gift) => new()
        {
            Id = gift.Id,
            Name = gift.Name,
            Description = gift.Description,
            Price = gift.Price,
            AvailableTickets = gift.AvailableTickets,
            ImageUrl = gift.ImageUrl,
            Category = gift.Category.ToString(),
            SponsorName = gift.SponsorName,
            Attributes = gift.Attributes
        };
    }
}
