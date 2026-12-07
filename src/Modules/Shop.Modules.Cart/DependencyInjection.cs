using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Cart;
using Shop.Modules.Cart.Application;
using Shop.Modules.Cart.Infrastructure;

namespace Shop.Modules.Cart;

public static class DependencyInjection
{
    public static IServiceCollection AddCartModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Se usa una fábrica de contextos para evitar que componentes de Blazor
        // (incluidas las inicializaciones en paralelo) compartan un DbContext scoped.
        services.AddDbContextFactory<CartDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("ShopDatabase")));
        services.AddScoped<CartService>();
        services.AddScoped<ICartReader>(provider => provider.GetRequiredService<CartService>());
        services.AddScoped<ICartCheckoutAccess, CartCheckoutAccess>();
        return services;
    }
}
