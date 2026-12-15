using Ticket_RitehTS.Entities;

namespace Ticket_RitehTS.Interfaces;

public interface ITicketRepository
{
    Task<IReadOnlyList<Ticket>> GetUnresolvedAsync(CancellationToken ct = default);
    Task<Ticket?> GetByIdAsync(Guid ticketId, CancellationToken ct = default);
    void Add(Ticket ticket);
    Task AddResolveAsync(Resolve resolve, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid ticketId, CancellationToken ct = default);
    Task UpdateResolveStatesAsync(Guid ticketId, IReadOnlyCollection<Guid> resolveIds, ResolveState state, DateTime now, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
