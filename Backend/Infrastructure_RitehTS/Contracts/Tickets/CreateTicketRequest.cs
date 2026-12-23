using System.ComponentModel.DataAnnotations;

namespace Infrastructure_RitehTS.Contracts.Tickets;

public sealed record CreateTicketRequest : IValidatableObject
{
    [Required, MaxLength(200)]
    public string TicketName { get; init; } = null!;

    [Required, MaxLength(10000)]
    public string TicketBody { get; init; } = null!;

    // Decides which departement gets the ticket.
    public Guid? CategoryId { get; init; }

    // Instead of CategoryId, for departements that do not use categories.
    public Guid? DepartementId { get; init; }

    public Guid? LocationId { get; init; }

    public Guid? ParentTicketId { get; init; }

    // Leads only: the user who reported the problem by phone or in person.
    public Guid? ReportedByUserId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CategoryId is null == DepartementId is null)
            yield return new ValidationResult(
                "Give either a categoryId or a departementId.", [nameof(CategoryId), nameof(DepartementId)]);
    }
}
