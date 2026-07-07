using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using project.BLL.Interface;
using project.Models;
using project.Models.DTO;
using System.Data;
using Microsoft.Extensions.Logging;

namespace project.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GiftController : ControllerBase
    {
        private readonly IGiftBLL _giftBLL;
        private readonly IMapper _mapper;
        private readonly ILogger<GiftController> _logger;

        public GiftController(IGiftBLL giftBLL, IMapper mapper, ILogger<GiftController> logger)
        {
            _giftBLL = giftBLL;
            _mapper = mapper;
            _logger = logger;
        }

        // GET: api/<GiftController>
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            _logger.LogInformation("Get all gifts called");

            try
            {
                var gifts = await _giftBLL.Get();
                _logger.LogInformation("Returned gifts successfully");
                return Ok(gifts);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving all gifts");
                return StatusCode(500, ex.Message);
            }
        }

        // GET api/<GiftController>/5
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            _logger.LogInformation("Get gift by id called. GiftId: {GiftId}", id);

            try
            {
                var gift = await _giftBLL.Get(id);
                return Ok(gift);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Gift not found. GiftId: {GiftId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving gift. GiftId: {GiftId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}/users")]
        public async Task<IActionResult> GetUsers(int id)
        {
            _logger.LogInformation("GetUsers called for GiftId: {GiftId}", id);

            try
            {
                var users = await _giftBLL.GetUsers(id);
                var userDtos = _mapper.Map<List<UserDTO>>(users);

                _logger.LogInformation("Returned users for GiftId: {GiftId}", id);

                return Ok(userDtos);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Gift not found while retrieving users. GiftId: {GiftId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving users. GiftId: {GiftId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}/winners")]
        public async Task<ActionResult<List<User>>> GetWinners(int id)
        {
            _logger.LogInformation("GetWinners called for GiftId: {GiftId}", id);

            try
            {
                var winners = await _giftBLL.GetWinners(id);
                return Ok(winners);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Gift not found while retrieving winners. GiftId: {GiftId}", id);
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation while retrieving winners. GiftId: {GiftId}", id);
                return BadRequest(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving winners. GiftId: {GiftId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] GiftDTO giftDTO)
        {
            _logger.LogInformation("Create gift called. GiftName: {GiftName}", giftDTO.Name);

            try
            {
                var gift = _mapper.Map<Gift>(giftDTO);
                await _giftBLL.Add(gift);

                _logger.LogInformation("Gift created successfully. GiftName: {GiftName}", giftDTO.Name);

                return Ok();
            }

            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Related entity not found while creating gift. GiftName: {GiftName}", giftDTO.Name);
                return NotFound(ex.Message);
            }

            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid data while creating gift. GiftName: {GiftName}", giftDTO.Name);
                return BadRequest(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while creating gift. GiftName: {GiftName}", giftDTO.Name);
                return StatusCode(500, ex.Message);
            }
        }

        // PUT api/<GiftController>/5
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] GiftDTO giftDTO)
        {
            _logger.LogInformation("Update gift called. GiftId: {GiftId}", id);

            try
            {
                var gift = _mapper.Map<Gift>(giftDTO);
                gift.Id = id;
                await _giftBLL.Update(gift);

                _logger.LogInformation("Gift updated successfully. GiftId: {GiftId}", id);

                return Ok();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid data while updating gift. GiftId: {GiftId}", id);
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation while updating gift. GiftId: {GiftId}", id);
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Gift not found while updating. GiftId: {GiftId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while updating gift. GiftId: {GiftId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("search")]
        public async Task<ActionResult<List<Gift>>> FilterGift([FromBody] GiftFilterDTO dto)
        {
            _logger.LogInformation("FilterGift called");

            try
            {
                var gifts = await _giftBLL.FilterGifts(dto);
                var giftsDTO = _mapper.Map<List<GiftDTO>>(gifts);

                _logger.LogInformation("Filter returned gifts successfully");

                return Ok(giftsDTO);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid filter parameters");
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Entity not found during filtering");
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while filtering gifts");
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE api/<GiftController>/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            _logger.LogInformation("Delete gift called. GiftId: {GiftId}", id);

            try
            {
                await _giftBLL.Delete(id);

                _logger.LogInformation("Gift deleted successfully. GiftId: {GiftId}", id);

                return NoContent();
            }

            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Gift not found while deleting. GiftId: {GiftId}", id);
                return NotFound(new { message = ex.Message });
            }

            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation while deleting gift. GiftId: {GiftId}", id);
                return BadRequest(new { message = ex.Message });
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while deleting gift. GiftId: {GiftId}", id);
                return StatusCode(500, new { message = "Server error", details = ex.Message });
            }
        }
    }
}
