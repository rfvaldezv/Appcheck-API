using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSucursalIdToPago : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SucursalId",
                table: "Pagos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pagos_SucursalId",
                table: "Pagos",
                column: "SucursalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagos_Sucursales_SucursalId",
                table: "Pagos",
                column: "SucursalId",
                principalTable: "Sucursales",
                principalColumn: "SucursalId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagos_Sucursales_SucursalId",
                table: "Pagos");

            migrationBuilder.DropIndex(
                name: "IX_Pagos_SucursalId",
                table: "Pagos");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Pagos");
        }
    }
}
