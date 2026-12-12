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

        // SuperAdmin ve todos los conceptos (globales y de todas las empresas)
        if (rol == "SuperAdmin") 
        {
            // No filtramos por CuentaId, ve todo
        }
        else 
        {
            // Las empresas solo ven sus propios conceptos + los globales (CuentaId == null)
            query = query.Where(c => c.CuentaId == cuentaId || c.CuentaId == null);
        }

        var conceptos = await query.Select(c => new { 
            c.ConceptoId, 
            c.Nombre, 
            c.Descripcion, 
            c.PrecioUnitario, 
            c.EsRecurrente 
        }).ToListAsync();
        
        return Ok(conceptos);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearConceptoRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        
        Guid? cuentaIdAsignar = null;

        // Si es SuperAdmin, el concepto puede ser global (si req.CuentaId es null)
        // Si es TenantAdmin, se asigna a su propia cuenta
        if (rol == "SuperAdmin")
        {
            cuentaIdAsignar = req.CuentaId; // Puede ser null (concepto global)
        }
        else
        {
            cuentaIdAsignar = Guid.Parse(cuentaIdClaim);
        }

        var nuevo = new Concepto
        {
            CuentaId = cuentaIdAsignar, 
            Nombre = req.Nombre,
            Descripcion = req.Descripcion,
            PrecioUnitario = req.PrecioUnitario,
            EsRecurrente = req.EsRecurrente,
            Activo = true
        };

        _db.Conceptos.Add(nuevo);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Concepto creado", conceptoId = nuevo.ConceptoId });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] CrearConceptoRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        
        var concepto = await _db.Conceptos.FindAsync(id);
        if (concepto == null) return NotFound(new { mensaje = "Concepto no encontrado." });

        // Validar permisos: SuperAdmin puede editar todo, las empresas solo los suyos
        if (rol != "SuperAdmin" && concepto.CuentaId != Guid.Parse(cuentaIdClaim))
            return Forbid();

        concepto.Nombre = req.Nombre;
        concepto.Descripcion = req.Descripcion;
        concepto.PrecioUnitario = req.PrecioUnitario;
        concepto.EsRecurrente = req.EsRecurrente;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Concepto actualizado" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        
        var concepto = await _db.Conceptos.FindAsync(id);
        if (concepto == null) return NotFound(new { mensaje = "Concepto no encontrado." });

        if (rol != "SuperAdmin" && concepto.CuentaId != Guid.Parse(cuentaIdClaim))
            return Forbid();

        concepto.Activo = false; // Soft delete
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Concepto eliminado" });
    }
}

public class CrearConceptoRequest
{
    public Guid? CuentaId { get; set; } // Opcional: para asignar a una empresa específica
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PrecioUnitario { get; set; }
    public bool EsRecurrente { get; set; } = true;
}
