using Identity_RitehTS.Entities;

namespace Identity_RitehTS.Interfaces;

public interface IUserRepository
{
    Task<User?> GetActiveByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default);
    Task<bool> IsActiveAsync(Guid userId, CancellationToken ct = default);
    void Add(User user);
    Task SaveChangesAsync(CancellationToken ct = default);
}
