using System.ComponentModel.DataAnnotations;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record AssignServicemanRequest
{
    [Required]
    public Guid? ServicemanId { get; init; }

    [Required]
    public Importance? Importance { get; init; }
}
