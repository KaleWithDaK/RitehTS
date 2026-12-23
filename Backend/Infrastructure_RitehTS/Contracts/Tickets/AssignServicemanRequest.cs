using System.ComponentModel.DataAnnotations;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record AssignServicemanRequest
{
    // Servicemen who are already on the ticket are reassigned with the new values.
    [Required, MinLength(1), MaxLength(50)]
    public IReadOnlyList<Guid>? ServicemanIds { get; init; }

    [Required]
    public Importance? Importance { get; init; }

    // Per serviceman.
    [Range(0.25, 1000)]
    public decimal? EstimatedHours { get; init; }

    public DateTimeOffset? Deadline { get; init; }
}
