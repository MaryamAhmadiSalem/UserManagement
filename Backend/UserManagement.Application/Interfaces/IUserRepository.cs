using UserManagement.Application.DTO;
using UserManagement.Domain;

namespace UserManagement.Application.Interfaces
{
    public interface IUserRepository
    {
        public Task<List<ApplicationUser>> GetAll();
        public Task<ApplicationUser?> GetById(string id);
        public Task<ApplicationUser?> GetByNationalId(string nationalId);
        public Task<ApplicationUser> Add(ApplicationUser userInfo);
        public Task<ApplicationUser> Update(ApplicationUser userInfo);
        public Task<bool> ExistsByNationalId(string nationalId, string? id);
        public Task<List<UserListDto>> GetUsersWithRoles(string requestingUserId, string requestingUserRole);


        public Task AddUserToken(ApplicationUserToken userToken);
        public Task<ApplicationUserToken?> GetUserTokenBySessionId(Guid sessionId);
        public Task<ApplicationUserToken?> GetUserTokenByJti(string accessTokenJti);
        public Task<ApplicationUserToken?> GetUserTokenByRefreshTokenHash(string refreshTokenHash);
        public Task SaveChangesAsync();
        public Task RevokeUserToken(ApplicationUserToken userToken);
    }
}