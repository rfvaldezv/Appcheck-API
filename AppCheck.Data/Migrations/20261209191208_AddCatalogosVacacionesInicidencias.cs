using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    public partial class AddCatalogosVacacionesInicidencias : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Crear tablas nuevas
            migrationBuilder.CreateTable(
                name: "FaltasJustificadas",
                columns: table => new
                {
                    FaltaJustificadaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FaltasJustificadas", x => x.FaltaJustificadaId);
                    table.ForeignKey(
                        name: "FK_FaltasJustificadas_Cuentas_CuentaId",
                        column: x => x.CuentaId,
                        principalTable: "Cuentas",
                        principalColumn: "CuentaId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vacaciones",
                columns: table => new
                {
                    VacacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpleadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaInicio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaFin = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DiasTotales = table.Column<int>(type: "int", nullable: false),
                    Estatus = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vacaciones", x => x.VacacionId);
                    table.ForeignKey(
                        name: "FK_Vacaciones_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "EmpleadoId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Incidencias",
                columns: table => new
                {
                    IncidenciaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpleadoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FaltaJustificadaId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Comentarios = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Incidencias", x => x.IncidenciaId);
                    table.ForeignKey(
                        name: "FK_Incidencias_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalTable: "Empleados",
                        principalColumn: "EmpleadoId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Incidencias_FaltasJustificadas_FaltaJustificadaId",
                        column: x => x.FaltaJustificadaId,
                        principalTable: "FaltasJustificadas",
                        principalColumn: "FaltaJustificadaId");
                });

            // 2. Crear índices
            migrationBuilder.CreateIndex(
                name: "IX_FaltasJustificadas_CuentaId",
                table: "FaltasJustificadas",
                column: "CuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Vacaciones_EmpleadoId",
                table: "Vacaciones",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidencias_EmpleadoId",
                table: "Incidencias",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_Incidencias_FaltaJustificadaId",
                table: "Incidencias",
                column: "FaltaJustificadaId");

            // 3. Agregar columnas nuevas a Empleados
            migrationBuilder.AddColumn<Guid>(
                name: "AreaId",
                table: "Empleados",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PuestoId",
                table: "Empleados",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "SexoId",
                table: "Empleados",
                type: "uniqueidentifier",
                nullable: true);

            // 4. Crear índices para las nuevas columnas
            migrationBuilder.CreateIndex(
                name: "IX_Empleados_AreaId",
                table: "Empleados",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_PuestoId",
                table: "Empleados",
                column: "PuestoId");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_SexoId",
                table: "Empleados",
                column: "SexoId");

            // 5. Crear llaves foráneas para las nuevas columnas
            migrationBuilder.AddForeignKey(
                name: "FK_Empleados_Areas_AreaId",
                table: "Empleados",
                column: "AreaId",
                principalTable: "Areas",
                principalColumn: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Empleados_Puestos_PuestoId",
                table: "Empleados",
                column: "PuestoId",
                principalTable: "Puestos",
                principalColumn: "PuestoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Empleados_Sexos_SexoId",
                table: "Empleados",
                column: "SexoId",
                principalTable: "Sexos",
                principalColumn: "SexoId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Empleados_Areas_AreaId", table: "Empleados");
            migrationBuilder.DropForeignKey(name: "FK_Empleados_Puestos_PuestoId", table: "Empleados");
            migrationBuilder.DropForeignKey(name: "FK_Empleados_Sexos_SexoId", table: "Empleados");

            migrationBuilder.DropIndex(name: "IX_Empleados_AreaId", table: "Empleados");
            migrationBuilder.DropIndex(name: "IX_Empleados_PuestoId", table: "Empleados");
            migrationBuilder.DropIndex(name: "IX_Empleados_SexoId", table: "Empleados");

            migrationBuilder.DropColumn(name: "AreaId", table: "Empleados");
            migrationBuilder.DropColumn(name: "PuestoId", table: "Empleados");
            migrationBuilder.DropColumn(name: "SexoId", table: "Empleados");

            migrationBuilder.DropTable(name: "Incidencias");
            migrationBuilder.DropTable(name: "Vacaciones");
            migrationBuilder.DropTable(name: "FaltasJustificadas");
        }
    }
}
