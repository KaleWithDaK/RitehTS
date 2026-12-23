using System.ComponentModel.DataAnnotations;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record UpdateResolveStateRequest
{
    [Required]
    public ResolveState? State { get; init; }

    // Leads only: the serviceman whose Resolve to update. Leave empty to update every Resolve
    // on the ticket that belongs to a departement the lead leads.
    public Guid? ServicemanId { get; init; }

    // Total time spent so far, not an addition to the previous value. Leave empty to keep that value.
    [Range(0, 1000)]
    public decimal? HoursSpent { get; init; }

    // What was done, or what is still needed. Replaces the previous note; leave empty to keep it.
    [MaxLength(2000)]
    public string? Note { get; init; }
}
