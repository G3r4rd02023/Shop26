using Shop.Web.Components;
using Shop.BuildingBlocks;
using Shop.Modules.Catalog;
using Shop.Modules.Cart;
using Shop.Modules.Checkout;
using Shop.Modules.Orders;
using Shop.Modules.Payments;
using Shop.Modules.Notifications;
using Shop.Modules.Catalog.Application;
using Shop.Modules.Catalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Components.Web;
using Shop.Web.Infrastructure;
using Shop.Contracts.Persistence;
using Shop.Modules.Orders.Infrastructure;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Shop.Web.Infrastructure.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .RegisterPersistentService<CartTokenAccessor>(RenderMode.InteractiveServer);
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.AddDbContextFactory<ApplicationIdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ShopDatabase")));
builder.Services.AddIdentityCore<IdentityUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationIdentityDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/admin/login";
    options.AccessDeniedPath = "/admin/acceso-denegado";
    options.Cookie.Name = "shop_admin";
    options.Events.OnRedirectToLogin = context =>
    {
        var loginPath = context.Request.Path.StartsWithSegments("/cuenta")
            ? "/cuenta/login"
            : "/admin/login";
        var returnUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        context.Response.Redirect($"{loginPath}?ReturnUrl={Uri.EscapeDataString(returnUrl)}");
        return Task.CompletedTask;
    };
});
builder.Services.AddScoped<CartTokenAccessor>();
builder.Services.AddScoped<CartState>();
builder.Services.AddScoped<ISharedDatabaseTransactionFactory, SqlSharedDatabaseTransactionFactory>();

builder.Services.AddControllers();
builder.Services.AddBuildingBlocks();
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddCartModule(builder.Configuration);
builder.Services.AddCheckoutModule(builder.Configuration);
builder.Services.AddPaymentsModule(builder.Configuration);
builder.Services.AddOrdersModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);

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

    var identityFactory = scope.ServiceProvider
        .GetRequiredService<IDbContextFactory<ApplicationIdentityDbContext>>();
    await using var identityDbContext = await identityFactory.CreateDbContextAsync();
    await identityDbContext.Database.MigrateAsync();
    await IdentitySeed.SeedAdministratorAsync(scope.ServiceProvider);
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

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/admin/auth/login", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<IdentityUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    var form = await context.Request.ReadFormAsync();
    var email = form["email"].ToString();
    var password = form["password"].ToString();
    var remember = form["remember"].Count > 0;
    var result = await signInManager.PasswordSignInAsync(
        email,
        password,
        remember,
        lockoutOnFailure: false);
    return result.Succeeded
        ? Results.Redirect("/admin")
        : Results.Redirect("/admin/login?error=1");
});

app.MapPost("/admin/auth/logout", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<IdentityUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    await signInManager.SignOutAsync();
    return Results.Redirect("/tienda");
});

app.MapPost("/cuenta/auth/login", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<IdentityUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    var form = await context.Request.ReadFormAsync();
    var result = await signInManager.PasswordSignInAsync(
        form["email"].ToString(),
        form["password"].ToString(),
        form["remember"].Count > 0,
        lockoutOnFailure: false);
    return result.Succeeded
        ? Results.Redirect("/cuenta")
        : Results.Redirect("/cuenta/login?error=1");
});

app.MapPost("/cuenta/auth/register", async (
    HttpContext context,
    IAntiforgery antiforgery,
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    var form = await context.Request.ReadFormAsync();
    var email = form["email"].ToString().Trim();
    var user = new IdentityUser { UserName = email, Email = email };
    var result = await userManager.CreateAsync(user, form["password"].ToString());
    if (!result.Succeeded)
    {
        return Results.Redirect("/cuenta/registro?error=1");
    }

    await signInManager.SignInAsync(user, isPersistent: false);
    return Results.Redirect("/cuenta");
});

app.MapPost("/cuenta/auth/logout", async (
    HttpContext context,
    IAntiforgery antiforgery,
    SignInManager<IdentityUser> signInManager) =>
{
    await antiforgery.ValidateRequestAsync(context);
    await signInManager.SignOutAsync();
    return Results.Redirect("/tienda");
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

if (app.Environment.IsDevelopment())
{
    app.MapControllers();
}

app.Run();
