using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmpresaDatosCredencial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CredencialAltoCm",
                table: "Cuentas",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CredencialAnchoCm",
                table: "Cuentas",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogotipoBase64",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegistroPatronal",
                table: "Cuentas",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CredencialAltoCm",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "CredencialAnchoCm",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "LogotipoBase64",
                table: "Cuentas");

            migrationBuilder.DropColumn(
                name: "RegistroPatronal",
                table: "Cuentas");
        }
    }
}
