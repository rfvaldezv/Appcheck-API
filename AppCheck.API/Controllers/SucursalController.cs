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
                    s.CuentaId,        // 👈 FIX: ahora sí viene
                    s.Nombre,
                    s.Direccion,
                    s.Latitud,
                    s.Longitud,
                    s.RadioMetros
                })
                .ToListAsync();

            return Ok(sucursales);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearSucursalRequest req)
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
                RadioMetros = req.RadioMetros
            };

            _db.Sucursales.Add(nueva);
            await _db.SaveChangesAsync();
            return Ok(new { mensaje = "Sucursal creada", sucursalId = nueva.SucursalId });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(Guid id, [FromBody] CrearSucursalRequest req)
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
