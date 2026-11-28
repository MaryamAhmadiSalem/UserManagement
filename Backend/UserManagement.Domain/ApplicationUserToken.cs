using Microsoft.AspNetCore.Identity;

namespace UserManagement.Domain
{
    public class ApplicationUserToken : IdentityUserToken<string>
    {
        public Guid SessionId { get; set; }
        public string AccessTokenJti { get; set; } = string.Empty;
        public DateTimeOffset RefreshTokenExpiresAt { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? RevokedAt { get; set; }
    }
}