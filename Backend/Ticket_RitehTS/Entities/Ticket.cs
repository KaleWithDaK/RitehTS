using Identity_RitehTS.Entities;

namespace Ticket_RitehTS.Entities;

public class Ticket
{
    public Guid TicketId { get; set; }
    public Guid UserId { get; set; }
    public string TicketName { get; set; } = null!;
    public string TicketBody { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public TicketStatus Status { get; set; }

    // Set when a lead opens the ticket for someone who reported the problem by phone or in person.
    public Guid? ReportedByUserId { get; set; }

    // Null only on tickets from before tickets had a departement; the first lead to assign someone takes them over.
    public Guid? DepartementId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? LocationId { get; set; }
    public Guid? ParentTicketId { get; set; }

    public User User { get; set; } = null!;
    public User? ReportedBy { get; set; }
    public Departement? Departement { get; set; }
    public Category? Category { get; set; }
    public Location? Location { get; set; }
    public ICollection<Resolve> Resolves { get; set; } = [];

    // Derives Status and ResolvedAt from the Resolves. A ticket is Resolved exactly when all of them are Fixed.
    // Once work has started, the ticket stays InProgress until then, even if a serviceman reports NotFixed.
    public void RefreshStatus(DateTime now)
    {
        if (Resolves.Count > 0 && Resolves.All(r => r.State == ResolveState.Fixed))
        {
            Status = TicketStatus.Resolved;
            ResolvedAt ??= now;
            return;
        }

        var started = Status is TicketStatus.InProgress or TicketStatus.Resolved
                      || Resolves.Any(r => r.State != ResolveState.NotFixed);
        ResolvedAt = null;
        Status = started ? TicketStatus.InProgress
            : Resolves.Count > 0 ? TicketStatus.Received
            : TicketStatus.Open;
    }
}
