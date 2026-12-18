using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppCheck.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCurpToEmpleado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CURP",
                table: "Empleados",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CURP",
                table: "Empleados");
        }
    }
}
