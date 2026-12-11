using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FacturacionController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public FacturacionController(AppCheckDbContext db) => _db = db;

    // =====================================================
    // 1. CORTE MENSUAL (Genera los cargos)
    // =====================================================
    public class GenerarCorteRequest
    {
        public string Periodo { get; set; } = string.Empty; // Ej. "2026-12"
    }

    [HttpPost("corte")]
    public async Task<IActionResult> GenerarCorte([FromBody] GenerarCorteRequest request)
    {
        var rol = User.FindFirst("Rol")?.Value;
        if (rol != "SuperAdmin") return Forbid("Solo el SuperAdmin puede ejecutar el corte.");

        if (string.IsNullOrEmpty(request.Periodo))
            return BadRequest(new { mensaje = "Debes indicar el período (ej. 2026-12)." });

        // 1. Obtener todas las suscripciones activas
        var suscripciones = await _db.Suscripciones
            .Include(s => s.Detalles).ThenInclude(d => d.Concepto)
            .Where(s => s.Estado == "Activa")
            .ToListAsync();

        if (!suscripciones.Any())
            return Ok(new { mensaje = "No hay suscripciones activas para procesar.", totalCargos = 0 });

        var cargosGenerados = new List<Cargo>();
        decimal totalFacturado = 0;

        foreach (var sub in suscripciones)
        {
            // Evitar duplicados en el mismo período
            var yaExiste = await _db.Cargos.AnyAsync(c => c.SuscripcionId == sub.SuscripcionId && c.Periodo == request.Periodo);
            if (yaExiste) continue;

            foreach (var detalle in sub.Detalles)
            {
                var cargo = new Cargo
                {
                    CuentaId = sub.CuentaId,
                    SuscripcionId = sub.SuscripcionId,
                    Concepto = detalle.Concepto?.Nombre ?? "Concepto",
                    Monto = detalle.Subtotal,
                    FechaCargo = DateTimeOffset.UtcNow,
                    Periodo = request.Periodo,
                    Facturado = false
                };
                cargosGenerados.Add(cargo);
                totalFacturado += cargo.Monto;
            }
        }

        if (cargosGenerados.Any())
        {
            _db.Cargos.AddRange(cargosGenerados);
            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            mensaje = $"Corte generado para {cargosGenerados.Count} conceptos.",
            totalCargos = cargosGenerados.Count,
            totalFacturado,
            periodo = request.Periodo
        });
    }

    // =====================================================
    // 2. LISTAR CARGOS GENERADOS
    // =====================================================
    [HttpGet("cargos")]
    public async Task<IActionResult> ListarCargos([FromQuery] string? periodo = null)
    {
        var rol = User.FindFirst("Rol")?.Value;
        if (rol != "SuperAdmin") return Forbid("Solo el SuperAdmin puede ver los cargos.");

        var query = _db.Cargos.Include(c => c.Cuenta).AsQueryable();
        if (!string.IsNullOrEmpty(periodo)) query = query.Where(c => c.Periodo == periodo);

        var cargos = await query
            .OrderByDescending(c => c.FechaCargo)
            .Select(c => new
            {
                c.CargoId,
                c.Periodo,
                c.Concepto,
                c.Monto,
                c.FechaCargo,
                c.Facturado,
                Cuenta = c.Cuenta.NombreComercial
            })
            .ToListAsync();

        return Ok(cargos);
    }

    // =====================================================
    // 3. FACTURAR CARGOS (Genera la factura)
    // =====================================================
    [HttpPost("facturar")]
    public async Task<IActionResult> FacturarCargos([FromBody] FacturarRequest request)
    {
        var rol = User.FindFirst("Rol")?.Value;
        if (rol != "SuperAdmin") return Forbid("Solo el SuperAdmin puede facturar.");

        var cargos = await _db.Cargos
            .Where(c => c.Periodo == request.Periodo && !c.Facturado)
            .ToListAsync();

        if (!cargos.Any())
            return Ok(new { mensaje = "No hay cargos pendientes de facturar en este período.", totalFacturado = 0 });

        // Agrupar por Cuenta
        var cargosPorCuenta = cargos.GroupBy(c => c.CuentaId);

        var facturasGeneradas = new List<Factura>();
        decimal totalFacturado = 0;

        foreach (var grupo in cargosPorCuenta)
        {
            var total = grupo.Sum(c => c.Monto);
            var factura = new Factura
            {
                CuentaId = grupo.Key,
                Subtotal = total,
                IVA = total * 0.16m, // 16% IVA (ajustar según régimen)
                Total = total * 1.16m,
                Estado = "Emitida",
                FechaEmision = DateTimeOffset.UtcNow,
                PeriodoInicio = DateTimeOffset.Parse($"{request.Periodo}-01"),
                PeriodoFin = DateTimeOffset.Parse($"{request.Periodo}-01").AddMonths(1).AddDays(-1)
            };
            facturasGeneradas.Add(factura);
            totalFacturado += factura.Total;

            // Marcar cargos como facturados
            foreach (var cargo in grupo)
            {
                cargo.Facturado = true;
                cargo.FacturaId = factura.FacturaId;
            }
        }

        _db.Facturas.AddRange(facturasGeneradas);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            mensaje = $"Se generaron {facturasGeneradas.Count} facturas.",
            totalFacturas = facturasGeneradas.Count,
            totalFacturado,
            periodo = request.Periodo
        });
    }
}

public class FacturarRequest
{
    public string Periodo { get; set; } = string.Empty;
}
