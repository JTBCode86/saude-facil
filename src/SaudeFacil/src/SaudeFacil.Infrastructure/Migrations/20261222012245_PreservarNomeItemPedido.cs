using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SaudeFacil.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreservarNomeItemPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NomeProduto",
                table: "ItemPedido",
                type: "varchar(100)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql(@"
                UPDATE item
                SET NomeProduto = remedio.Nome
                FROM ItemPedido AS item
                INNER JOIN Remedios AS remedio ON remedio.Id = item.RemedioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NomeProduto",
                table: "ItemPedido");
        }
    }
}
