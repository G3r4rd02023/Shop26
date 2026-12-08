using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Catalog;
using Shop.Modules.Catalog.Application;
using Shop.Modules.Catalog.Infrastructure;
using Shop.Modules.Catalog.Infrastructure.Storage;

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
        services.Configure<CloudinaryOptions>(options =>
        {
            var section = configuration.GetSection(CloudinaryOptions.SectionName);
            options.CloudName = section["CloudName"] ?? string.Empty;
            options.ApiKey = section["ApiKey"] ?? string.Empty;
            options.ApiSecret = section["ApiSecret"] ?? string.Empty;
            options.Folder = section["Folder"] ?? options.Folder;
            if (long.TryParse(section["MaxFileSizeBytes"], out var maxFileSize))
            {
                options.MaxFileSizeBytes = maxFileSize;
            }
        });
        services.AddSingleton<IImageStorage, CloudinaryImageStorage>();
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
