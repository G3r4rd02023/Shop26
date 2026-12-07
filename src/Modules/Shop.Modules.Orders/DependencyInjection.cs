using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Orders;
using Shop.Modules.Orders.Application;
using Shop.Modules.Orders.Infrastructure;

namespace Shop.Modules.Orders;

public static class DependencyInjection
{
    public static IServiceCollection AddOrdersModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContextFactory<OrdersDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("ShopDatabase")));
        services.AddScoped<OrderStore>();
        services.AddScoped<IOrderWriter>(provider => provider.GetRequiredService<OrderStore>());
        services.AddScoped<IOrderReader>(provider => provider.GetRequiredService<OrderStore>());
        services.AddScoped<IOrderHistoryReader>(provider => provider.GetRequiredService<OrderStore>());
        services.AddScoped<IOrderPaymentStore>(provider => provider.GetRequiredService<OrderStore>());
        services.AddScoped<IUserOrderPaymentStore>(provider => provider.GetRequiredService<OrderStore>());
        return services;
    }
}
