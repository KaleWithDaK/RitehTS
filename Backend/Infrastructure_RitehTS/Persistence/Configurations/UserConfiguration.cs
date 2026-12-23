using Identity_RitehTS.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("User");

        builder.HasKey(u => u.UserId);
        builder.Property(u => u.UserId).HasColumnName("User_ID");
        builder.Property(u => u.Email).HasColumnName("Email").HasMaxLength(256).IsRequired();
        builder.Property(u => u.PasswordHash).HasColumnName("Password").IsRequired();
        builder.Property(u => u.Username).HasColumnName("Username").HasMaxLength(50).IsRequired();
        builder.Property(u => u.CreatedAt).HasColumnName("CreatedAt");
        builder.Property(u => u.DeletedAt).HasColumnName("DeletedAt");
        builder.Property(u => u.SystemRole)
            .HasColumnName("SystemRole")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Username).IsUnique();
    }
}
