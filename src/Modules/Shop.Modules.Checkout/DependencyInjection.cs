using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Modules.Checkout.Application;

namespace Shop.Modules.Checkout;

public static class DependencyInjection
{
    public static IServiceCollection AddCheckoutModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ExchangeRateOptions>(
            configuration.GetSection(ExchangeRateOptions.SectionName));
        services.AddScoped<CheckoutService>();
        return services;
    }
}
