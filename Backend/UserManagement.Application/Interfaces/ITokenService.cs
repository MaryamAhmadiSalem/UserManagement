using System.Security.Claims;
using UserManagement.Application.DTO;

namespace UserManagement.Application.Interfaces
{
    public interface ITokenService
    {
        public GeneratedAccessTokenDto GenerateAccessToken(string userId, IEnumerable<Claim> claims);
        public string GenerateRefreshToken();
        public string HashRefreshToken(string token);
    }
}