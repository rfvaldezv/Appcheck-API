using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CredencialController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public CredencialController(AppCheckDbContext db) => _db = db;

    [HttpGet("{empleadoId}")]
    public async Task<IActionResult> ObtenerDatosCredencial(Guid empleadoId)
    {
        var empleado = await _db.Empleados
            .Include(e => e.Cuenta)
            .Include(e => e.Sucursal)
            .Include(e => e.Area)
            .Include(e => e.Puesto)
            .FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId);

        if (empleado == null) return NotFound(new { mensaje = "Empleado no encontrado." });

        // Obtener el turno actual del empleado
        var turno = await _db.EmpleadoTurnos
            .Include(et => et.Turno)
            .Where(et => et.EmpleadoId == empleadoId && et.FechaFin == null)
            .Select(et => et.Turno != null ? et.Turno.Nombre : null)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            // Datos del Empleado
            empleado.EmpleadoId,
            empleado.NumeroEmpleado,
            empleado.NombreCompleto,
            empleado.CURP,
            empleado.Estado,
            // Datos de la Empresa
            Empresa = empleado.Cuenta.NombreComercial,
            empleado.Cuenta.LogotipoBase64,
            empleado.Cuenta.CredencialAltoCm,
            empleado.Cuenta.CredencialAnchoCm,
            empleado.Cuenta.RegistroPatronal,
            // Datos de la Sucursal
            Sucursal = empleado.Sucursal != null ? empleado.Sucursal.Nombre : "Matriz",
            // Datos del Puesto y Área
            Puesto = empleado.Puesto != null ? empleado.Puesto.Nombre : null,
            Area = empleado.Area != null ? empleado.Area.Nombre : null,
            // Turno
            Turno = turno
        });
    }
}
