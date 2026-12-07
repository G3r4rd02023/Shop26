using System.Security.Cryptography;

namespace Shop.Web.Infrastructure;

/// <summary>
/// Garantiza que toda petición tenga un token de carrito en la cookie
/// <c>shop_cart</c> y lo expone al render estático del servidor.
/// </summary>
public sealed class CartTokenMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, CartTokenAccessor cartTokenAccessor)
    {
        var token = context.Request.Cookies[CartTokenAccessor.CookieName];
        if (string.IsNullOrWhiteSpace(token) || token.Length > 64)
        {
            token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            context.Response.Cookies.Append(
                CartTokenAccessor.CookieName,
                token,
                new CookieOptions
                {
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = context.Request.IsHttps,
                    MaxAge = TimeSpan.FromDays(30),
                    IsEssential = true
                });
        }

        cartTokenAccessor.Token = token;
        await next(context);
    }
}
