using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Repositories;

public sealed class TicketRepository(AppDbContext db) : ITicketRepository
{
    public async Task<IReadOnlyList<Ticket>> GetUnresolvedAsync(CancellationToken ct = default) =>
        await WithDetails()
            .Where(t => t.ResolvedAt == null)
            // Most important Resolve first; tickets nobody is assigned to yet come last.
            .OrderBy(t => t.Resolves
                .Select(r => r.Importance == Importance.AsSoonAsPossible ? 0 : r.Importance == Importance.Urgent ? 1 : 2)
                .Min(rank => (int?)rank) ?? 3)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync(ct);

    public Task<Ticket?> GetByIdAsync(Guid ticketId, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(t => t.TicketId == ticketId, ct);

    public void Add(Ticket ticket) => db.Tickets.Add(ticket);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    private IQueryable<Ticket> WithDetails() =>
        db.Tickets
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.User)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.Departement)
            .AsSplitQuery();
}
