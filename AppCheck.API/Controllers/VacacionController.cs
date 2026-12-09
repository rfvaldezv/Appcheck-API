using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VacacionController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public VacacionController(AppCheckDbContext db) => _db = db;

    [HttpGet("empleado/{empleadoId}")]
    public async Task<IActionResult> ListarPorEmpleado(Guid empleadoId)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var empleadoExiste = await _db.Empleados.AnyAsync(e => e.EmpleadoId == empleadoId && e.CuentaId == cuentaId);
        if (!empleadoExiste) return NotFound(new { mensaje = "Empleado no encontrado." });

        var vacaciones = await _db.Vacaciones
            .Where(v => v.EmpleadoId == empleadoId)
            .OrderByDescending(v => v.FechaInicio)
            .Select(v => new { v.VacacionId, v.FechaInicio, v.FechaFin, v.DiasTotales, v.Estatus })
            .ToListAsync();

        return Ok(vacaciones);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearVacacionRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var empleadoExiste = await _db.Empleados.AnyAsync(e => e.EmpleadoId == req.EmpleadoId && e.CuentaId == cuentaId);
        if (!empleadoExiste) return NotFound(new { mensaje = "Empleado no encontrado." });

        if (req.FechaFin < req.FechaInicio)
            return BadRequest(new { mensaje = "La fecha fin no puede ser menor a la fecha inicio." });

        var dias = (req.FechaFin.Date - req.FechaInicio.Date).Days + 1;

        var nueva = new Vacacion
        {
            EmpleadoId = req.EmpleadoId,
            FechaInicio = req.FechaInicio,
            FechaFin = req.FechaFin,
            DiasTotales = dias,
            Estatus = req.Estatus ?? "Aprobado"
        };

        _db.Vacaciones.Add(nueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Vacación registrada", vacacionId = nueva.VacacionId, diasTotales = dias });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var vacacion = await _db.Vacaciones
            .Include(v => v.Empleado)
            .FirstOrDefaultAsync(v => v.VacacionId == id && v.Empleado.CuentaId == cuentaId);

        if (vacacion == null) return NotFound(new { mensaje = "Vacación no encontrada." });

        _db.Vacaciones.Remove(vacacion);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Vacación eliminada" });
    }
}

public class CrearVacacionRequest
{
    public Guid EmpleadoId { get; set; }
    public DateTimeOffset FechaInicio { get; set; }
    public DateTimeOffset FechaFin { get; set; }
    public string? Estatus { get; set; }
}
