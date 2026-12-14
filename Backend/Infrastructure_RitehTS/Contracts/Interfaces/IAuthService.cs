using Infrastructure_RitehTS.Contracts.Auth;

namespace Infrastructure_RitehTS.Contracts.Interfaces;

public interface IAuthService
{
    Task<AuthResult> SignupAsync(SignupRequest request, CancellationToken ct = default);
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct = default);
}
