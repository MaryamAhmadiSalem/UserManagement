using System.Data;
using System.Security.Claims;
using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using UserManagement.Application.DTO;
using UserManagement.Application.Interfaces;
using UserManagement.Application.ResultClass;
using UserManagement.Application.Validators;
using UserManagement.Domain;

namespace UserManagement.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly UserValidator _validationsUser;
        private readonly RegisterValidator _validationsRegister;
        private readonly LoginValidator _validationsLogin;
        private readonly ITokenService _tokenService;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserService(UserManager<ApplicationUser> userManager,
            IUserRepository userRepository, IMapper mapper,
            UserValidator validationsUser, RegisterValidator validationsRegister,
            LoginValidator validationsLogin, ITokenService tokenService, RoleManager<IdentityRole> roleManager
            )
        {
            _userManager = userManager;
            _userRepository = userRepository;
            _mapper = mapper;
            _validationsUser = validationsUser;
            _validationsRegister = validationsRegister;
            _validationsLogin = validationsLogin;
            _tokenService = tokenService;
            _roleManager = roleManager;
        }
        public async Task<ResultOfT<ApplicationUser>> CreateUser(UserDto dto, string requestinguserId)
        {
            var userAccount = await _userManager.FindByIdAsync(requestinguserId);
            if (userAccount == null) return UnsuccessfulResult<ApplicationUser>(["NotFound"]);

            var validationResult = await Validation(dto, _validationsUser);
            if (!validationResult.IsSuccess)
                return UnsuccessfulResult<ApplicationUser>(validationResult.Error!);

            var duplicateResult = await this.CheckingDuplicates(dto.NationalId, requestinguserId);
            if (!duplicateResult.IsSuccess)
                return UnsuccessfulResult<ApplicationUser>(duplicateResult.Error!);

            _mapper.Map(dto, userAccount);
            await _userRepository.Update(userAccount);

            return SuccessfulResult(userAccount);
        }
        public async Task<ResultOfT<List<UserListDto>>> ReadAllUser(string requestinguserId, string requestingUserRole)
        {
            var usersList = new List<UserListDto>();
            if (requestingUserRole == "Manager")
            {
                var allUsersInfo = await _userRepository.GetUsersWithRoles();
                usersList.AddRange(allUsersInfo.Where(u => u.Role != "Manager"));
            }
            else if (requestingUserRole == "Admin")
            {
                var usersInfo = await _userRepository.GetUsersWithRoles();
                usersList.AddRange(usersInfo.Where(u => u.Role == "User"));
            }
            else if (requestingUserRole == "User")
            {
                var user = await _userRepository.GetById(requestinguserId);
                if (user == null) return UnsuccessfulResult<List<UserListDto>>(["NotFound"]);
                var userInfo = _mapper.Map<UserListDto>(user);
                userInfo.Role = requestingUserRole;
                usersList.Add(userInfo);
            }
            return SuccessfulResult(usersList);
        }
        public async Task<ResultOfT<UserListDto>> ReadOneUser(string targetUserId, string requestingUserId)
        {
            var targetUser = await _userRepository.GetById(targetUserId);
            if (targetUser == null) return UnsuccessfulResult<UserListDto>(["NotFound"]);

            var permission = await CanManageUser(targetUser, requestingUserId);
            if (!permission.IsSuccess)
                return UnsuccessfulResult<UserListDto>(permission.Error!);

            var roles = await _userManager.GetRolesAsync(targetUser);
            var userDto = _mapper.Map<UserListDto>(targetUser);
            userDto.Role = roles.FirstOrDefault() ?? "Unknown";

            return SuccessfulResult(userDto);
        }
        public async Task<Result> UpdateUser(UserDto dto, string targetUserId, string requestingUserId)
        {
            var targetUser = await _userRepository.GetById(targetUserId);
            if (targetUser == null) return Unsuccessful(["NotFound"]);

            var permission = await CanManageUser(targetUser, requestingUserId);
            if (!permission.IsSuccess)
                return Unsuccessful(permission.Error!);

            var validationResult = await Validation(dto, _validationsUser);
            if (!validationResult.IsSuccess)
                return Unsuccessful(validationResult.Error!);

            var duplicateResult = await CheckingDuplicates(dto.NationalId, targetUserId);
            if (!duplicateResult.IsSuccess)
                return Unsuccessful(duplicateResult.Error!);

            _mapper.Map(dto, targetUser);
            await _userRepository.Update(targetUser);
            return Successful();
        }
        public async Task<Result> DeleteUser(string targetUserId, string requestingUserId)
        {
            var targetUser = await _userRepository.GetById(targetUserId);
            if (targetUser == null)
                return Unsuccessful(["NotFound"]);

            var permission = await CanManageUser(targetUser, requestingUserId);
            if (!permission.IsSuccess)
                return Unsuccessful(permission.Error!);

            var deletedAccount = await _userManager.DeleteAsync(targetUser);
            if (!deletedAccount.Succeeded)
                return Unsuccessful(["AccountDeletionFailed"]);

            return Successful();
        }
        public async Task<ResultOfT<UserListDto>> GetByNationalId(string nationalId, string requestingUserId)
        {
            var targetUser = await _userRepository.GetByNationalId(nationalId);
            if (targetUser == null)
                return UnsuccessfulResult<UserListDto>(["NotFound"]);

            var permission = await CanManageUser(targetUser, requestingUserId);
            if (!permission.IsSuccess)
                return UnsuccessfulResult<UserListDto>(permission.Error!);

            var role = (await _userManager.GetRolesAsync(targetUser)).FirstOrDefault();

            var userDto = _mapper.Map<UserListDto>(targetUser);
            userDto.Role = role ?? "Unknown";

            return SuccessfulResult(userDto);
        }
        public async Task<ResultOfT<AuthTokenDto>> Register(RegisterDto dto)
        {
            var validationResult = await this.Validation(dto, _validationsRegister);
            if (!validationResult.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(validationResult.Error!);

            var createUser = await this.CreateUserAccount(dto);
            if (!createUser.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(createUser.Error!);

            var getUserClaim = await this.GetUserClaims(createUser.Data!);
            if (!getUserClaim.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(getUserClaim.Error!);

            var createUserSession = await this.CreateUserSession(createUser.Data!, getUserClaim.Data!);
            if (!createUserSession.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(createUserSession.Error!);
            return SuccessfulResult(createUserSession.Data!);
        }
        public async Task<ResultOfT<AuthTokenDto>> Login(LoginDto dto)
        {
            var validationResult = await Validation(dto, _validationsLogin);
            if (!validationResult.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(validationResult.Error!);

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return UnsuccessfulResult<AuthTokenDto>(["NotFound"]);

            var checkPassword = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!checkPassword)
                return UnsuccessfulResult<AuthTokenDto>(["IncorrectPassword"]);

            var getUserClaim = await this.GetUserClaims(user);
            if (!getUserClaim.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(getUserClaim.Error!);

            var createUserSession = await this.CreateUserSession(user, getUserClaim.Data!);
            if (!createUserSession.IsSuccess)
                return UnsuccessfulResult<AuthTokenDto>(createUserSession.Error!);
            return SuccessfulResult(createUserSession.Data!);
        }
        public async Task<Result> AssignRole(AssignRoleDto dto)
        {
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null) return Unsuccessful(["NotFound"]);

            var currentRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
            if (currentRole == "Manager") return Unsuccessful(["CannotChangeManagerRole"]);

            if (!this.IsAssignableRole(dto.RoleName)) return Unsuccessful(["InvalidRole"]);

            if (dto.RoleName == currentRole) return Successful();

            var changeUserRole = await this.ChangeUserRole(user, currentRole!, dto.RoleName);
            if (!changeUserRole.IsSuccess) return Unsuccessful(changeUserRole.Error!);

            return Successful();
        }
        public async Task<ResultOfT<AuthTokenDto>> TokenRenewal(RefreshTokenDto dto)
        {
            var userToken = await this.GetValidUserToken(dto.Token);
            if(!userToken.IsSuccess) return UnsuccessfulResult<AuthTokenDto>(userToken.Error!);
            var session = userToken.Data;

            var tokenOwner = await _userManager.FindByIdAsync(session!.UserId);
            if (tokenOwner == null) return UnsuccessfulResult<AuthTokenDto>(["NotFound"]);

            var getUserClaim = await this.GetUserClaims(tokenOwner);
            if (!getUserClaim.IsSuccess) return UnsuccessfulResult<AuthTokenDto>(getUserClaim.Error!);

            var renewSessionTokens = await this.RenewSessionTokens(session!, getUserClaim.Data!);
            if(!renewSessionTokens.IsSuccess) return UnsuccessfulResult<AuthTokenDto>(renewSessionTokens.Error!);

            return SuccessfulResult(renewSessionTokens.Data!);
        }
        public async Task<ResultOfT<bool>> TokenRevocation(RefreshTokenDto dto)
        {
            var userToken = await this.GetValidUserToken(dto.Token);
            if (!userToken.IsSuccess) return UnsuccessfulResult<bool>(userToken.Error!);
            var session = userToken.Data;

            await _userRepository.RevokeUserToken(session!);
            return SuccessfulResult(true);
        }


        private async Task<Result> CanManageUser(ApplicationUser targetUser, string requestingUserId)
        {
            var requestingUser = await _userManager.FindByIdAsync(requestingUserId);
            if (requestingUser == null)
                return Unsuccessful(["NotFound"]);

            var requestingUserRole = (await _userManager.GetRolesAsync(requestingUser)).FirstOrDefault();
            switch (requestingUserRole)
            {
                case "Manager":
                    return Successful();
                case "Admin":
                    {
                        var targetRole = (await _userManager.GetRolesAsync(targetUser)).FirstOrDefault();
                        if (targetRole == "User")
                            return Successful();
                    }
                    break;
                case "User":
                    {
                        if (targetUser.Id == requestingUserId)
                            return Successful();
                    }
                    break;
            }
            return Unsuccessful(["Forbidden"]);
        }
        private async Task<ResultOfT<ApplicationUser>> CreateUserAccount(RegisterDto dto)
        {
            var userAccount = _mapper.Map<ApplicationUser>(dto);
            var createAccount = await _userManager.CreateAsync(userAccount, dto.Password);
            if (!createAccount.Succeeded) return UnsuccessfulResult<ApplicationUser>(["RegisterFailed"]);

            var addRole = await _userManager.AddToRoleAsync(userAccount, "User");
            if (!addRole.Succeeded)
            {
                await _userManager.DeleteAsync(userAccount);
                return UnsuccessfulResult<ApplicationUser>(["RoleAssignmentFailed"]);
            }
            return SuccessfulResult(userAccount);
        }
        private async Task<ResultOfT<List<Claim>>> GetUserClaims(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var role = await _roleManager.FindByNameAsync(roles.FirstOrDefault()!);
            if (role == null) return UnsuccessfulResult<List<Claim>>(["RoleNotFound"]);

            var claims = await _roleManager.GetClaimsAsync(role);
            var userClaims = claims.ToList();

            userClaims.Add(new Claim(ClaimTypes.Role, role.Name!));
            return SuccessfulResult(userClaims);
        }
        private async Task<ResultOfT<AuthTokenDto>> CreateUserSession(ApplicationUser user, List<Claim> claims)
        {
            var accessToken = _tokenService.GenerateAccessToken(user.Id, claims);
            var refreshToken = _tokenService.GenerateRefreshToken();
            var hashRefreshToken = _tokenService.HashRefreshToken(refreshToken);
            var sessionId = Guid.NewGuid();

            var date = DateTimeOffset.UtcNow;

            var userToken = new ApplicationUserToken
            {
                UserId = user.Id,
                LoginProvider = "UserManagement",
                Value = hashRefreshToken,
                Name = sessionId.ToString(),
                SessionId = sessionId,
                AccessTokenJti = accessToken.Jti,
                RefreshTokenExpiresAt = date.AddDays(7),
                CreatedAt = date,
                RevokedAt = null
            };
            await _userRepository.AddUserToken(userToken);

            var tokenDto = new AuthTokenDto
            {
                AccessToken = accessToken.AccessToken,
                RefreshToken = refreshToken
            };
            return SuccessfulResult<AuthTokenDto>(tokenDto);
        }
        private bool IsAssignableRole(string roleName)
        {
            return roleName == "Admin" || roleName == "User";
        }
        private async Task<Result> ChangeUserRole(ApplicationUser user, string currentRole, string newRole)
        {
            var removeRole = await _userManager.RemoveFromRoleAsync(user, currentRole!);
            if (!removeRole.Succeeded) return Unsuccessful(["RemovingFailed"]);

            var addNewRole = await _userManager.AddToRoleAsync(user, newRole);
            if (!addNewRole.Succeeded) return Unsuccessful(["AddingFailed"]);

            return Successful();
        }
        private async Task<ResultOfT<ApplicationUserToken>> GetValidUserToken(string refreshToken)
        {
            var refreshTokenHash = _tokenService.HashRefreshToken(refreshToken);

            var userToken = await _userRepository.GetUserTokenByRefreshTokenHash(refreshTokenHash);
            if (userToken == null) return UnsuccessfulResult<ApplicationUserToken>(["Invalid"]);
            if (userToken.RevokedAt != null) return UnsuccessfulResult<ApplicationUserToken>(["Revoked"]);
            if (userToken.RefreshTokenExpiresAt <= DateTimeOffset.UtcNow) return UnsuccessfulResult<ApplicationUserToken>(["Expired"]);

            return SuccessfulResult(userToken);
        }
        private async Task<ResultOfT<AuthTokenDto>> RenewSessionTokens(ApplicationUserToken session, List<Claim> claims)
        {
            var newAccessToken = _tokenService.GenerateAccessToken(session.UserId, claims);
            var newRefreshToken = _tokenService.GenerateRefreshToken();
            var newHashRefreshToken = _tokenService.HashRefreshToken(newRefreshToken);

            session.Value = newHashRefreshToken;
            session.AccessTokenJti = newAccessToken.Jti;
            session.RefreshTokenExpiresAt = DateTimeOffset.UtcNow.AddDays(7);
            session.RevokedAt = null;

            await _userRepository.SaveChangesAsync();

            var authToken = new AuthTokenDto
            {
                AccessToken = newAccessToken.AccessToken,
                RefreshToken = newRefreshToken
            };

            return SuccessfulResult(authToken);
        }
        private async Task<Result> CheckingDuplicates(string nationalId, string? id)
        {
            var duplicateNationalId = await _userRepository.ExistsByNationalId(nationalId, id);

            if (duplicateNationalId)
                return Unsuccessful(["NationalId"]);

            return Successful();
        }
        private async Task<Result> Validation<T>(T dto, IValidator<T> validator)
        {
            var validationResult = await validator.ValidateAsync(dto);
            if (!validationResult.IsValid)
                return Unsuccessful(validationResult.Errors.Select(e => e.ErrorMessage).ToList());
            return Successful();
        }
        private ResultOfT<T> UnsuccessfulResult<T>(List<string> error)
        {
            return new ResultOfT<T>
            {
                IsSuccess = false,
                Error = error
            };
        }
        private ResultOfT<T> SuccessfulResult<T>(T data)
        {
            return new ResultOfT<T>
            {
                IsSuccess = true,
                Data = data
            };
        }
        private Result Unsuccessful(List<string> error)
        {
            return new Result
            {
                IsSuccess = false,
                Error = error
            };
        }
        private Result Successful()
        {
            return new Result
            {
                IsSuccess = true
            };
        }
    }
}