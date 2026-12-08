using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Modules.Catalog.Domain.Entities;

namespace Shop.Modules.Catalog.Infrastructure.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", "catalog");
        builder.HasKey(product => product.Id);

        builder.Property(product => product.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(product => product.Slug)
            .IsRequired()
            .HasMaxLength(220);

        builder.Property(product => product.Description)
            .IsRequired()
            .HasMaxLength(4000);

        builder.Property(product => product.Price)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(product => product.Stock)
            .IsRequired();

        builder.Property(product => product.ImageUrl)
            .HasMaxLength(1000);
        builder.Property(product => product.ImagePublicId)
            .HasMaxLength(300);

        builder.Property(product => product.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        builder.HasIndex(product => product.Slug)
            .IsUnique();

        builder.HasIndex(product => product.Name);
    }
}
