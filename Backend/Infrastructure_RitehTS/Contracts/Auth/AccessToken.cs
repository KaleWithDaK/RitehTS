namespace Infrastructure_RitehTS.Contracts.Auth;

public sealed record AccessToken(string Token, DateTime ExpiresAt);
