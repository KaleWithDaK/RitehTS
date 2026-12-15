using Ticket_RitehTS.Entities;

namespace Ticket_RitehTS.Interfaces;

public interface ITicketRepository
{
    Task<IReadOnlyList<Ticket>> GetUnresolvedAsync(CancellationToken ct = default);
    Task<Ticket?> GetByIdAsync(Guid ticketId, CancellationToken ct = default);
    void Add(Ticket ticket);
    Task SaveChangesAsync(CancellationToken ct = default);
}
