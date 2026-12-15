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
        builder.Property(t => t.Importance)
            .HasColumnName("Importance")
            .HasConversion<string>()
            .HasMaxLength(32);
        builder.Property(t => t.CreatedAt).HasColumnName("CreatedAt");
        builder.Property(t => t.ResolvedAt).HasColumnName("ResolvedAt");

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(t => t.ResolvedAt);
    }
}
