using System.ComponentModel.DataAnnotations;

namespace Infrastructure_RitehTS.Contracts.Auth;

public sealed record LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; init; } = null!;

    [Required]
    public string Password { get; init; } = null!;
}
