using Identity_RitehTS.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class DepartementConfiguration : IEntityTypeConfiguration<Departement>
{
    public void Configure(EntityTypeBuilder<Departement> builder)
    {
        builder.ToTable("Departement");

        builder.HasKey(d => d.DepartementId);
        builder.Property(d => d.DepartementId).HasColumnName("Departement_ID");
        builder.Property(d => d.DepartementName).HasColumnName("DepartementName").HasMaxLength(100).IsRequired();
        builder.Property(d => d.DepartementEmail).HasColumnName("DepartementEmail").HasMaxLength(256).IsRequired();
        builder.Property(d => d.UnresolvedTicketAmount).HasColumnName("UnresolvedTicketAmount");
        builder.Property(d => d.ResolvedTicketAmount).HasColumnName("ResolvedTicketAmount");

        builder.HasIndex(d => d.DepartementName).IsUnique();
    }
}
