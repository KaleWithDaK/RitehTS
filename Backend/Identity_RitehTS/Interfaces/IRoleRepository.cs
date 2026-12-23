using Identity_RitehTS.Entities;

namespace Identity_RitehTS.Interfaces;

public interface IRoleRepository
{
    Task<IReadOnlyList<Guid>> GetDepartementIdsAsync(Guid userId, RoleType roleType, CancellationToken ct = default);
    Task<SystemRole?> GetSystemRoleAsync(Guid userId, CancellationToken ct = default);
}
