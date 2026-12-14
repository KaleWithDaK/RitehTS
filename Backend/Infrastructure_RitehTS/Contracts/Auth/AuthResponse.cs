namespace Infrastructure_RitehTS.Contracts.Auth;

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAt, UserDto User);

public sealed record UserDto(
    Guid Id,
    string Email,
    string Username,
    IReadOnlyList<string> Roles,
    IReadOnlyList<Guid> DepartementIds);
