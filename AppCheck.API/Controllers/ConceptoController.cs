using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConceptoController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public ConceptoController(AppCheckDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        IQueryable<Concepto> query = _db.Conceptos.Where(c => c.Activo);
	if (rol != "SuperAdmin") query = query.Where(c => c.CuentaId == cuentaId);

        var conceptos = await query.Select(c => new { c.ConceptoId, c.Nombre, c.Descripcion, c.PrecioUnitario, c.EsRecurrente }).ToListAsync();
        return Ok(conceptos);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearConceptoRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        var nuevo = new Concepto
        {
            CuentaId = rol == "SuperAdmin" ? (req.CuentaId ?? Guid.Empty) : cuentaId,
            Nombre = req.Nombre,
            Descripcion = req.Descripcion,
            PrecioUnitario = req.PrecioUnitario,
            EsRecurrente = req.EsRecurrente
        };

        _db.Conceptos.Add(nuevo);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Concepto creado", conceptoId = nuevo.ConceptoId });
    }
}

public class CrearConceptoRequest
{
    public Guid? CuentaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PrecioUnitario { get; set; }
    public bool EsRecurrente { get; set; } = true;
}
