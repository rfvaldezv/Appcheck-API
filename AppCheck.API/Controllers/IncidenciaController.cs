using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class IncidenciaController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public IncidenciaController(AppCheckDbContext db) => _db = db;

    [HttpGet("empleado/{empleadoId}")]
    public async Task<IActionResult> ListarPorEmpleado(Guid empleadoId)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var empleadoExiste = await _db.Empleados.AnyAsync(e => e.EmpleadoId == empleadoId && e.CuentaId == cuentaId);
        if (!empleadoExiste) return NotFound(new { mensaje = "Empleado no encontrado." });

        var incidencias = await _db.Incidencias
            .Where(i => i.EmpleadoId == empleadoId)
            .OrderByDescending(i => i.Fecha)
            .Select(i => new
            {
                i.IncidenciaId,
                i.Fecha,
                i.Comentarios,
                i.FaltaJustificadaId,
                FaltaJustificada = i.FaltaJustificada != null ? i.FaltaJustificada.Nombre : null
            })
            .ToListAsync();

        return Ok(incidencias);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearIncidenciaRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var empleadoExiste = await _db.Empleados.AnyAsync(e => e.EmpleadoId == req.EmpleadoId && e.CuentaId == cuentaId);
        if (!empleadoExiste) return NotFound(new { mensaje = "Empleado no encontrado." });

        if (req.FaltaJustificadaId.HasValue)
        {
            var faltaExiste = await _db.FaltasJustificadas.AnyAsync(f => f.FaltaJustificadaId == req.FaltaJustificadaId.Value && f.CuentaId == cuentaId);
            if (!faltaExiste) return BadRequest(new { mensaje = "La falta justificada no existe." });
        }

        var nueva = new Incidencia
        {
            EmpleadoId = req.EmpleadoId,
            Fecha = req.Fecha,
            FaltaJustificadaId = req.FaltaJustificadaId,
            Comentarios = req.Comentarios
        };

        _db.Incidencias.Add(nueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Incidencia registrada", incidenciaId = nueva.IncidenciaId });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var incidencia = await _db.Incidencias
            .Include(i => i.Empleado)
            .FirstOrDefaultAsync(i => i.IncidenciaId == id && i.Empleado.CuentaId == cuentaId);

        if (incidencia == null) return NotFound(new { mensaje = "Incidencia no encontrada." });

        _db.Incidencias.Remove(incidencia);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Incidencia eliminada" });
    }
}

public class CrearIncidenciaRequest
{
    public Guid EmpleadoId { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public Guid? FaltaJustificadaId { get; set; }
    public string? Comentarios { get; set; }
}
