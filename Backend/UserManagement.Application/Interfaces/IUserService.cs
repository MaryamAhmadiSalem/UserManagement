using UserManagement.Application.DTO;
using UserManagement.Application.ResultClass;
using UserManagement.Domain;

namespace UserManagement.Application.Interfaces
{
    public interface IUserService
    {
        public Task<ResultOfT<ApplicationUser>> CreateUser(UserDto dto, string userId);
        public Task<ResultOfT<List<UserListDto>>> ReadAllUser(string userId, string role);
        public Task<ResultOfT<UserListDto?>> ReadOneUser(string id, string userId);
        public Task<Result> UpdateUser(UserDto dto, string id, string userId);
        public Task<Result> DeleteUser(string id, string userId);
        public Task<ResultOfT<UserListDto?>> GetByNationalId(string nationalId, string userId);
        public Task<ResultOfT<AuthTokenDto>> Register(RegisterDto dto);
        public Task<ResultOfT<AuthTokenDto>> Login(LoginDto dto);
        public Task<Result> AssignRole(AssignRoleDto dto);
        public Task<ResultOfT<AuthTokenDto>> TokenRenewal(RefreshTokenDto dto);
        public Task<ResultOfT<bool>> TokenRevocation(RefreshTokenDto dto);
    }
}