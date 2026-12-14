namespace Infrastructure_RitehTS.Contracts.Auth;

public enum AuthError
{
    None,
    EmailTaken,
    UsernameTaken,
    InvalidCredentials
}

public sealed record AuthResult(AuthResponse? Response, AuthError Error)
{
    public bool Succeeded => Error == AuthError.None;

    public static AuthResult Success(AuthResponse response) => new(response, AuthError.None);
    public static AuthResult Fail(AuthError error) => new(null, error);
}
