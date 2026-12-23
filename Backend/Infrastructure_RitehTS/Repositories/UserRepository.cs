using Infrastructure_RitehTS.Persistence;
using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_RitehTS.Repositories;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetActiveByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Email == email, ct);

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower(), ct);

    public Task<bool> IsActiveAsync(Guid userId, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.UserId == userId && u.DeletedAt == null, ct);

    public void Add(User user) => db.Users.Add(user);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
