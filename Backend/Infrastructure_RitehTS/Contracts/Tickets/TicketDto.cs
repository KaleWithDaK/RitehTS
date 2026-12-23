using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record TicketDto(
    Guid Id,
    string TicketName,
    string TicketBody,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    TicketStatus Status,
    TicketUserDto CreatedBy,
    TicketUserDto? ReportedBy,
    TicketDepartementDto? Departement,
    TicketCategoryDto? Category,
    TicketLocationDto? Location,
    Guid? ParentTicketId,
    IReadOnlyList<ResolveDto> Resolves);

public sealed record TicketUserDto(Guid Id, string Username);

public sealed record TicketDepartementDto(Guid Id, string Name);

public sealed record TicketCategoryDto(Guid Id, string Name, string? ParentName);

public sealed record TicketLocationDto(Guid Id, string Name);

public sealed record ResolveDto(
    Guid Id,
    TicketUserDto Serviceman,
    Guid DepartementId,
    string DepartementName,
    Importance Importance,
    ResolveState State,
    decimal? EstimatedHours,
    decimal? HoursSpent,
    DateTime? Deadline,
    string? Note);
