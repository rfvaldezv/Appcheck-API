using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;
using AppCheck.API.DTOs;

namespace AppCheck.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class SucursalController : ControllerBase
    {
        private readonly AppCheckDbContext _db;
        public SucursalController(AppCheckDbContext db) => _db = db;

        // 👇 NUEVO DTO CON CAMPOS FISCALES 👇
        public class SucursalConDatosFiscalesRequest
        {
            public string Nombre { get; set; } = string.Empty;
            public string? Direccion { get; set; }
            public decimal? Latitud { get; set; }
            public decimal? Longitud { get; set; }
            public int RadioMetros { get; set; } = 50;
            public Guid? CuentaId { get; set; }
            
            public bool UsaDatosFiscalesDeEmpresa { get; set; } = true;
            public string? RFC { get; set; }
            public string? RazonSocial { get; set; }
            public string? RegimenFiscal { get; set; }
            public string? CodigoPostalFiscal { get; set; }
            public string? DireccionFiscal { get; set; }
            public string? CorreoFacturacion { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] Guid? cuentaId = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            var rol = User.FindFirst("Rol")?.Value?.Trim();
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaToken = Guid.Parse(cuentaIdClaim);

            IQueryable<Sucursal> q = _db.Sucursales.Where(s => s.Activa);

            if (string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(rol, "Vendedor", StringComparison.OrdinalIgnoreCase))
            {
                if (cuentaId.HasValue) q = q.Where(s => s.CuentaId == cuentaId.Value);
            }
            else
            {
                q = q.Where(s => s.CuentaId == cuentaToken);
            }

            var sucursales = await q
                .Select(s => new {
                    s.SucursalId,
                    s.CuentaId,
                    s.Nombre,
                    s.Direccion,
                    s.Latitud,
                    s.Longitud,
                    s.RadioMetros,
                    // 👇 NUEVOS CAMPOS 👇
                    s.UsaDatosFiscalesDeEmpresa,
                    s.RFC,
                    s.RazonSocial,
                    s.RegimenFiscal,
                    s.CodigoPostalFiscal,
                    s.DireccionFiscal,
                    s.CorreoFacturacion
                })
                .ToListAsync();

            return Ok(sucursales);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] SucursalConDatosFiscalesRequest req)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            var rol = User.FindFirst("Rol")?.Value;

            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            Guid cuentaId;
            if ((rol == "SuperAdmin" || rol == "Vendedor") && req.CuentaId.HasValue)
                cuentaId = req.CuentaId.Value;
            else
                cuentaId = Guid.Parse(cuentaIdClaim);

            var nueva = new Sucursal
            {
                SucursalId = Guid.NewGuid(),
                CuentaId = cuentaId,
                Nombre = req.Nombre,
                Direccion = req.Direccion,
                Latitud = req.Latitud,
                Longitud = req.Longitud,
                RadioMetros = req.RadioMetros,
                // 👇 NUEVOS CAMPOS FISCALES 👇
                UsaDatosFiscalesDeEmpresa = req.UsaDatosFiscalesDeEmpresa,
                RFC = req.UsaDatosFiscalesDeEmpresa ? null : req.RFC,
                RazonSocial = req.UsaDatosFiscalesDeEmpresa ? null : req.RazonSocial,
                RegimenFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.RegimenFiscal,
                CodigoPostalFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.CodigoPostalFiscal,
                DireccionFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.DireccionFiscal,
                CorreoFacturacion = req.UsaDatosFiscalesDeEmpresa ? null : req.CorreoFacturacion,
            };

            _db.Sucursales.Add(nueva);
            await _db.SaveChangesAsync();
            return Ok(new { mensaje = "Sucursal creada", sucursalId = nueva.SucursalId });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(Guid id, [FromBody] SucursalConDatosFiscalesRequest req)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            var rol = User.FindFirst("Rol")?.Value;

            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaIdToken = Guid.Parse(cuentaIdClaim);

            var sucursal = await _db.Sucursales.FirstOrDefaultAsync(s => s.SucursalId == id);
            if (sucursal == null) return NotFound(new { mensaje = "Sucursal no encontrada." });

            if (rol != "SuperAdmin" && rol != "Vendedor" && sucursal.CuentaId != cuentaIdToken)
                return Unauthorized(new { mensaje = "No tienes permiso para editar esta sucursal." });

            sucursal.Nombre = req.Nombre;
            sucursal.Direccion = req.Direccion;
            sucursal.Latitud = req.Latitud;
            sucursal.Longitud = req.Longitud;
            sucursal.RadioMetros = req.RadioMetros;

            // 👇 NUEVOS CAMPOS FISCALES 👇
            sucursal.UsaDatosFiscalesDeEmpresa = req.UsaDatosFiscalesDeEmpresa;
            sucursal.RFC = req.UsaDatosFiscalesDeEmpresa ? null : req.RFC;
            sucursal.RazonSocial = req.UsaDatosFiscalesDeEmpresa ? null : req.RazonSocial;
            sucursal.RegimenFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.RegimenFiscal;
            sucursal.CodigoPostalFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.CodigoPostalFiscal;
            sucursal.DireccionFiscal = req.UsaDatosFiscalesDeEmpresa ? null : req.DireccionFiscal;
            sucursal.CorreoFacturacion = req.UsaDatosFiscalesDeEmpresa ? null : req.CorreoFacturacion;

            if ((rol == "SuperAdmin" || rol == "Vendedor") && req.CuentaId.HasValue)
                sucursal.CuentaId = req.CuentaId.Value;

            await _db.SaveChangesAsync();
            return Ok(new { mensaje = "Sucursal actualizada correctamente." });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(Guid id)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            var rol = User.FindFirst("Rol")?.Value?.Trim();
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaToken = Guid.Parse(cuentaIdClaim);

            var sucursal = await _db.Sucursales.FirstOrDefaultAsync(s => s.SucursalId == id);
            if (sucursal == null) return NotFound(new { mensaje = "Sucursal no encontrada." });

            if (!string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(rol, "Vendedor", StringComparison.OrdinalIgnoreCase) &&
                sucursal.CuentaId != cuentaToken)
            {
                return Unauthorized(new { mensaje = "No tienes permiso para eliminar esta sucursal." });
            }

            var tieneEmpleados = await _db.Empleados.AnyAsync(e => e.SucursalId == id);
            if (tieneEmpleados)
                return BadRequest(new { mensaje = "No se puede eliminar la sucursal porque tiene empleados asignados." });

            sucursal.Activa = false;
            await _db.SaveChangesAsync();

            return Ok(new { mensaje = "Sucursal eliminada correctamente." });
        }
    }
}
