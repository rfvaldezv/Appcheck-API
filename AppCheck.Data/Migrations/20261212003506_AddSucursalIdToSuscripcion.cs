using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSucursalIdToSuscripcion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SucursalId",
                table: "Suscripciones",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Suscripciones_SucursalId",
                table: "Suscripciones",
                column: "SucursalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones",
                column: "SucursalId",
                principalTable: "Sucursales",
                principalColumn: "SucursalId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Suscripciones_Sucursales_SucursalId",
                table: "Suscripciones");

            migrationBuilder.DropIndex(
                name: "IX_Suscripciones_SucursalId",
                table: "Suscripciones");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "Suscripciones");
        }
    }
}
