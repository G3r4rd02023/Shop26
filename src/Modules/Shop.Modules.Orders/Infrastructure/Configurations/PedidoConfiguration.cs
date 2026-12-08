using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Modules.Orders.Domain.Entities;

namespace Shop.Modules.Orders.Infrastructure.Configurations;

internal sealed class PedidoConfiguration : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> builder)
    {
        builder.ToTable("Pedidos", "orders");
        builder.HasKey(pedido => pedido.Id);
        builder.Ignore(pedido => pedido.Numero);

        builder.Property(pedido => pedido.Secuencia)
            .HasDefaultValueSql("NEXT VALUE FOR orders.OrderNumberSequence")
            .ValueGeneratedOnAdd();

        builder.HasIndex(pedido => pedido.Secuencia).IsUnique();
        builder.Property(pedido => pedido.TokenCarrito).HasMaxLength(64).IsRequired();
        builder.Property(pedido => pedido.UserId).HasMaxLength(450);
        builder.HasIndex(pedido => pedido.UserId);
        builder.Property(pedido => pedido.Estado)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(pedido => pedido.Total).HasPrecision(12, 2).IsRequired();
        builder.Property(pedido => pedido.FechaCreacionUtc).IsRequired();
        builder.Property(pedido => pedido.PaypalOrderId).HasMaxLength(100);
        builder.Property(pedido => pedido.TasaHnlPorUsd).HasPrecision(12, 6);
        builder.Property(pedido => pedido.ImportePaypalUsd).HasPrecision(12, 2);
        builder.Property(pedido => pedido.ReferenciaPago).HasMaxLength(100);

        builder.OwnsOne(pedido => pedido.DireccionEnvio, direccion =>
        {
            direccion.Property(item => item.Nombre).HasColumnName("EnvioNombre").HasMaxLength(200).IsRequired();
            direccion.Property(item => item.Linea1).HasColumnName("EnvioLinea1").HasMaxLength(300).IsRequired();
            direccion.Property(item => item.Linea2).HasColumnName("EnvioLinea2").HasMaxLength(300);
            direccion.Property(item => item.Ciudad).HasColumnName("EnvioCiudad").HasMaxLength(120).IsRequired();
            direccion.Property(item => item.CodigoPostal).HasColumnName("EnvioCodigoPostal").HasMaxLength(30).IsRequired();
            direccion.Property(item => item.Pais).HasColumnName("EnvioPais").HasMaxLength(100).IsRequired();
            direccion.Property(item => item.Telefono).HasColumnName("EnvioTelefono").HasMaxLength(40).IsRequired();
            direccion.Property(item => item.Correo).HasColumnName("EnvioCorreo").HasMaxLength(256);
        });

        builder.HasMany(pedido => pedido.Lineas)
            .WithOne()
            .HasForeignKey(linea => linea.PedidoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
