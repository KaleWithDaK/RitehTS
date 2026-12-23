using System.ComponentModel.DataAnnotations;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record GetTicketsRequest
{
    // Can be repeated (?status=Open&status=Received). Leave empty for every status.
    public IReadOnlyList<TicketStatus>? Status { get; init; }

    // Includes the subcategories of the given category.
    public Guid? CategoryId { get; init; }

    [Range(1, 100000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
