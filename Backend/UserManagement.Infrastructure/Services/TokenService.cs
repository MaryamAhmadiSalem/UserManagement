using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using UserManagement.Application.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using UserManagement.Application.DTO;

namespace UserManagement.Infrastructure.Services
{
    public class TokenService : ITokenService
    {
        private readonly SigningCredentials _credentials;
        private readonly string _issuer;
        private readonly string _audience;
        private readonly int _expirationMinutes;
        public TokenService(IConfiguration configuration)
        {
            var secretKey = configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is missing.");
            var keyBytes = Encoding.UTF8.GetBytes(secretKey);
            var securityKey = new SymmetricSecurityKey(keyBytes);
            _credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
            _issuer = configuration["Jwt:Issuer"]!;
            _audience = configuration["Jwt:Audience"]!;
            _expirationMinutes = int.Parse(configuration["Jwt:ExpirationMinutes"]!);
        }

        public GeneratedAccessTokenDto GenerateAccessToken(string userId, IEnumerable<Claim> claims)
        {
            var jti = Guid.NewGuid().ToString();
            var claim = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(JwtRegisteredClaimNames.Jti, jti)
            };
            claim.AddRange(claims);
            var generateToken = new JwtSecurityToken(
               issuer: _issuer,
               audience: _audience,
               claims: claim,
               expires: DateTime.UtcNow.AddMinutes(_expirationMinutes),
               signingCredentials: _credentials
            );
            var tokenHandler = new JwtSecurityTokenHandler();
            var accessToken = tokenHandler.WriteToken(generateToken);

            return new GeneratedAccessTokenDto
            {
                AccessToken = accessToken,
                Jti = jti
            };
        }

        public string GenerateRefreshToken()
        {
            var randomBytes = new byte[64];
            var randomNumber = RandomNumberGenerator.Create();
            randomNumber.GetBytes(randomBytes);

            return Convert.ToBase64String(randomBytes);
        }
        public string HashRefreshToken(string token)
        {
            var hash = SHA256.HashData(
                Encoding.UTF8.GetBytes(token)
            );
            return Convert.ToBase64String(hash);
        }
    }
}