using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaudeFacil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PedidosPorFarmacia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Pedidos",
                type: "nvarchar(30)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(20)");

            migrationBuilder.CreateTable(
                name: "PedidoFarmacia",
                columns: table => new
                {
                    PedidoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FarmaciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PedidoFarmacia", x => new { x.PedidoId, x.FarmaciaId });
                    table.ForeignKey(
                        name: "FK_PedidoFarmacia_Farmacias_FarmaciaId",
                        column: x => x.FarmaciaId,
                        principalTable: "Farmacias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PedidoFarmacia_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PedidoFarmacia_FarmaciaId",
                table: "PedidoFarmacia",
                column: "FarmaciaId");

            migrationBuilder.Sql(@"
                INSERT INTO PedidoFarmacia (PedidoId, FarmaciaId, Status)
                SELECT DISTINCT pedido.Id, remedio.FarmaciaId, pedido.Status
                FROM Pedidos AS pedido
                INNER JOIN ItemPedido AS item ON item.PedidoId = pedido.Id
                INNER JOIN Remedios AS remedio ON remedio.Id = item.RemedioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (SELECT 1 FROM Pedidos WHERE LEN(Status) > 20)
                    OR EXISTS (
                        SELECT 1 FROM PedidoFarmacia AS parte
                        INNER JOIN Pedidos AS pedido ON pedido.Id = parte.PedidoId
                        WHERE parte.Status <> pedido.Status)
                    THROW 50000, 'Existem status de pedido que nao cabem no esquema anterior.', 1;");

            migrationBuilder.DropTable(
                name: "PedidoFarmacia");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Pedidos",
                type: "varchar(20)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)");
        }
    }
}
