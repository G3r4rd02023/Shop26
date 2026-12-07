namespace Shop.Modules.Orders.Domain.Entities;

public sealed class LineaPedido
{
    private LineaPedido()
    {
    }

    private LineaPedido(Guid productoId, string nombreProducto, decimal precioUnitario, int cantidad)
    {
        Id = Guid.NewGuid();
        ProductoId = productoId;
        NombreProducto = nombreProducto;
        PrecioUnitario = precioUnitario;
        Cantidad = cantidad;
    }

    public Guid Id { get; private set; }
    public Guid PedidoId { get; private set; }
    public Guid ProductoId { get; private set; }
    public string NombreProducto { get; private set; } = string.Empty;
    public decimal PrecioUnitario { get; private set; }
    public int Cantidad { get; private set; }
    public decimal Total => PrecioUnitario * Cantidad;

    public static LineaPedido Crear(Guid productoId, string nombreProducto, decimal precio, int cantidad)
    {
        if (productoId == Guid.Empty)
        {
            throw new ArgumentException("El producto es obligatorio.", nameof(productoId));
        }

        if (string.IsNullOrWhiteSpace(nombreProducto))
        {
            throw new ArgumentException("El nombre del producto es obligatorio.", nameof(nombreProducto));
        }

        if (precio <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(precio), "El precio debe ser mayor que cero.");
        }

        if (cantidad is < 1 or > 99)
        {
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe estar entre 1 y 99.");
        }

        return new LineaPedido(productoId, nombreProducto.Trim(), decimal.Round(precio, 2), cantidad);
    }
}
