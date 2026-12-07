using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Payments;
using Shop.Modules.Payments.Application;

namespace Shop.Modules.Payments;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentsModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.Configure<PayPalOptions>(
            configuration.GetSection(PayPalOptions.SectionName));
        services.AddHttpClient(nameof(PayPalService));
        services.AddScoped<IPayPalGateway, PayPalService>();
        return services;
    }
}
