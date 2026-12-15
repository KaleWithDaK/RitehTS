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
}
