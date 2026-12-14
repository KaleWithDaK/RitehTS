using Infrastructure_RitehTS.Contracts.Auth;
using Infrastructure_RitehTS.Contracts.Interfaces;
using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure_RitehTS.Services;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService,
    TimeProvider timeProvider) : IAuthService
{
    // Verified against when the email is unknown, so both failure paths take the same time.
    private static readonly Lazy<string> DummyHash =
        new(() => new PasswordHasher<User>().HashPassword(new User(), Guid.NewGuid().ToString()));

    public async Task<AuthResult> SignupAsync(SignupRequest request, CancellationToken ct = default)
    {
        var email = NormalizeEmail(request.Email);
        var username = request.Username.Trim();

        if (await users.EmailExistsAsync(email, ct))
            return AuthResult.Fail(AuthError.EmailTaken);

        if (await users.UsernameExistsAsync(username, ct))
            return AuthResult.Fail(AuthError.UsernameTaken);

        var user = new User
        {
            Email = email,
            Username = username,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        users.Add(user);
        await users.SaveChangesAsync(ct);

        return AuthResult.Success(BuildResponse(user));
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetActiveByEmailAsync(NormalizeEmail(request.Email), ct);
        if (user is null)
        {
            passwordHasher.VerifyHashedPassword(new User(), DummyHash.Value, request.Password);
            return AuthResult.Fail(AuthError.InvalidCredentials);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return AuthResult.Fail(AuthError.InvalidCredentials);

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await users.SaveChangesAsync(ct);
        }

        return AuthResult.Success(BuildResponse(user));
    }

    private AuthResponse BuildResponse(User user)
    {
        var token = tokenService.CreateToken(user);
        var userDto = new UserDto(
            user.UserId,
            user.Email,
            user.Username,
            AppRoles.For(user),
            user.Roles.Select(r => r.DepartementId).Distinct().ToList());

        return new AuthResponse(token.Token, token.ExpiresAt, userDto);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
