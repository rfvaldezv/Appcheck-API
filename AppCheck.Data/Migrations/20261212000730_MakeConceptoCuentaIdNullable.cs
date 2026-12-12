using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakeConceptoCuentaIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Conceptos_Cuentas_CuentaId",
                table: "Conceptos");

            migrationBuilder.AlterColumn<Guid>(
                name: "CuentaId",
                table: "Conceptos",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Conceptos_Cuentas_CuentaId",
                table: "Conceptos",
                column: "CuentaId",
                principalTable: "Cuentas",
                principalColumn: "CuentaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Conceptos_Cuentas_CuentaId",
                table: "Conceptos");

            migrationBuilder.AlterColumn<Guid>(
                name: "CuentaId",
                table: "Conceptos",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Conceptos_Cuentas_CuentaId",
                table: "Conceptos",
                column: "CuentaId",
                principalTable: "Cuentas",
                principalColumn: "CuentaId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
