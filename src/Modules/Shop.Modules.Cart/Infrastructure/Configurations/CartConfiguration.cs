using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Modules.Cart.Domain.Entities;
using CartEntity = Shop.Modules.Cart.Domain.Entities.Cart;

namespace Shop.Modules.Cart.Infrastructure.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<CartEntity>
{
    public void Configure(EntityTypeBuilder<CartEntity> builder)
    {
        builder.ToTable("Carts", "cart");
        builder.HasKey(cart => cart.Id);

        builder.Property(cart => cart.CartToken)
            .IsRequired()
            .HasMaxLength(64);

        builder.HasIndex(cart => cart.CartToken)
            .IsUnique();

        builder.Property(cart => cart.LastUpdatedAt).IsRequired();
        builder.Property(cart => cart.ExpiresAt).IsRequired();

        builder.HasMany(cart => cart.Lines)
            .WithOne(line => line.Cart)
            .HasForeignKey(line => line.CartId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
