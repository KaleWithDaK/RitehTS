using Ticket_RitehTS.Entities;

namespace Ticket_RitehTS.Interfaces;

public interface ITicketRepository
{
    Task<TicketPage> GetPageAsync(TicketScope scope, TicketFilter filter, CancellationToken ct = default);
    Task<bool> IsVisibleAsync(Guid ticketId, TicketScope scope, CancellationToken ct = default);
    Task<Ticket?> GetByIdAsync(Guid ticketId, CancellationToken ct = default);
    void Add(Ticket ticket);
    Task<bool> AssignAsync(Guid ticketId, Guid departementId, IReadOnlyCollection<Resolve> assignments, DateTime now, CancellationToken ct = default);
    Task<bool> TryStartUnassignedAsync(Resolve resolve, DateTime now, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid ticketId, CancellationToken ct = default);
    Task UpdateResolvesAsync(Guid ticketId, IReadOnlyCollection<Guid> resolveIds, ResolveChange change, DateTime now, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>Null HoursSpent or Note leaves the stored value as it is.</summary>
public sealed record ResolveChange(ResolveState State, decimal? HoursSpent = null, string? Note = null);
