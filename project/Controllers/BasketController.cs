using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using project.BLL.Interface;
using project.Models;
using System.Data;
using System.Security.Claims;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace project.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BasketController : ControllerBase
    {
        private readonly IBasketItemBLL _basketItemBLL;

        public BasketController(IBasketItemBLL basketItemBLL)
        {
            _basketItemBLL = basketItemBLL;
        }

        // GET api/<BasketController>/5
        [Authorize]
        [HttpGet("{userId}")]
        public async Task<IActionResult> Get(int userId)
        {
            try
            {
                var userIdFromToken = int.Parse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier)!
                );

                if (userIdFromToken != userId)
                    return Forbid();

                return Ok(await _basketItemBLL.Get(userId));
            }

            catch (DataException ex)
            {
                return StatusCode(500, ex.Message);
            } 
        }

        // POST api/<BasketController>
        [Authorize]
        [HttpPost("{userId}/{giftId}")]
        public async Task<IActionResult> Post(int userId, int giftId)
        {
            try
            {
                var userIdFromToken = int.Parse(
                   User.FindFirstValue(ClaimTypes.NameIdentifier)!
                );

                if (userIdFromToken != userId)
                    return Forbid();

                await _basketItemBLL.AddToBasket(userId, giftId);
                return Ok();
            }

            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }

            catch (DataException ex) 
            {
                return StatusCode(500, ex.Message);
            }
        }

        // PUT api/<BasketController>/5
        [Authorize]
        [HttpPut("{userId}/{giftId}/{myAction}")]
        public async Task<IActionResult> Put(int userId, int giftId, string myAction)
        {
            try
            {
                var userIdFromToken = int.Parse(
                   User.FindFirstValue(ClaimTypes.NameIdentifier)!
                );

                if (userIdFromToken != userId)
                    return Forbid();

                await _basketItemBLL.UpdateQuantity(userId, giftId, myAction);
                return Ok();
            }

            catch (DataException ex)
            {
                return StatusCode(500, ex.Message);
            }

            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }         
        }

        // DELETE api/<BasketController>/5
        [Authorize]
        [HttpDelete("{userId}/{giftId}")]
        public async Task<IActionResult> Delete(int userId, int giftId)
        {
            try
            {
                var userIdFromToken = int.Parse(
                   User.FindFirstValue(ClaimTypes.NameIdentifier)!
                );

                if (userIdFromToken != userId)
                    return Forbid();

                await _basketItemBLL.DeleteItem(userId, giftId);
                return Ok();
            }

            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }

            catch (DataException ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE api/<BasketController>/5
        [Authorize]
        [HttpDelete("{userId}")]
        public async Task<IActionResult> Delete(int userId)
        {
            try
            {
                var userIdFromToken = int.Parse(
                    User.FindFirstValue(ClaimTypes.NameIdentifier)!
                );

                if (userIdFromToken != userId)
                    return Forbid();

                await _basketItemBLL.ClearBasket(userId);
                return Ok();
            }

            catch (DataException ex)
            {
                return StatusCode(500,ex.Message);  
            }
        }
    }
}
