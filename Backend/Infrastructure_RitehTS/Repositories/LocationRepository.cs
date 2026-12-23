using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Repositories;

public sealed class LocationRepository(AppDbContext db) : ILocationRepository
{
    public Task<bool> ExistsAsync(Guid locationId, CancellationToken ct = default) =>
        db.Locations.AnyAsync(l => l.LocationId == locationId, ct);
}
