using Microsoft.EntityFrameworkCore;

namespace Shop.Modules.Checkout.Infrastructure;

public sealed class CheckoutDbContext(DbContextOptions<CheckoutDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("checkout");
        base.OnModelCreating(modelBuilder);
    }
}
