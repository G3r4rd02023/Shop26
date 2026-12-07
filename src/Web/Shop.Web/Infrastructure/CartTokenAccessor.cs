using Microsoft.AspNetCore.Components;

namespace Shop.Web.Infrastructure;

/// <summary>
/// Token del carrito (cookie <c>shop_cart</c>). En el render estático lo
/// rellena <see cref="CartTokenMiddleware"/>; en el circuito interactivo el
/// framework restaura el valor persistido durante el prerender.
/// </summary>
public sealed class CartTokenAccessor
{
    public const string CookieName = "shop_cart";

    [PersistentState]
    public string? Token { get; set; }
}
