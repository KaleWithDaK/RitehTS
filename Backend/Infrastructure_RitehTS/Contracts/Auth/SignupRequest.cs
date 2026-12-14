using System.ComponentModel.DataAnnotations;

namespace Infrastructure_RitehTS.Contracts.Auth;

public sealed record SignupRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = null!;

    [Required, MinLength(3), MaxLength(50)]
    public string Username { get; init; } = null!;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; init; } = null!;
}
