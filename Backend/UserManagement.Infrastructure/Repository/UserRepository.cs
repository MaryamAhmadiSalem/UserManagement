using AutoMapper;
using Microsoft.EntityFrameworkCore;
using UserManagement.Application.DTO;
using UserManagement.Application.Interfaces;
using UserManagement.Domain;

namespace UserManagement.Infrastructure.Repository
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _db;
        private readonly IMapper _mapper;
        public UserRepository(AppDbContext db, IMapper mapper)
        {
            _db = db;
            _mapper = mapper;
        }
        public async Task<ApplicationUser> Add(ApplicationUser userInfo)
        {
            _db.Users.Add(userInfo);
            await _db.SaveChangesAsync();
            return userInfo;
        }
        public Task<List<ApplicationUser>> GetAll()
        {
            return _db.Users.AsNoTracking().ToListAsync();
        }

        public Task<ApplicationUser?> GetById(string id)
        {
            return _db.Users.SingleOrDefaultAsync(u => u.Id == id);
        }

        public Task<ApplicationUser?> GetByNationalId(string nationalId)
        {
            return _db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.NationalId == nationalId);
        }

        public async Task<ApplicationUser> Update(ApplicationUser userInfo)
        {
            await _db.SaveChangesAsync();
            return userInfo;
        }
        public Task<bool> ExistsByNationalId(string nationalId, string? id)
        {
            return _db.Users.AnyAsync(u => u.NationalId == nationalId && u.Id != id);
        }
        public async Task<List<UserListDto>> GetUsersWithRoles(string requestingUserId, string requestingUserRole)
        {
            var usersWithRoles = await (
                from user in _db.Users
                join userRole in _db.UserRoles
                    on user.Id equals userRole.UserId
                join role in _db.Roles
                    on userRole.RoleId equals role.Id
                where
                     (requestingUserRole == "Manager" && role.Name != "Manager") ||
                     (requestingUserRole == "Admin" && role.Name == "User") ||
                     (requestingUserRole == "User" && user.Id == requestingUserId)
                select new
                {
                    User = user,
                    Role = role.Name
                }).ToListAsync();

            var result = usersWithRoles.Select(item =>
            {
                var dto = _mapper.Map<UserListDto>(item.User);
                dto.Role = item.Role ?? "Unknown";
                return dto;
            }).ToList();

            return result;
        }

        public async Task AddUserToken(ApplicationUserToken userToken)
        {
            _db.UserTokens.Add(userToken);
            await _db.SaveChangesAsync();
        }
        public async Task<ApplicationUserToken?> GetUserTokenBySessionId(Guid sessionId)
        {
            return await _db.UserTokens.SingleOrDefaultAsync(t => t.SessionId == sessionId);
        }
        public async Task<ApplicationUserToken?> GetUserTokenByJti(string accessTokenJti)
        {
            return await _db.UserTokens.SingleOrDefaultAsync(t => t.AccessTokenJti == accessTokenJti);
        }
        public async Task<ApplicationUserToken?> GetUserTokenByRefreshTokenHash(string refreshTokenHash)
        {
            return await _db.UserTokens.SingleOrDefaultAsync(t => t.Value == refreshTokenHash);
        }
        public async Task SaveChangesAsync()
        {
            await _db.SaveChangesAsync();
        }
        public async Task RevokeUserToken(ApplicationUserToken userToken)
        {
            if (userToken.RevokedAt != null) return;
            userToken.RevokedAt = DateTimeOffset.UtcNow;
            await SaveChangesAsync();
        }
    }
}