using System.ComponentModel.DataAnnotations;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record CreateTicketRequest
{
    [Required, MaxLength(200)]
    public string TicketName { get; init; } = null!;

    [Required, MaxLength(10000)]
    public string TicketBody { get; init; } = null!;
}
