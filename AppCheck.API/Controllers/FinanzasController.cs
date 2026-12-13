using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FinanzasController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public FinanzasController(AppCheckDbContext db) => _db = db;

    // =====================================================
    // SUSCRIPCIONES
    // =====================================================

    [HttpGet("suscripcion/{cuentaId}")]
    public async Task<IActionResult> ObtenerSuscripcion(Guid cuentaId, [FromQuery] Guid? sucursalId = null)
    {
        var query = _db.Suscripciones
            .Include(s => s.Plan)
            .Include(s => s.Sucursal)
            .Include(s => s.Detalles).ThenInclude(d => d.Concepto)
            .Where(s => s.CuentaId == cuentaId && s.Estado == "Activa");

        if (sucursalId.HasValue && sucursalId.Value != Guid.Empty)
            query = query.Where(s => s.SucursalId == sucursalId.Value);

        var suscripcion = await query.FirstOrDefaultAsync();

        if (suscripcion == null) 
            return NotFound(new { mensaje = "No hay suscripción activa para esta sucursal." });

        var totalMensual = suscripcion.Detalles.Sum(d => d.Cantidad * d.PrecioUnitario);
        
        return Ok(new {
            suscripcion.SuscripcionId,
            suscripcion.CuentaId,
            suscripcion.SucursalId,
            suscripcion.FechaInicio,
            suscripcion.FechaFin,
            suscripcion.Estado,
            Plan = suscripcion.Plan?.Nombre,
            Sucursal = suscripcion.Sucursal?.Nombre ?? "Matriz",
            LimiteEmpleados = suscripcion.LimiteEmpleados,
            TieneSimulador = suscripcion.TieneSimulador,
            TotalMensual = totalMensual,
            Detalles = suscripcion.Detalles.Select(d => new {
                d.SuscripcionDetalleId,
                d.ConceptoId,
                Concepto = d.Concepto?.Nombre,
                d.Cantidad,
                d.PrecioUnitario,
                Subtotal = d.Cantidad * d.PrecioUnitario
            })
        });
    }

    [HttpPost("suscripcion")]
    public async Task<IActionResult> CrearSuscripcion([FromBody] CrearSuscripcionRequest req)
    {
        if (req.CuentaId == Guid.Empty || req.SucursalId == Guid.Empty)
            return BadRequest(new { mensaje = "Debes seleccionar una empresa y una sucursal." });

        if (req.PlanId == Guid.Empty)
        {
            var planDefecto = await _db.Planes.FirstOrDefaultAsync();
            if (planDefecto == null) return BadRequest(new { mensaje = "No hay planes configurados en el sistema." });
            req.PlanId = planDefecto.PlanId;
        }

        var existe = await _db.Suscripciones.AnyAsync(s => s.CuentaId == req.CuentaId && s.SucursalId == req.SucursalId && s.Estado == "Activa");
        if (existe) return BadRequest(new { mensaje = "Ya existe una suscripción activa para esta sucursal." });

        var nueva = new Suscripcion
        {
            CuentaId = req.CuentaId,
            SucursalId = req.SucursalId,
            PlanId = req.PlanId,
            LimiteEmpleados = req.LimiteEmpleados,
            LimiteKioskos = req.LimiteKioskos,
            TieneSimulador = req.TieneSimulador,
            Estado = "Activa",
            FechaInicio = DateTimeOffset.UtcNow,
            Detalles = req.Detalles.Select(d => new SuscripcionDetalle
            {
                ConceptoId = d.ConceptoId,
                Cantidad = d.Cantidad,
                PrecioUnitario = d.PrecioUnitario
            }).ToList()
        };

        _db.Suscripciones.Add(nueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Suscripción creada correctamente", suscripcionId = nueva.SuscripcionId });
    }

    [HttpPut("suscripcion/{id}")]
    public async Task<IActionResult> EditarSuscripcion(Guid id, [FromBody] CrearSuscripcionRequest req)
    {
        var suscripcion = await _db.Suscripciones
            .Include(s => s.Detalles)
            .FirstOrDefaultAsync(s => s.SuscripcionId == id);

        if (suscripcion == null) return NotFound(new { mensaje = "Suscripción no encontrada." });

        suscripcion.LimiteEmpleados = req.LimiteEmpleados;
        suscripcion.LimiteKioskos = req.LimiteKioskos;
        suscripcion.TieneSimulador = req.TieneSimulador;
        
        if (req.PlanId != Guid.Empty) suscripcion.PlanId = req.PlanId;

        // 👇 ACTUALIZACIÓN SEGURA DE DETALLES 👇
        var conceptosRequest = req.Detalles.Select(d => d.ConceptoId).ToList();
        
        // Eliminar los que ya no están
        var detallesAEliminar = suscripcion.Detalles
            .Where(d => !conceptosRequest.Contains(d.ConceptoId))
            .ToList();
        
        foreach (var detalle in detallesAEliminar)
            _db.SuscripcionDetalles.Remove(detalle);

        // Actualizar existentes o crear nuevos
        foreach (var detalleReq in req.Detalles)
        {
            var detalleExistente = suscripcion.Detalles
                .FirstOrDefault(d => d.ConceptoId == detalleReq.ConceptoId);

            if (detalleExistente != null)
            {
                detalleExistente.Cantidad = detalleReq.Cantidad;
                detalleExistente.PrecioUnitario = detalleReq.PrecioUnitario;
            }
            else
            {
                suscripcion.Detalles.Add(new SuscripcionDetalle
                {
                    ConceptoId = detalleReq.ConceptoId,
                    Cantidad = detalleReq.Cantidad,
                    PrecioUnitario = detalleReq.PrecioUnitario
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Suscripción actualizada correctamente." });
    }

    [HttpDelete("suscripcion/{id}")]
    public async Task<IActionResult> EliminarSuscripcion(Guid id)
    {
        var suscripcion = await _db.Suscripciones.FindAsync(id);
        if (suscripcion == null) return NotFound(new { mensaje = "Suscripción no encontrada." });

        suscripcion.Estado = "Cancelada";
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Suscripción cancelada correctamente." });
    }

    // =====================================================
    // PAGOS
    // =====================================================

    [HttpPost("pago")]
    public async Task<IActionResult> RegistrarPago([FromBody] RegistrarPagoRequest req)
    {
        var nuevoPago = new Pago
        {
            CuentaId = req.CuentaId,
            SucursalId = req.SucursalId,
            FacturaId = req.FacturaId,
            Monto = req.Monto,
            MetodoPago = req.MetodoPago,
            Referencia = req.Referencia,
            FechaPago = DateTimeOffset.UtcNow
        };

        _db.Pagos.Add(nuevoPago);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Pago registrado", pagoId = nuevoPago.PagoId });
    }

    [HttpGet("pagos/{cuentaId}")]
    public async Task<IActionResult> ListarPagos(Guid cuentaId)
    {
        var pagos = await _db.Pagos
            .Where(p => p.CuentaId == cuentaId)
            .OrderByDescending(p => p.FechaPago)
            .Select(p => new { p.PagoId, p.Monto, p.FechaPago, p.MetodoPago, p.Referencia, p.Conciliado })
            .ToListAsync();
        return Ok(pagos);
    }

    [HttpPut("pago/{id}")]
    public async Task<IActionResult> EditarPago(Guid id, [FromBody] RegistrarPagoRequest req)
    {
        var pago = await _db.Pagos.FindAsync(id);
        if (pago == null) return NotFound(new { mensaje = "Pago no encontrado." });

        pago.Monto = req.Monto;
        pago.MetodoPago = req.MetodoPago;
        pago.Referencia = req.Referencia;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Pago actualizado correctamente." });
    }

    [HttpDelete("pago/{id}")]
    public async Task<IActionResult> EliminarPago(Guid id)
    {
        var pago = await _db.Pagos.FindAsync(id);
        if (pago == null) return NotFound(new { mensaje = "Pago no encontrado." });

        _db.Pagos.Remove(pago);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Pago eliminado correctamente." });
    }

    // =====================================================
    // FEATURES (ADD-ONS)
    // =====================================================

    [HttpGet("features/{cuentaId}")]
    public async Task<IActionResult> ObtenerFeatures(Guid cuentaId)
    {
        var suscripcion = await _db.Suscripciones.FirstOrDefaultAsync(s => s.CuentaId == cuentaId && s.Estado == "Activa");
        return Ok(new { tieneSimulador = suscripcion?.TieneSimulador ?? false });
    }
}

// =====================================================
// DTOs
// =====================================================
public class RegistrarPagoRequest
{
    public Guid CuentaId { get; set; }
    public Guid? SucursalId { get; set; }
    public Guid? FacturaId { get; set; }
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = "Transferencia";
    public string? Referencia { get; set; }
}

public class CrearSuscripcionRequest
{
    public Guid CuentaId { get; set; }
    public Guid SucursalId { get; set; }
    public Guid PlanId { get; set; }
    public int LimiteEmpleados { get; set; }
    public int LimiteKioskos { get; set; }
    public bool TieneSimulador { get; set; }
    public List<DetalleSuscripcionRequest> Detalles { get; set; } = new();
}

public class DetalleSuscripcionRequest
{
    public Guid ConceptoId { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}
