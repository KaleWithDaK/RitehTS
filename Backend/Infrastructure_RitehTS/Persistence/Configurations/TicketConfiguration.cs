using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Ticket");

        builder.HasKey(t => t.TicketId);
        builder.Property(t => t.TicketId).HasColumnName("Ticket_ID");
        builder.Property(t => t.UserId).HasColumnName("User_ID");
        builder.Property(t => t.TicketName).HasColumnName("TicketName").HasMaxLength(200).IsRequired();
        builder.Property(t => t.TicketBody).HasColumnName("TicketBody").HasColumnType("text").IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnName("CreatedAt");
        builder.Property(t => t.ResolvedAt).HasColumnName("ResolvedAt");
        builder.Property(t => t.Status)
            .HasColumnName("Status")
            .HasConversion<string>()
            .HasMaxLength(32);
        builder.Property(t => t.ReportedByUserId).HasColumnName("ReportedByUser_ID");
        builder.Property(t => t.DepartementId).HasColumnName("Departement_ID");
        builder.Property(t => t.CategoryId).HasColumnName("Category_ID");
        builder.Property(t => t.LocationId).HasColumnName("Location_ID");
        builder.Property(t => t.ParentTicketId).HasColumnName("ParentTicket_ID");

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.ReportedBy)
            .WithMany()
            .HasForeignKey(t => t.ReportedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Departement)
            .WithMany()
            .HasForeignKey(t => t.DepartementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Category)
            .WithMany()
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Location)
            .WithMany()
            .HasForeignKey(t => t.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting a ticket keeps its children, only unlinked.
        builder.HasOne<Ticket>()
            .WithMany()
            .HasForeignKey(t => t.ParentTicketId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(t => t.ResolvedAt);
        builder.HasIndex(t => t.Status);
    }
}
