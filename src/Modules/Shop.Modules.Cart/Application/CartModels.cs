namespace Shop.Modules.Cart.Application;

public sealed record CartView(
    Guid Id,
    string Token,
    IReadOnlyList<CartLineView> Lines,
    decimal Total)
{
    public int ItemCount => Lines.Sum(line => line.Quantity);
}

public sealed record CartLineView(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal Total);
