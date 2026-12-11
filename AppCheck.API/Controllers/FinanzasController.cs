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

    // GET: Obtener Suscripción de una empresa
    [HttpGet("suscripcion/{cuentaId}")]
    public async Task<IActionResult> ObtenerSuscripcion(Guid cuentaId)
    {
        var suscripcion = await _db.Suscripciones
            .Include(s => s.Plan)
            .Include(s => s.Detalles).ThenInclude(d => d.Concepto)
            .FirstOrDefaultAsync(s => s.CuentaId == cuentaId && s.Estado == "Activa");

        if (suscripcion == null) return NotFound(new { mensaje = "No hay suscripción activa." });

        var totalMensual = suscripcion.Detalles.Sum(d => d.Subtotal);
        
        return Ok(new {
            suscripcion.SuscripcionId,
            suscripcion.FechaInicio,
            suscripcion.FechaFin,
            suscripcion.Estado,
            Plan = suscripcion.Plan?.Nombre,
            LimiteEmpleados = suscripcion.LimiteEmpleados,
            TotalMensual = totalMensual,
            Detalles = suscripcion.Detalles.Select(d => new {
                d.SuscripcionDetalleId,
                d.ConceptoId,
                Concepto = d.Concepto?.Nombre,
                d.Cantidad,
                d.PrecioUnitario,
                d.Subtotal
            })
        });
    }

    // POST: Registrar Pago
    [HttpPost("pago")]
    public async Task<IActionResult> RegistrarPago([FromBody] RegistrarPagoRequest req)
    {
        var nuevoPago = new Pago
        {
            CuentaId = req.CuentaId,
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

    // GET: Listar Pagos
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

    [HttpGet("features/{cuentaId}")]
    public async Task<IActionResult> ObtenerFeatures(Guid cuentaId)
    {
        var suscripcion = await _db.Suscripciones.FirstOrDefaultAsync(s => s.CuentaId == cuentaId && s.Estado == "Activa");
        return Ok(new { tieneSimulador = suscripcion?.TieneSimulador ?? false });
    }
}

public class RegistrarPagoRequest
{
    public Guid CuentaId { get; set; }
    public Guid? FacturaId { get; set; }
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = "Transferencia";
    public string? Referencia { get; set; }
}
