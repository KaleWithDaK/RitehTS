using Identity_RitehTS.Entities;

namespace Ticket_RitehTS.Entities;

public class Ticket
{
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }
    public string TicketName { get; set; } = null!;
    public string TicketBody { get; set; } = null!;
    public Importance Importance { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public User User { get; set; } = null!;
    public ICollection<Resolve> Resolves { get; set; } = [];
}
