using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace API_RitehTS.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ControllerBase
{
    [HttpPost("signup")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Signup(SignupRequest request, CancellationToken ct)
    {
        var result = await authService.SignupAsync(request, ct);
        return result.Error switch
        {
            AuthError.None => StatusCode(StatusCodes.Status201Created, result.Response),
            AuthError.EmailTaken => Problem("Email is already registered.", statusCode: StatusCodes.Status409Conflict),
            AuthError.UsernameTaken => Problem("Username is already taken.", statusCode: StatusCodes.Status409Conflict),
            _ => Problem(statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, ct);
        return result.Succeeded
            ? Ok(result.Response)
            : Problem("Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public ActionResult<UserDto> Me()
    {
        return new UserDto(
            Guid.Parse(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value),
            User.FindFirst(JwtRegisteredClaimNames.Email)!.Value,
            User.FindFirst(JwtRegisteredClaimNames.UniqueName)!.Value,
            User.FindAll(AppClaims.Role).Select(c => c.Value).ToList(),
            User.FindAll(AppClaims.DepartementId).Select(c => Guid.Parse(c.Value)).ToList());
    }
}
