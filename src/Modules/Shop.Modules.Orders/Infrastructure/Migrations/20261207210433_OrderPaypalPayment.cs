using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Modules.Orders.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OrderPaypalPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ImportePaypalUsd",
                schema: "orders",
                table: "Pedidos",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenciaPago",
                schema: "orders",
                table: "Pedidos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TasaHnlPorUsd",
                schema: "orders",
                table: "Pedidos",
                type: "decimal(12,6)",
                precision: 12,
                scale: 6,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImportePaypalUsd",
                schema: "orders",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "ReferenciaPago",
                schema: "orders",
                table: "Pedidos");

            migrationBuilder.DropColumn(
                name: "TasaHnlPorUsd",
                schema: "orders",
                table: "Pedidos");
        }
    }
}
