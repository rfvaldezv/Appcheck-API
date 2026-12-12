using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakeSuscripcionSucursalIdRequired : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones");

            migrationBuilder.AlterColumn<Guid>(
                name: "SucursalId",
                table: "Suscripciones",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones",
                column: "SucursalId",
                principalTable: "Sucursales",
                principalColumn: "SucursalId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones");

            migrationBuilder.AlterColumn<Guid>(
                name: "SucursalId",
                table: "Suscripciones",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones",
                column: "SucursalId",
                principalTable: "Sucursales",
                principalColumn: "SucursalId");
        }
    }
}
