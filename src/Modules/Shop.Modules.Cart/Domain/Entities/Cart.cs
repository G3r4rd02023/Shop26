namespace Shop.Modules.Cart.Domain.Entities;

public sealed class Cart
{
    private Cart()
    {
    }

    private Cart(Guid id, string token)
    {
        Id = id;
        CartToken = token;
        LastUpdatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddDays(30);
    }

    public Guid Id { get; private set; }
    public string CartToken { get; private set; } = string.Empty;
    public DateTime LastUpdatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    public ICollection<CartLine> Lines { get; private set; } = new List<CartLine>();

    public static Cart Create(string token, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("El token del carrito es obligatorio.", nameof(token));
        }

        return new Cart(id ?? Guid.NewGuid(), token);
    }

    public CartLine? FindLine(Guid productId) =>
        Lines.SingleOrDefault(line => line.ProductId == productId);

    public void Touch()
    {
        LastUpdatedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.AddDays(30);
    }

    public void Clear()
    {
        Lines.Clear();
        Touch();
    }
}
