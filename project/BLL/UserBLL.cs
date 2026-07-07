using project.DAL.Interface;
using project.Models.DTO;
using project.Models;
using System.Text;
using System.Security.Cryptography;
using project.DAL;
using project.BLL.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Logging;

namespace project.BLL
{
    public class UserBLL : IUserBLL
    {
        private readonly IUserDAL _userDAL;
        private readonly IConfiguration _config;
        private readonly ILogger<UserBLL> _logger;

        public UserBLL(IUserDAL userDAL, IConfiguration config, ILogger<UserBLL> logger)
        {
            _userDAL = userDAL;
            _config = config;
            _logger = logger;
        }

        public async Task<(bool Success, string Message)> Register(User user, string password)
        {
            _logger.LogInformation("BLL: Register attempt for Email: {Email}", user.Email);

            if (await _userDAL.GetByEmail(user.Email) != null)
            {
                _logger.LogWarning("BLL: Registration failed - Email already exists: {Email}", user.Email);
                return (false, "Email already exists");
            }

            CreatePasswordHash(password, out byte[] hash, out byte[] salt);

            user.PasswordHash = hash;
            user.PasswordSalt = salt;

            await _userDAL.Add(user);

            _logger.LogInformation("BLL: User registered successfully. UserId: {UserId}", user.Id);

            return (true, "User registered successfully");
        }

        private void CreatePasswordHash(string password, out byte[] hash, out byte[] salt)
        {
            using var hmac = new HMACSHA512();
            salt = hmac.Key;
            hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
        }

        private bool VerifyPassword(string password, byte[] hash, byte[] salt)
        {
            using var hmac = new HMACSHA512(salt);
            var computedHash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
            return computedHash.SequenceEqual(hash);
        }

        public async Task<User?> Login(string email, string password)
        {
            _logger.LogInformation("BLL: Login attempt for Email: {email}", email);

            var user = await _userDAL.GetByEmail(email);

            if (user == null)
            {
                _logger.LogWarning("BLL: Login failed - User not found: {email}", email);
                return null;
            }

            if (!VerifyPassword(password, user.PasswordHash, user.PasswordSalt))
            {
                _logger.LogWarning("BLL: Login failed - Invalid password for Email: {email}", email);
                return null;
            }

            _logger.LogInformation("BLL: Login successful. UserId: {userId}", user.Id);

            return user;
        }

        public async Task<List<Card>> GetCards(int userId)
        {
            _logger.LogInformation("BLL: GetCards called for UserId: {userId}", userId);

            var cards = await _userDAL.GetCards(userId);

            if (cards == null)
            {
                _logger.LogWarning("BLL: GetCards failed - User not found. UserId: {userId}", userId);
                throw new KeyNotFoundException("User not found");
            }

            _logger.LogInformation("BLL: GetCards returned {Count} cards for UserId: {userId}",
                cards.Count, userId);

            return await _userDAL.GetCards(userId);
        }

        public string CreateAccessToken(User user)
        {
            _logger.LogInformation("BLL: CreateAccessToken called for UserId: {userId}", user.Id);

            var jwt = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var expiresMinutes = int.Parse(jwt["ExpiresMinutes"]!);

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
                signingCredentials: creds
            );

            _logger.LogInformation("BLL: Access token created for UserId: {UserId}, ExpireMinutes: {ExpireMinutes}",
                user.Id, expiresMinutes);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string CreateRefreshToken()
        {
            _logger.LogInformation("BLL: Creating refresh token");

            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        }

        public DateTime GetRefreshExpiry()
        {
            var days = int.Parse(_config.GetSection("Jwt")["RefreshTokenDays"]!);

            _logger.LogInformation("BLL: Refresh token expiry calculated. Days: {Days}", days);

            return DateTime.UtcNow.AddDays(days);
        }
    }
}
