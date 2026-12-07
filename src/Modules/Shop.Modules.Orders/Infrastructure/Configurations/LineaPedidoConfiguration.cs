using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Modules.Orders.Domain.Entities;

namespace Shop.Modules.Orders.Infrastructure.Configurations;

internal sealed class LineaPedidoConfiguration : IEntityTypeConfiguration<LineaPedido>
{
    public void Configure(EntityTypeBuilder<LineaPedido> builder)
    {
        builder.ToTable("LineasPedido", "orders");
        builder.HasKey(linea => linea.Id);
        builder.Property(linea => linea.NombreProducto).HasMaxLength(200).IsRequired();
        builder.Property(linea => linea.PrecioUnitario).HasPrecision(10, 2).IsRequired();
        builder.Property(linea => linea.Cantidad).IsRequired();
        builder.Ignore(linea => linea.Total);
    }
}
