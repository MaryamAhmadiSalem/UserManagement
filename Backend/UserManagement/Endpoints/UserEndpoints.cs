using System.Security.Claims;
using UserManagement.Application.DTO;
using UserManagement.Application.Interfaces;

namespace UserManagement.Endpoints
{
    public static class UserEndpoints
    {
        public static void MapUserEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/api/users", async (IUserService service, UserDto dto, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var user = await service.CreateUser(dto, requestingUserId!);
                if (user.IsSuccess)
                    return Results.Created($"/api/users/{user.Data?.Id}", user.Data);
                if (user.Error!.Any(e => e is "NationalId"))
                    return Results.Conflict(user.Error);
                return Results.BadRequest(user.Error);
            }).RequireAuthorization();

            app.MapGet("/api/users", async (IUserService service, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var requestingUserRole = httpContext.User.FindFirst(ClaimTypes.Role)?.Value;

                var userInfo = await service.ReadAllUser(requestingUserId!, requestingUserRole!);
                return Results.Ok(userInfo.Data);
            }).RequireAuthorization("UserRead");

            app.MapGet("/api/users/{targetUserId}", async (IUserService service, string targetUserId, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var user = await service.ReadOneUser(targetUserId, requestingUserId!);
                if (user.IsSuccess) return Results.Ok(user.Data);
                if (user.Error!.Contains("Forbidden")) return Results.Forbid();
                return Results.NotFound();
            }).RequireAuthorization("UserRead");

            app.MapPut("/api/users/{targetUserId}", async (IUserService service, UserDto dto, string targetUserId, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var user = await service.UpdateUser(dto, targetUserId, requestingUserId!);
                if (user.IsSuccess)
                    return Results.NoContent();
                if (user.Error!.Contains("NotFound"))
                    return Results.NotFound("User is not found.");
                if (user.Error!.Any(e => e is "NationalId"))
                    return Results.Conflict(user.Error);
                if (user.Error!.Contains("Forbidden"))
                    return Results.Forbid();
                return Results.BadRequest(user.Error);
            }).RequireAuthorization("UserUpdate");

            app.MapDelete("/api/users/{targetUserId}", async (IUserService service, string targetUserId, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var user = await service.DeleteUser(targetUserId, requestingUserId!);
                if (user.IsSuccess) return Results.NoContent();
                if (user.Error!.Contains("Forbidden"))
                    return Results.Forbid();
                return Results.NotFound("User not found!");
            }).RequireAuthorization("UserDelete");

            app.MapGet("/api/users/search/{nationalId}", async (IUserService service, string nationalId, HttpContext httpContext) =>
            {
                var requestingUserId = GetRequestingUserId(httpContext);
                var user = await service.GetByNationalId(nationalId, requestingUserId!);
                if (user.IsSuccess) return Results.Ok(user.Data);
                if (user.Error!.Contains("Forbidden")) return Results.Forbid();
                return Results.NotFound();
            }).RequireAuthorization("UserRead");

            app.MapPost("/api/register/user", async (IUserService service, RegisterDto dto) =>
            {
                var register = await service.Register(dto);
                if (register.IsSuccess) return Results.Ok(register.Data);
                if (register.Error!.Contains("RegisterFailed")) return Results.Unauthorized();
                return Results.BadRequest(register.Error);
            });

            app.MapPost("/api/login/user", async (IUserService service, LoginDto dto) =>
            {
                var login = await service.Login(dto);
                if (login.IsSuccess) return Results.Ok(login.Data);
                if (login.Error!.Contains("NotFound")) return Results.NotFound();
                if (login.Error!.Contains("IncorrectPassword")) return Results.Unauthorized();
                return Results.BadRequest(login.Error);
            });

            app.MapPost("/api/auth/logout", async (RefreshTokenDto dto, IUserService service) =>
            {
                var userTokenRevoked = await service.TokenRevocation(dto);
                if(!userTokenRevoked.IsSuccess) return Results.Unauthorized();
                return Results.Ok();
            }).RequireAuthorization();

            app.MapPost("/api/users/assign-role", async (AssignRoleDto dto, IUserService service) =>
            {
                var assignRoleUser = await service.AssignRole(dto);
                if (assignRoleUser.IsSuccess) return Results.Ok();
                return Results.BadRequest(assignRoleUser);
            }).RequireAuthorization("RolesAssign");

            app.MapPost("/api/token/renewal", async (RefreshTokenDto dto, IUserService service) =>
            {
                var renewalToken = await service.TokenRenewal(dto);
                if (renewalToken.IsSuccess) return Results.Ok(renewalToken.Data);
                if (renewalToken.Error!.Contains("NotFound")) return Results.NotFound();
                return Results.Unauthorized();
            });
        }
        private static string? GetRequestingUserId(HttpContext httpContext)
        {
            var requestingUserId = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return requestingUserId;
        }
    }
}