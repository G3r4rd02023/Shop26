namespace Shop.Contracts.Cart;

public interface ICartReader
{
    Task<CartSnapshot> GetAsync(string cartToken, CancellationToken cancellationToken = default);
}

public sealed record CartSnapshot(
    Guid Id,
    string Token,
    IReadOnlyList<CartLineSnapshot> Lines,
    decimal Total);

public sealed record CartLineSnapshot(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal Total);
