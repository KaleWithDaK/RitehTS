using Identity_RitehTS.Entities;
using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_RitehTS.Repositories;

public sealed class RoleRepository(AppDbContext db) : IRoleRepository
{
    public async Task<IReadOnlyList<Guid>> GetDepartementIdsAsync(Guid userId, RoleType roleType, CancellationToken ct = default) =>
        await db.Roles
            .Where(r => r.UserId == userId && r.RoleType == roleType && r.User.DeletedAt == null)
            .Select(r => r.DepartementId)
            .ToListAsync(ct);

    public Task<SystemRole?> GetSystemRoleAsync(Guid userId, CancellationToken ct = default) =>
        db.Users
            .Where(u => u.UserId == userId && u.DeletedAt == null)
            .Select(u => u.SystemRole)
            .FirstOrDefaultAsync(ct);
}
