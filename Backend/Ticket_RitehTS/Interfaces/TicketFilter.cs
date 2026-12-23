using Ticket_RitehTS.Entities;

namespace Ticket_RitehTS.Interfaces;

/// <summary>An empty <paramref name="Statuses"/> means every status; Page starts at 1.</summary>
public sealed record TicketFilter(IReadOnlyList<TicketStatus> Statuses, Guid? CategoryId, int Page, int PageSize);

public sealed record TicketPage(IReadOnlyList<Ticket> Items, int TotalCount);
