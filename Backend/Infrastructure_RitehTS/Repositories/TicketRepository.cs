using Infrastructure_RitehTS.Persistence;
using Microsoft.EntityFrameworkCore;
using Ticket_RitehTS.Entities;
using Ticket_RitehTS.Interfaces;

namespace Infrastructure_RitehTS.Repositories;

public sealed class TicketRepository(AppDbContext db) : ITicketRepository
{
    public async Task<TicketPage> GetPageAsync(TicketScope scope, TicketFilter filter, CancellationToken ct = default)
    {
        var tickets = VisibleTo(WithDetails(), scope);

        if (filter.Statuses.Count > 0)
            tickets = tickets.Where(t => filter.Statuses.Contains(t.Status));

        // Categories are at most three levels deep; filtering by a group includes everything below it.
        if (filter.CategoryId is { } categoryId)
            tickets = tickets.Where(t => t.CategoryId == categoryId
                                         || t.Category!.ParentCategoryId == categoryId
                                         || t.Category!.ParentCategory!.ParentCategoryId == categoryId);

        var totalCount = await tickets.CountAsync(ct);
        var items = await tickets
            // Unresolved first, then by the most important Resolve; tickets nobody is assigned to yet come last.
            .OrderBy(t => t.ResolvedAt != null)
            .ThenBy(t => t.Resolves
                .Select(r => r.Importance == Importance.AsSoonAsPossible ? 0 : r.Importance == Importance.Urgent ? 1 : 2)
                .Min(rank => (int?)rank) ?? 3)
            .ThenBy(t => t.CreatedAt)
            .ThenBy(t => t.TicketId)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(ct);

        return new TicketPage(items, totalCount);
    }

    public Task<bool> IsVisibleAsync(Guid ticketId, TicketScope scope, CancellationToken ct = default) =>
        VisibleTo(db.Tickets, scope).AnyAsync(t => t.TicketId == ticketId, ct);

    public Task<Ticket?> GetByIdAsync(Guid ticketId, CancellationToken ct = default) =>
        WithDetails().FirstOrDefaultAsync(t => t.TicketId == ticketId, ct);

    public void Add(Ticket ticket) => db.Tickets.Add(ticket);

    // Adds a Resolve per assignment, or updates the existing one of a serviceman who is already on the ticket.
    // Returns false, changing nothing, if the ticket has been resolved in the meantime.
    public async Task<bool> AssignAsync(
        Guid ticketId, Guid departementId, IReadOnlyCollection<Resolve> assignments, DateTime now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var ticket = await LockAsync(ticketId, ct);
        if (ticket.ResolvedAt is not null)
            return false;

        var added = new List<Resolve>();
        foreach (var assignment in assignments)
        {
            var existing = ticket.Resolves.FirstOrDefault(r => r.UserId == assignment.UserId);
            if (existing is null)
                added.Add(assignment);
            else
                existing.Reassign(assignment.Importance, assignment.EstimatedHours, assignment.Deadline);
        }

        ticket.DepartementId ??= departementId;
        await AddResolvesAsync(ticket, added, now, ct);

        await transaction.CommitAsync(ct);
        return true;
    }

    // Returns false, changing nothing, if somebody is on the ticket by now.
    public async Task<bool> TryStartUnassignedAsync(Resolve resolve, DateTime now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var ticket = await LockAsync(resolve.TicketId, ct);
        if (ticket.Resolves.Count > 0)
            return false;

        await AddResolvesAsync(ticket, [resolve], now, ct);

        await transaction.CommitAsync(ct);
        return true;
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

    // Changes the given Resolves and refreshes the ticket's status. When that resolves the ticket, it moves from
    // unresolved to resolved on each involved departement's counters; when it reopens the ticket, it moves back.
    public async Task UpdateResolvesAsync(
        Guid ticketId, IReadOnlyCollection<Guid> resolveIds, ResolveChange change, DateTime now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var ticket = await LockAsync(ticketId, ct);
        var wasResolved = ticket.ResolvedAt is not null;

        foreach (var resolve in ticket.Resolves.Where(r => resolveIds.Contains(r.ResolveId)))
        {
            resolve.State = change.State;
            resolve.HoursSpent = change.HoursSpent ?? resolve.HoursSpent;
            resolve.Note = change.Note ?? resolve.Note;
        }

        ticket.RefreshStatus(now);
        await db.SaveChangesAsync(ct);

        var isResolved = ticket.ResolvedAt is not null;
        if (isResolved != wasResolved)
        {
            var departements = db.Departements.Where(d => db.Resolves.Any(r => r.TicketId == ticketId && r.DepartementId == d.DepartementId));
            if (isResolved)
                await departements.ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.ResolvedTicketAmount, d => d.ResolvedTicketAmount + 1)
                    .SetProperty(d => d.UnresolvedTicketAmount, d => d.UnresolvedTicketAmount > 0 ? d.UnresolvedTicketAmount - 1 : 0), ct);
            else
                await departements.ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.UnresolvedTicketAmount, d => d.UnresolvedTicketAmount + 1)
                    .SetProperty(d => d.ResolvedTicketAmount, d => d.ResolvedTicketAmount > 0 ? d.ResolvedTicketAmount - 1 : 0), ct);
        }

        await transaction.CommitAsync(ct);
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    // Loads the ticket with its Resolves and locks its row until the transaction ends,
    // so concurrent changes to the same ticket are handled one after the other.
    private async Task<Ticket> LockAsync(Guid ticketId, CancellationToken ct)
    {
        var ticket = await db.Tickets
            .FromSql($"""SELECT * FROM "Ticket" WHERE "Ticket_ID" = {ticketId} FOR UPDATE""")
            .SingleAsync(ct);
        await db.Entry(ticket).Collection(t => t.Resolves).LoadAsync(ct);
        return ticket;
    }

    // Saves the ticket together with its new Resolves, and counts it as one more unresolved ticket
    // for every departement that was not working on it before.
    private async Task AddResolvesAsync(Ticket ticket, IReadOnlyCollection<Resolve> resolves, DateTime now, CancellationToken ct)
    {
        var newDepartements = resolves.Select(r => r.DepartementId)
            .Except(ticket.Resolves.Select(r => r.DepartementId))
            .ToList();

        db.Resolves.AddRange(resolves);
        ticket.RefreshStatus(now);
        await db.SaveChangesAsync(ct);

        if (newDepartements.Count > 0)
        {
            await db.Departements
                .Where(d => newDepartements.Contains(d.DepartementId))
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.UnresolvedTicketAmount, d => d.UnresolvedTicketAmount + 1), ct);
        }
    }

    // Everyone sees tickets they opened, reported or worked on. Leads also see the tickets of their departements,
    // tickets their servicemen work on, and old tickets that have no departement yet.
    private static IQueryable<Ticket> VisibleTo(IQueryable<Ticket> tickets, TicketScope scope)
    {
        if (scope.SeesAll)
            return tickets;

        var isLead = scope.LeadDepartementIds.Count > 0;
        return tickets.Where(t =>
            t.UserId == scope.UserId
            || t.ReportedByUserId == scope.UserId
            || t.Resolves.Any(r => r.UserId == scope.UserId || scope.LeadDepartementIds.Contains(r.DepartementId))
            || (t.DepartementId == null ? isLead : scope.LeadDepartementIds.Contains(t.DepartementId.Value)));
    }

    private IQueryable<Ticket> WithDetails() =>
        db.Tickets
            .AsNoTracking()
            .Include(t => t.User)
            .Include(t => t.ReportedBy)
            .Include(t => t.Departement)
            .Include(t => t.Category).ThenInclude(c => c!.ParentCategory)
            .Include(t => t.Location)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.User)
            .Include(t => t.Resolves).ThenInclude(r => r.Serviceman).ThenInclude(role => role.Departement)
            .AsSplitQuery();
}
