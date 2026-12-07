using Shop.Web.Components;
using Shop.BuildingBlocks;
using Shop.Modules.Catalog;
using Shop.Modules.Cart;
using Shop.Modules.Checkout;
using Shop.Modules.Orders;
using Shop.Modules.Payments;
using Shop.Modules.Catalog.Application;
using Shop.Modules.Catalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Web;
using Shop.Web.Infrastructure;
using Shop.Contracts.Persistence;
using Shop.Modules.Orders.Infrastructure;
using Microsoft.AspNetCore.Localization;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .RegisterPersistentService<CartTokenAccessor>(RenderMode.InteractiveServer);
builder.Services.AddScoped<CartTokenAccessor>();
builder.Services.AddScoped<CartState>();
builder.Services.AddScoped<ISharedDatabaseTransactionFactory, SqlSharedDatabaseTransactionFactory>();

builder.Services.AddBuildingBlocks();
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddCartModule(builder.Configuration);
builder.Services.AddCheckoutModule(builder.Configuration);
builder.Services.AddPaymentsModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();

    var catalogFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CatalogDbContext>>();
    await using var catalogDbContext = await catalogFactory.CreateDbContextAsync();
    await catalogDbContext.Database.MigrateAsync();
    await CatalogSeedData.SeedAsync(catalogDbContext);

    var cartFactory = scope.ServiceProvider
        .GetRequiredService<IDbContextFactory<Shop.Modules.Cart.Infrastructure.CartDbContext>>();
    await using var cartDbContext = await cartFactory.CreateDbContextAsync();
    await cartDbContext.Database.MigrateAsync();

    var ordersFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<OrdersDbContext>>();
    await using var ordersDbContext = await ordersFactory.CreateDbContextAsync();
    await ordersDbContext.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("es-HN"),
    SupportedCultures = [new CultureInfo("es-HN")],
    SupportedUICultures = [new CultureInfo("es-HN")]
});
app.UseHttpsRedirection();
app.UseMiddleware<CartTokenMiddleware>();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
