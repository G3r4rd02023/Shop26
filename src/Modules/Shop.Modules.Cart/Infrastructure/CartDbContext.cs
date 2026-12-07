using Microsoft.EntityFrameworkCore;
using Shop.Modules.Cart.Domain.Entities;
using CartEntity = Shop.Modules.Cart.Domain.Entities.Cart;

namespace Shop.Modules.Cart.Infrastructure;

public sealed class CartDbContext(DbContextOptions<CartDbContext> options) : DbContext(options)
{
    public DbSet<CartEntity> Carts => Set<CartEntity>();
    public DbSet<CartLine> CartLines => Set<CartLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CartDbContext).Assembly);
    }
}
