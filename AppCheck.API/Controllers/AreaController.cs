using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AreaController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public AreaController(AppCheckDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var areas = await _db.Areas
            .Where(a => a.CuentaId == cuentaId && a.Activa)
            .OrderBy(a => a.Nombre)
            .Select(a => new { a.AreaId, a.Nombre })
            .ToListAsync();

        return Ok(areas);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearAreaRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        if (string.IsNullOrWhiteSpace(req.Nombre))
            return BadRequest(new { mensaje = "El nombre es obligatorio." });

        var existe = await _db.Areas.AnyAsync(a => a.CuentaId == cuentaId && a.Nombre == req.Nombre && a.Activa);
        if (existe) return BadRequest(new { mensaje = "Ya existe un área con ese nombre." });

        var nueva = new Area { CuentaId = cuentaId, Nombre = req.Nombre.Trim() };
        _db.Areas.Add(nueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Área creada", areaId = nueva.AreaId });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] CrearAreaRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var area = await _db.Areas.FirstOrDefaultAsync(a => a.AreaId == id && a.CuentaId == cuentaId);
        if (area == null) return NotFound(new { mensaje = "Área no encontrada." });

        area.Nombre = req.Nombre.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Área actualizada" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var area = await _db.Areas.FirstOrDefaultAsync(a => a.AreaId == id && a.CuentaId == cuentaId);
        if (area == null) return NotFound(new { mensaje = "Área no encontrada." });

        area.Activa = false;
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Área eliminada" });
    }
}

public class CrearAreaRequest
{
    public string Nombre { get; set; } = string.Empty;
}
