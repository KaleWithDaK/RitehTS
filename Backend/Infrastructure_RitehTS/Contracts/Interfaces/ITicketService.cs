using Infrastructure_RitehTS.Contracts.Tickets;

namespace Infrastructure_RitehTS.Contracts.Interfaces;

public interface ITicketService
{
    Task<IReadOnlyList<TicketDto>> GetUnresolvedAsync(CancellationToken ct = default);
    Task<TicketDto> CreateAsync(Guid userId, CreateTicketRequest request, CancellationToken ct = default);
    Task<AssignServicemanResult> AssignServicemanAsync(Guid leadId, Guid ticketId, AssignServicemanRequest request, CancellationToken ct = default);
    Task<DeleteTicketResult> DeleteAsync(Guid leadId, Guid ticketId, CancellationToken ct = default);
    Task<UpdateResolveStateResult> UpdateResolveStateAsync(Guid callerId, Guid ticketId, UpdateResolveStateRequest request, CancellationToken ct = default);
}
