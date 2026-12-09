using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FaltaJustificadaController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public FaltaJustificadaController(AppCheckDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var faltas = await _db.FaltasJustificadas
            .Where(f => f.CuentaId == cuentaId && f.Activa)
            .OrderBy(f => f.Nombre)
            .Select(f => new { f.FaltaJustificadaId, f.Nombre })
            .ToListAsync();

        return Ok(faltas);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearFaltaJustificadaRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        if (string.IsNullOrWhiteSpace(req.Nombre))
            return BadRequest(new { mensaje = "El nombre es obligatorio." });

        var nueva = new FaltaJustificada { CuentaId = cuentaId, Nombre = req.Nombre.Trim() };
        _db.FaltasJustificadas.Add(nueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Falta justificada creada", faltaJustificadaId = nueva.FaltaJustificadaId });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] CrearFaltaJustificadaRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var falta = await _db.FaltasJustificadas.FirstOrDefaultAsync(f => f.FaltaJustificadaId == id && f.CuentaId == cuentaId);
        if (falta == null) return NotFound(new { mensaje = "Falta no encontrada." });

        falta.Nombre = req.Nombre.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Falta actualizada" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var falta = await _db.FaltasJustificadas.FirstOrDefaultAsync(f => f.FaltaJustificadaId == id && f.CuentaId == cuentaId);
        if (falta == null) return NotFound(new { mensaje = "Falta no encontrada." });

        falta.Activa = false;
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Falta eliminada" });
    }
}

public class CrearFaltaJustificadaRequest
{
    public string Nombre { get; set; } = string.Empty;
}
