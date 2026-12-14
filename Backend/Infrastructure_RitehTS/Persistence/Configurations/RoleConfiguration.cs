using Identity_RitehTS.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Role");

        builder.HasKey(r => r.RoleId);
        builder.Property(r => r.RoleId).HasColumnName("Role_ID");
        builder.Property(r => r.UserId).HasColumnName("User_ID");
        builder.Property(r => r.DepartementId).HasColumnName("Departement_ID");
        builder.Property(r => r.RoleType)
            .HasColumnName("Role")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.HasOne(r => r.User)
            .WithMany(u => u.Roles)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Departement)
            .WithMany(d => d.Roles)
            .HasForeignKey(r => r.DepartementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.UserId, r.DepartementId }).IsUnique();
    }
}
