namespace Shop.Modules.Orders.Domain.Entities;

public enum EstadoPedido
{
    PendienteDePago = 1,
    Pagado = 2,
    Enviado = 3,
    Entregado = 4,
    Cancelado = 5
}
