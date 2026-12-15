using Infrastructure_RitehTS.Contracts.Tickets;

namespace Infrastructure_RitehTS.Contracts.Interfaces;

public interface ITicketService
{
    Task<IReadOnlyList<TicketDto>> GetUnresolvedAsync(CancellationToken ct = default);
    Task<TicketDto> CreateAsync(Guid userId, CreateTicketRequest request, CancellationToken ct = default);
}
