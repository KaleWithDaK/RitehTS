namespace Ticket_RitehTS.Interfaces;

/// <summary>Which tickets a user may see.</summary>
public sealed record TicketScope(Guid UserId, IReadOnlyList<Guid> LeadDepartementIds, bool SeesAll);
