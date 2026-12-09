using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PuestoController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public PuestoController(AppCheckDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var puestos = await _db.Puestos
            .Where(p => p.CuentaId == cuentaId && p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new { p.PuestoId, p.Nombre })
            .ToListAsync();

        return Ok(puestos);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearPuestoRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        if (string.IsNullOrWhiteSpace(req.Nombre))
            return BadRequest(new { mensaje = "El nombre es obligatorio." });

        var existe = await _db.Puestos.AnyAsync(p => p.CuentaId == cuentaId && p.Nombre == req.Nombre && p.Activo);
        if (existe) return BadRequest(new { mensaje = "Ya existe un puesto con ese nombre." });

        var nuevo = new Puesto { CuentaId = cuentaId, Nombre = req.Nombre.Trim() };
        _db.Puestos.Add(nuevo);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Puesto creado", puestoId = nuevo.PuestoId });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] CrearPuestoRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var puesto = await _db.Puestos.FirstOrDefaultAsync(p => p.PuestoId == id && p.CuentaId == cuentaId);
        if (puesto == null) return NotFound(new { mensaje = "Puesto no encontrado." });

        puesto.Nombre = req.Nombre.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Puesto actualizado" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var puesto = await _db.Puestos.FirstOrDefaultAsync(p => p.PuestoId == id && p.CuentaId == cuentaId);
        if (puesto == null) return NotFound(new { mensaje = "Puesto no encontrado." });

        puesto.Activo = false;
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Puesto eliminado" });
    }
}

public class CrearPuestoRequest
{
    public string Nombre { get; set; } = string.Empty;
}
