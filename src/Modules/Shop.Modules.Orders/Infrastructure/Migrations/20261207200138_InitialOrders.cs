using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Modules.Orders.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "orders");

            migrationBuilder.CreateSequence(
                name: "OrderNumberSequence",
                schema: "orders");

            migrationBuilder.CreateTable(
                name: "Pedidos",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Secuencia = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "NEXT VALUE FOR orders.OrderNumberSequence"),
                    Estado = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EnvioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EnvioLinea1 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    EnvioLinea2 = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EnvioCiudad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    EnvioCodigoPostal = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EnvioPais = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EnvioTelefono = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    FechaCreacionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaypalOrderId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pedidos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LineasPedido",
                schema: "orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NombreProducto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LineasPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LineasPedido_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalSchema: "orders",
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LineasPedido_PedidoId",
                schema: "orders",
                table: "LineasPedido",
                column: "PedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_Pedidos_Secuencia",
                schema: "orders",
                table: "Pedidos",
                column: "Secuencia",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LineasPedido",
                schema: "orders");

            migrationBuilder.DropTable(
                name: "Pedidos",
                schema: "orders");

            migrationBuilder.DropSequence(
                name: "OrderNumberSequence",
                schema: "orders");
        }
    }
}
