using Identity_RitehTS.Interfaces;
using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_RitehTS.Repositories;

public sealed class DepartementRepository(AppDbContext db) : IDepartementRepository
{
    public Task<bool> ExistsAsync(Guid departementId, CancellationToken ct = default) =>
        db.Departements.AnyAsync(d => d.DepartementId == departementId, ct);
}
