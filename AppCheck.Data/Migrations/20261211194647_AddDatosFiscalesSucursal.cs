using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDatosFiscalesSucursal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Direccion",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoPostalFiscal",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CorreoFacturacion",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DireccionFiscal",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RFC",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RazonSocial",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegimenFiscal",
                table: "Sucursales",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "UsaDatosFiscalesDeEmpresa",
                table: "Sucursales",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoPostalFiscal",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "CorreoFacturacion",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "DireccionFiscal",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "RFC",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "RazonSocial",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "RegimenFiscal",
                table: "Sucursales");

            migrationBuilder.DropColumn(
                name: "UsaDatosFiscalesDeEmpresa",
                table: "Sucursales");

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                table: "Sucursales",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Direccion",
                table: "Sucursales",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);
        }
    }
}
