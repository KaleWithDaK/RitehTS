using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record TicketDto(
    Guid Id,
    string TicketName,
    string TicketBody,
    Importance Importance,
    DateTime CreatedAt,
    TicketUserDto CreatedBy,
    IReadOnlyList<ResolveDto> Resolves);

public sealed record TicketUserDto(Guid Id, string Username);

public sealed record ResolveDto(
    Guid Id,
    TicketUserDto Serviceman,
    Guid DepartementId,
    string DepartementName,
    ResolveState State);
