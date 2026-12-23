using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Ticket_RitehTS.Entities;

namespace Infrastructure_RitehTS.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Category");

        builder.HasKey(c => c.CategoryId);
        builder.Property(c => c.CategoryId).HasColumnName("Category_ID");
        builder.Property(c => c.CategoryName).HasColumnName("CategoryName").HasMaxLength(100).IsRequired();
        builder.Property(c => c.ParentCategoryId).HasColumnName("ParentCategory_ID");
        builder.Property(c => c.DepartementId).HasColumnName("Departement_ID");

        builder.HasOne(c => c.ParentCategory)
            .WithMany()
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Departement)
            .WithMany()
            .HasForeignKey(c => c.DepartementId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.ParentCategoryId, c.CategoryName }).IsUnique();
    }
}
