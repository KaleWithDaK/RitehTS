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

    // Inserts the Resolve and, if it is the departement's first Resolve on this ticket,
    // counts the ticket as one more unresolved ticket for that departement.
    public async Task AddResolveAsync(Resolve resolve, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var firstForDepartement = !await db.Resolves.AnyAsync(
            r => r.TicketId == resolve.TicketId && r.DepartementId == resolve.DepartementId, ct);

        db.Resolves.Add(resolve);
        await db.SaveChangesAsync(ct);

        if (firstForDepartement)
        {
            await db.Departements
                .Where(d => d.DepartementId == resolve.DepartementId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.UnresolvedTicketAmount, d => d.UnresolvedTicketAmount + 1), ct);
        }

        await transaction.CommitAsync(ct);
    }

    // Deletes the ticket (its Resolves cascade) and takes it off the counters of every departement working on it.
    public async Task<bool> DeleteAsync(Guid ticketId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var ticket = await db.Tickets
            .Where(t => t.TicketId == ticketId)
            .Select(t => new
            {
                IsResolved = t.ResolvedAt != null,
                DepartementIds = t.Resolves.Select(r => r.DepartementId).Distinct().ToList()
            })
            .FirstOrDefaultAsync(ct);
        if (ticket is null)
            return false;

        var departements = db.Departements.Where(d => ticket.DepartementIds.Contains(d.DepartementId));
        if (ticket.IsResolved)
            await departements.ExecuteUpdateAsync(s => s.SetProperty(
                d => d.ResolvedTicketAmount, d => d.ResolvedTicketAmount > 0 ? d.ResolvedTicketAmount - 1 : 0), ct);
        else
            await departements.ExecuteUpdateAsync(s => s.SetProperty(
                d => d.UnresolvedTicketAmount, d => d.UnresolvedTicketAmount > 0 ? d.UnresolvedTicketAmount - 1 : 0), ct);

        await db.Tickets.Where(t => t.TicketId == ticketId).ExecuteDeleteAsync(ct);

        await transaction.CommitAsync(ct);
        return true;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    private IQueryable<Ticket> WithDetails() =>
        db.Tickets
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.User)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.Departement)
            .AsSplitQuery();
}
