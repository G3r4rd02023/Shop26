namespace Shop.Web.Infrastructure;

/// <summary>
/// Estado compartido del carrito dentro del circuito de Blazor.
/// Permite que el menú de navegación refresque el contador cuando
/// cualquier página modifica el carrito.
/// </summary>
public sealed class CartState
{
    public event Func<Task>? Changed;

    public async Task NotifyChangedAsync()
    {
        if (Changed is null)
        {
            return;
        }

        foreach (var handler in Changed.GetInvocationList().Cast<Func<Task>>())
        {
            await handler();
        }
    }
}
