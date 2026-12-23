using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Location");

        builder.HasKey(l => l.LocationId);
        builder.Property(l => l.LocationId).HasColumnName("Location_ID");
        builder.Property(l => l.LocationName).HasColumnName("LocationName").HasMaxLength(100).IsRequired();

        builder.HasIndex(l => l.LocationName).IsUnique();
    }
}
