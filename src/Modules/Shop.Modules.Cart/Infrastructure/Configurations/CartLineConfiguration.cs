using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Modules.Cart.Domain.Entities;

namespace Shop.Modules.Cart.Infrastructure.Configurations;

internal sealed class CartLineConfiguration : IEntityTypeConfiguration<CartLine>
{
    public void Configure(EntityTypeBuilder<CartLine> builder)
    {
        builder.ToTable("CartLines", "cart");
        builder.HasKey(line => line.Id);

        builder.Property(line => line.ProductName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(line => line.UnitPrice)
            .HasPrecision(10, 2)
            .IsRequired();

        builder.Property(line => line.Quantity).IsRequired();
        builder.HasIndex(line => new { line.CartId, line.ProductId }).IsUnique();
    }
}
