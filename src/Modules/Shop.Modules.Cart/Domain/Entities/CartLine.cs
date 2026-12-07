namespace Shop.Modules.Cart.Domain.Entities;

public sealed class CartLine
{
    private CartLine()
    {
    }

    private CartLine(
        Guid id,
        Guid cartId,
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity)
    {
        Id = id;
        CartId = cartId;
        ProductId = productId;
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid Id { get; private set; }
    public Guid CartId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    public Cart Cart { get; private set; } = null!;

    public decimal Total => UnitPrice * Quantity;

    public static CartLine Create(
        Guid cartId,
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity,
        Guid? id = null)
    {
        ValidateQuantity(quantity);
        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new ArgumentException("El nombre del producto es obligatorio.", nameof(productName));
        }

        if (unitPrice <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "El precio debe ser mayor que cero.");
        }

        return new CartLine(
            id ?? Guid.NewGuid(),
            cartId,
            productId,
            productName.Trim(),
            decimal.Round(unitPrice, 2),
            quantity);
    }

    public void ChangeQuantity(int quantity)
    {
        ValidateQuantity(quantity);
        Quantity = quantity;
    }

    public void Increase(int quantity)
    {
        var newQuantity = Quantity + quantity;
        ValidateQuantity(newQuantity);
        Quantity = newQuantity;
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity is < 1 or > 99)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "La cantidad debe estar entre 1 y 99.");
        }
    }
}
