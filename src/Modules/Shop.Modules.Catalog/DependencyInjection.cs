using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Catalog;
using Shop.Modules.Catalog.Application;
using Shop.Modules.Catalog.Infrastructure;

namespace Shop.Modules.Catalog;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Fábrica de contextos: cada operación usa su propio DbContext. Evita
        // concurrencia entre componentes de Blazor que se inicializan a la vez.
        services.AddDbContextFactory<CatalogDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("ShopDatabase")));
        services.AddMemoryCache();
        services.AddScoped<CatalogoService>();
        services.AddScoped<AdminCatalogService>();
        services.AddSingleton<CategoryCache>();
        services.AddScoped<IProductReader, ProductReader>();
        services.AddScoped<IProductWriter, ProductWriter>();
        services.AddScoped<IAdminCatalogService>(provider =>
            provider.GetRequiredService<AdminCatalogService>());
        return services;
    }
}
