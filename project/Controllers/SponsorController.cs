using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using project.BLL.Interface;
using project.DAL;
using project.Models;
using project.Models.DTO;
using System.Data;
using Microsoft.Extensions.Logging;

namespace project.Controllers
{
    [Route("api/[controller]")]
    [ApiController]

    public class SponsorController : ControllerBase
    {
        private readonly ISponsorBLL _sponsorBLL;
        private readonly IMapper _mapper;
        private readonly ILogger<SponsorController> _logger;

        public SponsorController(ISponsorBLL sponsorBLL, IMapper mapper, ILogger<SponsorController> logger)
        {
            _sponsorBLL = sponsorBLL;
            _mapper = mapper;
            _logger = logger;
        }

        // GET: api/<SponsorController>
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            _logger.LogInformation("Get all sponsors called");

            try
            {
                var sponsors = await _sponsorBLL.Get();
                _logger.LogInformation("Returned sponsors successfully");
                return Ok(sponsors);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving sponsors");
                return StatusCode(500, ex.Message);
            }
        }

        // GET api/<SponsorController>/5
        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            _logger.LogInformation("Get sponsor by id called. SponsorId: {SponsorId}", id);

            try
            {
                var sponsor = await _sponsorBLL.Get(id);
                return Ok(sponsor);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Sponsor not found. SponsorId: {SponsorId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving sponsor. SponsorId: {SponsorId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}/gifts")]
        public async Task<IActionResult> GetGifts(int id)
        {
            _logger.LogInformation("GetGifts called for SponsorId: {SponsorId}", id);

            try
            {
                var gifts = await _sponsorBLL.GetGifts(id);

                _logger.LogInformation("Returned gifts for SponsorId: {SponsorId}", id);

                return Ok(gifts);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Sponsor not found while retrieving gifts. SponsorId: {SponsorId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while retrieving gifts. SponsorId: {SponsorId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        // POST api/<SponsorController>
        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Post([FromBody] SponsorDTO sponsorDTO)
        {
            _logger.LogInformation("Create sponsor called. SponsorName: {SponsorName}", sponsorDTO.FirstName);

            try
            {
                var sponsor = _mapper.Map<Sponsor>(sponsorDTO);
                await _sponsorBLL.Add(sponsor);

                _logger.LogInformation("Sponsor created successfully. SponsorName: {SponsorName}", sponsorDTO.FirstName);

                return Ok();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid data while creating sponsor. SponsorName: {SponsorName}", sponsorDTO.FirstName);
                return BadRequest(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while creating sponsor. SponsorName: {SponsorName}", sponsorDTO.FirstName);
                return StatusCode(500, ex.Message);
            }
        }

        // PUT api/<SponsorController>/5
        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] SponsorDTO sponsorDTO)
        {
            _logger.LogInformation("Update sponsor called. SponsorId: {SponsorId}", id);

            try
            {
                var sponsor = _mapper.Map<Sponsor>(sponsorDTO);
                sponsor.Id = id;
                await _sponsorBLL.Update(sponsor);

                _logger.LogInformation("Sponsor updated successfully. SponsorId: {SponsorId}", id);

                return Ok();
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid data while updating sponsor. SponsorId: {SponsorId}", id);
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Sponsor not found while updating. SponsorId: {SponsorId}", id);
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while updating sponsor. SponsorId: {SponsorId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        // DELETE api/<SponsorController>/5
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            _logger.LogInformation("Delete sponsor called. SponsorId: {SponsorId}", id);

            try
            {
                await _sponsorBLL.Delete(id);

                _logger.LogInformation("Sponsor deleted successfully. SponsorId: {SponsorId}", id);

                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Sponsor not found while deleting. SponsorId: {SponsorId}", id);
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Invalid operation while deleting sponsor. SponsorId: {SponsorId}", id);
                return BadRequest(new { message = ex.Message });
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while deleting sponsor. SponsorId: {SponsorId}", id);
                return StatusCode(500, ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("filter")]
        public async Task<ActionResult<List<Sponsor>>> FilterSponsors(
            [FromBody] SponsorFilterDTO filter)
        {
            _logger.LogInformation("FilterSponsors called");

            try
            {
                var sponsors = await _sponsorBLL.FilterSponsors(filter);
                var sponsorDtos = _mapper.Map<List<SponsorDTO>>(sponsors);

                _logger.LogInformation("FilterSponsors returned results successfully");

                return Ok(sponsorDtos);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Invalid filter parameters for sponsors");
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Entity not found during sponsor filtering");
                return NotFound(ex.Message);
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error while filtering sponsors");
                return StatusCode(500, ex.Message);
            }
        }
    }
}
