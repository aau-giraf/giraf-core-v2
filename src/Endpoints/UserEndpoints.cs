using System.Security.Claims;

using giraf_core_v2.Utils;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace giraf_core_v2.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/users");

        group.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
        group.MapDelete("/{id:int}", DeleteCurrentUserAsync).RequireAuthorization();
        group.MapPatch("/me", UpdateCurrentUserAsync).RequireAuthorization();
        group.MapPut("/me/password", UpdateUserPasswordAsync).RequireAuthorization(); // burde password change indgå i update current user?
        group.MapPut("/me/email", UpdateUserEmailAsync).RequireAuthorization();
        group.MapPost("/login", LoginAsync).RequireRateLimiting("rateLimitByIp");
    }

    private static int GetCurrentUserIdAsync(ClaimsPrincipal currentUser)
    {
        return int.Parse(currentUser.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? throw new Exception("User ID not found in JWT claim!"));
    }

    private static async Task<Results<Ok<GetCurrentUserDTO>, NotFound>> GetCurrentUserAsync(UserService userService, TokenProvider tokenProvider, ClaimsPrincipal currentUser)
    {
        var user = await userService.GetCurrentUserAsync(GetCurrentUserIdAsync(currentUser));
        return user == null ? TypedResults.NotFound() : TypedResults.Ok(user);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, BadRequest<string>>> DeleteCurrentUserAsync(int id, UserService userService, ClaimsPrincipal currentUser)
    {
        var result = await userService.DeleteCurrentUserAsync(GetCurrentUserIdAsync(currentUser), id);
        return result switch
        {
            UserServiceResult.Succes => TypedResults.NoContent(),
            UserServiceResult.NotFound => TypedResults.NotFound(),
            UserServiceResult.Forbidden => TypedResults.Forbid(),
            UserServiceResult.CanNotDeleteSelf => TypedResults.BadRequest("You can not delete yourself"),
            _ => throw new InvalidOperationException($"Unexpected result: {result}")
        };
    }

    private static async Task<Results<BadRequest, NotFound, Ok<User>>> UpdateCurrentUserAsync(
        UserService userService, ClaimsPrincipal currentUser, [FromBody] UpdateUserRequestDTO? inputUser)
    {
        if (inputUser is null)
            return TypedResults.BadRequest();

        var user = await userService.UpdateCurrentUserAsync(GetCurrentUserIdAsync(currentUser), inputUser);
        return user == null ? TypedResults.NotFound() : TypedResults.Ok(user);
    }

    private static async Task<Results<BadRequest, NotFound, UnauthorizedHttpResult, NoContent>> UpdateUserPasswordAsync(UserService userService, ClaimsPrincipal currentUser, [FromBody] UpdatePasswordRequestDTO updatePassword)
    {
        var status = await userService.UpdateUserPasswordAsync(GetCurrentUserIdAsync(currentUser), updatePassword);

        return status switch
        {
            0 => TypedResults.NotFound(),
            1 => TypedResults.Unauthorized(),
            2 => TypedResults.NoContent(),
            _ => TypedResults.BadRequest(),
        };
    }

    public static async Task<Results<NoContent, Conflict<string>, NotFound, BadRequest<string>>> UpdateUserEmailAsync(UserService userService, ClaimsPrincipal currentUser, [FromBody] UpdateUserEmailDTO updateEmail)
    {
        var result = await userService.UpdateUserEmailAsync(GetCurrentUserIdAsync(currentUser), updateEmail);

        return result switch
        {
            UserServiceResult.Succes => TypedResults.NoContent(),
            UserServiceResult.NotFound => TypedResults.NotFound(),
            UserServiceResult.EmailTaken => TypedResults.Conflict("Email is already taken"),
            UserServiceResult.WrongPassword => TypedResults.BadRequest("Wrong password"),
            UserServiceResult.WrongOldEmail => TypedResults.BadRequest("Old email does not match"),
            UserServiceResult.EmailNotAllowedForCitizen => TypedResults.BadRequest("Citizens can not have an email"),
            _ => throw new InvalidOperationException($"Unexpected result: {result}")
        };
    }

    private static async Task<Results<Ok<LoginResultResponseDTO>, UnauthorizedHttpResult>> LoginAsync(
        UserService userService,
        HttpContext httpContext,
        [FromBody] LoginRequestDTO loginRequest
    )
    {
        var loginResponse = await userService.LoginAsync(loginRequest);

        if (loginResponse is null)
        {
            return TypedResults.Unauthorized();
        }

        // In addition to the DTO this endpoint returns, httpContext allows a cookie containing the JWT to be set.
        httpContext.Response.Cookies.Append("jwt", loginResponse.Jwt, new CookieOptions
        {
            HttpOnly = true, // Ensure the cookie can not be accessed by client side scripts.
            Secure = true,
            SameSite = SameSiteMode.Lax, // Send the cookie in requests under the same domain as the requester.
            Expires = DateTimeOffset.UtcNow.AddMilliseconds(
                double.Parse(Env.Get("JWT_MAX_AGE_MS")
                )),
            Path = "/" // The cookie can be used for all request paths.
        });

        return TypedResults.Ok(new LoginResultResponseDTO
        {
            FirstName = loginResponse.FirstName,
            LastName = loginResponse.LastName,
            Username = loginResponse.Username,
        });
    }
}