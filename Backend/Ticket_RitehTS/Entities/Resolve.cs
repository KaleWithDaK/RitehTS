using Identity_RitehTS.Entities;

namespace Ticket_RitehTS.Entities;

public class Resolve
{
    public Guid ResolveId { get; set; }
    public Guid TicketId { get; set; }
    public Guid DepartementId { get; set; }
    public Guid UserId { get; set; }
    public Importance Importance { get; set; }
    public ResolveState State { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public Role Serviceman { get; set; } = null!;
}
