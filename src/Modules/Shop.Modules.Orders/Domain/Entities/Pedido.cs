using Shop.Modules.Orders.Domain.ValueObjects;

namespace Shop.Modules.Orders.Domain.Entities;

public sealed class Pedido
{
    private Pedido()
    {
    }

    private Pedido(string tokenCarrito, string? userId, DireccionEnvio direccionEnvio, IReadOnlyCollection<LineaPedido> lineas)
    {
        Id = Guid.NewGuid();
        TokenCarrito = tokenCarrito;
        UserId = userId;
        DireccionEnvio = direccionEnvio;
        Lineas = lineas.ToList();
        Estado = EstadoPedido.PendienteDePago;
        FechaCreacionUtc = DateTime.UtcNow;
        Total = Lineas.Sum(linea => linea.Total);
    }

    public Guid Id { get; private set; }
    public long Secuencia { get; private set; }
    public string Numero => $"PED-{Secuencia:0000}";
    public string TokenCarrito { get; private set; } = string.Empty;
    public string? UserId { get; private set; }
    public EstadoPedido Estado { get; private set; }
    public DireccionEnvio DireccionEnvio { get; private set; } = null!;
    public decimal Total { get; private set; }
    public DateTime FechaCreacionUtc { get; private set; }
    public string? PaypalOrderId { get; private set; }
    public decimal? TasaHnlPorUsd { get; private set; }
    public decimal? ImportePaypalUsd { get; private set; }
    public string? ReferenciaPago { get; private set; }
    public ICollection<LineaPedido> Lineas { get; private set; } = new List<LineaPedido>();

    public static Pedido Crear(
        string tokenCarrito,
        string? userId,
        DireccionEnvio direccionEnvio,
        IEnumerable<LineaPedido> lineas)
    {
        if (string.IsNullOrWhiteSpace(tokenCarrito) || tokenCarrito.Length > 64)
        {
            throw new ArgumentException("El token del carrito es obligatorio y no debe superar 64 caracteres.", nameof(tokenCarrito));
        }

        ArgumentNullException.ThrowIfNull(direccionEnvio);
        ArgumentNullException.ThrowIfNull(lineas);

        var lineasPedido = lineas.ToList();
        if (lineasPedido.Count == 0)
        {
            throw new ArgumentException("El pedido debe contener al menos un producto.", nameof(lineas));
        }

        return new Pedido(tokenCarrito, userId, direccionEnvio, lineasPedido);
    }

    public void RegistrarOrdenPaypal(
        string paypalOrderId,
        decimal tasaHnlPorUsd,
        decimal importePaypalUsd)
    {
        ExigirEstado(EstadoPedido.PendienteDePago);
        if (string.IsNullOrWhiteSpace(paypalOrderId))
        {
            throw new ArgumentException("La orden de PayPal es obligatoria.", nameof(paypalOrderId));
        }

        if (tasaHnlPorUsd <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tasaHnlPorUsd), "La tasa debe ser mayor que cero.");
        }

        if (importePaypalUsd <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(importePaypalUsd), "El importe en USD debe ser mayor que cero.");
        }

        var importeRedondeado = decimal.Round(importePaypalUsd, 2, MidpointRounding.AwayFromZero);
        if (TasaHnlPorUsd.HasValue &&
            (TasaHnlPorUsd.Value != tasaHnlPorUsd || ImportePaypalUsd != importeRedondeado))
        {
            throw new InvalidOperationException("La tasa y el importe del pago ya están fijados para este pedido.");
        }

        TasaHnlPorUsd ??= decimal.Round(tasaHnlPorUsd, 6, MidpointRounding.AwayFromZero);
        ImportePaypalUsd ??= importeRedondeado;
        PaypalOrderId = paypalOrderId.Trim();
    }

    public void MarcarPagado(
        string paypalOrderId,
        string referenciaPago,
        decimal importeUsd,
        string moneda)
    {
        ExigirEstado(EstadoPedido.PendienteDePago);
        if (string.IsNullOrWhiteSpace(PaypalOrderId) ||
            !string.Equals(PaypalOrderId, paypalOrderId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("La orden de PayPal no corresponde a este pedido.");
        }

        if (string.IsNullOrWhiteSpace(referenciaPago))
        {
            throw new ArgumentException("La referencia de captura es obligatoria.", nameof(referenciaPago));
        }

        if (!string.Equals(moneda, "USD", StringComparison.OrdinalIgnoreCase) ||
            ImportePaypalUsd != decimal.Round(importeUsd, 2, MidpointRounding.AwayFromZero))
        {
            throw new InvalidOperationException("El importe capturado no coincide con el importe esperado en USD.");
        }

        ReferenciaPago = referenciaPago.Trim();
        Estado = EstadoPedido.Pagado;
    }

    public void MarcarEnviado()
    {
        ExigirEstado(EstadoPedido.Pagado);
        Estado = EstadoPedido.Enviado;
    }

    public void MarcarEntregado()
    {
        ExigirEstado(EstadoPedido.Enviado);
        Estado = EstadoPedido.Entregado;
    }

    public void Cancelar()
    {
        if (Estado is not (EstadoPedido.PendienteDePago or EstadoPedido.Pagado))
        {
            throw new InvalidOperationException("Solo se pueden cancelar pedidos pendientes o pagados.");
        }

        Estado = EstadoPedido.Cancelado;
    }

    private void ExigirEstado(EstadoPedido esperado)
    {
        if (Estado != esperado)
        {
            throw new InvalidOperationException(
                $"La transición no es válida desde el estado {Estado}.");
        }
    }
}
