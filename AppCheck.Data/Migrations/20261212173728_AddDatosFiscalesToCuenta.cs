using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatosFiscalesToCuenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoPostalFiscal",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CorreoFacturacion",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DireccionFiscal",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "FacturacionPorSucursal",
                table: "Cuentas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "RazonSocial",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegimenFiscal",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoPostalFiscal",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "CorreoFacturacion",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "DireccionFiscal",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "FacturacionPorSucursal",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "RazonSocial",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "RegimenFiscal",
                table: "Cuentas");
        }
    }
}
