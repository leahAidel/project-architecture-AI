using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using project.BLL;
using project.BLL.Interface;
using project.Models;
using project.Models.DTO;
using System.Data;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace project.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IUserBLL _userBLL;
        private readonly IMapper _mapper;
        private readonly ITokenBLL _tokenBLL;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IUserBLL userBLL, IMapper mapper, ITokenBLL tokenBLL, ILogger<AuthController> logger)
        {
            _userBLL = userBLL;
            _mapper = mapper;
            _tokenBLL = tokenBLL;
            _logger = logger;
        }

        // POST api/<AuthController>
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserDTO userDTO)
        {
            _logger.LogInformation("Register attempt for Email: {Email}", userDTO.Email);

            var user = _mapper.Map<User>(userDTO);

            var result = await _userBLL.Register(user, userDTO.Password);

            if (!result.Success)
            {
                _logger.LogWarning("Register failed for Email: {Email}. Reason: {Reason}",
                    userDTO.Email, result.Message);

                return BadRequest(new { message = result.Message });
            }

            _logger.LogInformation("User registered successfully. Email: {Email}", userDTO.Email);

            return Ok(new { message = result.Message });
        }


        [HttpPost("login")]
        public async Task<IActionResult> Login(UserLogin userLogin)
        {
            _logger.LogInformation("Login attempt for Email: {Email}", userLogin.Email);

            try
            {
                var user = await _userBLL.Login(userLogin.Email, userLogin.Password);

                if (user == null)
                {
                    _logger.LogWarning("Login failed for Email: {Email}", userLogin.Email);
                    return Unauthorized("Email or password is incorrect");
                }

                var token = _tokenBLL.CreateToken(user);

                _logger.LogInformation("Login successful. UserId: {UserId}", user.Id);

                return Ok(new
                {
                    token,
                    user = new
                    {
                        user.Id,
                        user.FirstName,
                        user.LastName,
                        user.Email,
                        role = user.Role
                    }
                });
            }
            catch (DataException ex)
            {
                _logger.LogError(ex, "Database error during login for Email: {Email}", userLogin.Email);
                return StatusCode(500, ex.Message);
            }
        }

        //כרטיסים לרוכש
        [Authorize]
        [HttpGet("{id}/cards")]
        public async Task<IActionResult> GetCards(int id)
        {
            _logger.LogInformation("GetCards called for UserId: {UserId}", id);

            var userIdFromToken = int.Parse(
               User.FindFirstValue(ClaimTypes.NameIdentifier)!
            );

            if (userIdFromToken != id)
            {
                _logger.LogWarning("Unauthorized GetCards attempt. TokenUserId: {TokenUserId}, RequestedUserId: {RequestedUserId}",
                    userIdFromToken, id);

                return Forbid();
            }

            try
            {
                var cards = await _userBLL.GetCards(id);

                var cardDtos = _mapper.Map<List<CardHistoryDTO>>(cards);

                _logger.LogInformation("Returned {Count} cards for UserId: {UserId}",
                    cardDtos.Count, id);

                return Ok(cardDtos);
            }
            catch (KeyNotFoundException ex)
            {
                _logger.LogWarning(ex, "Cards not found for UserId: {UserId}", id);
                return NotFound(ex.Message);
            }
        }
    }
}
