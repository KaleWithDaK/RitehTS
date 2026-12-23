using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class ResolveConfiguration : IEntityTypeConfiguration<Resolve>
{
    public void Configure(EntityTypeBuilder<Resolve> builder)
    {
        builder.ToTable("Resolve");

        builder.HasKey(r => r.ResolveId);
        builder.Property(r => r.ResolveId).HasColumnName("Resolve_ID");
        builder.Property(r => r.TicketId).HasColumnName("Ticket_ID");
        builder.Property(r => r.DepartementId).HasColumnName("Departement_ID");
        builder.Property(r => r.UserId).HasColumnName("User_ID");
        builder.Property(r => r.Importance)
            .HasColumnName("Importance")
            .HasConversion<string>()
            .HasMaxLength(32);
        builder.Property(r => r.State)
            .HasColumnName("State")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(r => r.EstimatedHours).HasColumnName("EstimatedHours").HasPrecision(6, 2);
        builder.Property(r => r.HoursSpent).HasColumnName("HoursSpent").HasPrecision(6, 2);
        builder.Property(r => r.Deadline).HasColumnName("Deadline");
        builder.Property(r => r.Note).HasColumnName("Note").HasMaxLength(2000);

        builder.HasOne(r => r.Ticket)
            .WithMany(t => t.Resolves)
            .HasForeignKey(r => r.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        // (User_ID, Departement_ID) must exist in the Role table; the Serviceman-only rule is a trigger in the migration.
        builder.HasOne(r => r.Serviceman)
            .WithMany()
            .HasForeignKey(r => new { r.UserId, r.DepartementId })
            .HasPrincipalKey(role => new { role.UserId, role.DepartementId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.TicketId, r.UserId }).IsUnique();
    }
}
