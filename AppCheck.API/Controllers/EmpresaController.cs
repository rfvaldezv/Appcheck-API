using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EmpresaController : ControllerBase
    {
        private readonly AppCheckDbContext _db;
        public EmpresaController(AppCheckDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var rol = User.FindFirst("Rol")?.Value?.Trim();
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaId = Guid.Parse(cuentaIdClaim);

            Console.WriteLine($"🔍 GET Empresa - Rol: '{rol}' - CuentaId: '{cuentaId}'");

            IQueryable<Cuenta> query = _db.Cuentas.Where(c => !c.EsHolding && c.Estado == "Activa");

            if (string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
            {
                // todas
            }
            else if (string.Equals(rol, "Vendedor", StringComparison.OrdinalIgnoreCase))
            {
                // Solo las empresas que él dio de alta
                query = query.Where(c => c.VendedorId == cuentaId);
            }
            else
            {
                // Solo su propia empresa
                query = query.Where(c => c.CuentaId == cuentaId);
            }

            var empresas = await query
                .Select(c => new
                {
                    c.CuentaId,
                    c.NombreComercial,
                    c.RFC,
                    c.TipoCuenta,
                    c.Estado,
                    c.VendedorId,
                    c.RazonSocial,
                    c.RegimenFiscal,
                    c.CodigoPostalFiscal,
                    c.DireccionFiscal,
                    c.CorreoFacturacion,
                    c.FacturacionPorSucursal,
                    // 👇 NUEVOS CAMPOS 👇
                    c.RegistroPatronal,
                    c.LogotipoBase64,
                    c.CredencialAltoCm,
                    c.CredencialAnchoCm,
                    // 👆 FIN DE NUEVOS CAMPOS 👆
                    TotalSucursales = _db.Sucursales.Count(s => s.CuentaId == c.CuentaId && s.Activa)
                })
                .ToListAsync();

            return Ok(empresas);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearEmpresaRequest req)
        {
            var rol = User.FindFirst("Rol")?.Value;
            if (rol != "SuperAdmin" && rol != "Vendedor")
                return Forbid();

            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var vendedorId = Guid.Parse(cuentaIdClaim);

            var nueva = new Cuenta
            {
                CuentaId = Guid.NewGuid(),
                NombreComercial = req.NombreComercial,
                RFC = req.RFC,
                TipoCuenta = req.TipoCuenta ?? "Empresa",
                Estado = "Activa",
                EsHolding = false,
                VendedorId = rol == "Vendedor" ? vendedorId : req.VendedorId,
                FechaCreacion = DateTimeOffset.UtcNow,
                RazonSocial = req.RazonSocial,
                RegimenFiscal = req.RegimenFiscal,
                CodigoPostalFiscal = req.CodigoPostalFiscal,
                DireccionFiscal = req.DireccionFiscal,
                CorreoFacturacion = req.CorreoFacturacion,
                FacturacionPorSucursal = req.FacturacionPorSucursal,
                RegistroPatronal = req.RegistroPatronal,
                LogotipoBase64 = req.LogotipoBase64,
                CredencialAltoCm = req.CredencialAltoCm,
                CredencialAnchoCm = req.CredencialAnchoCm
            };

            _db.Cuentas.Add(nueva);
            await _db.SaveChangesAsync();

            return Ok(new { mensaje = "Empresa creada", cuentaId = nueva.CuentaId });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Editar(Guid id, [FromBody] CrearEmpresaRequest req)
        {
            var rol = User.FindFirst("Rol")?.Value;
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaIdToken = Guid.Parse(cuentaIdClaim);

            var empresa = await _db.Cuentas.FirstOrDefaultAsync(c => c.CuentaId == id);
            if (empresa == null) return NotFound(new { mensaje = "Empresa no encontrada." });

            if (rol != "SuperAdmin" && rol != "Vendedor")
                return Forbid();

            if (rol == "Vendedor" && empresa.VendedorId != cuentaIdToken)
                return Unauthorized(new { mensaje = "No tienes permiso para editar esta empresa." });

            empresa.NombreComercial = req.NombreComercial;
            empresa.RFC = req.RFC;
            empresa.TipoCuenta = req.TipoCuenta ?? empresa.TipoCuenta;
            empresa.VendedorId = req.VendedorId;
            empresa.RazonSocial = req.RazonSocial;
            empresa.RegimenFiscal = req.RegimenFiscal;
            empresa.CodigoPostalFiscal = req.CodigoPostalFiscal;
            empresa.DireccionFiscal = req.DireccionFiscal;
            empresa.CorreoFacturacion = req.CorreoFacturacion;
            empresa.FacturacionPorSucursal = req.FacturacionPorSucursal;
            empresa.RegistroPatronal = req.RegistroPatronal;
            empresa.LogotipoBase64 = req.LogotipoBase64;
            empresa.CredencialAltoCm = req.CredencialAltoCm;
            empresa.CredencialAnchoCm = req.CredencialAnchoCm;

            await _db.SaveChangesAsync();
            return Ok(new { mensaje = "Empresa actualizada correctamente." });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(Guid id)
        {
            var rol = User.FindFirst("Rol")?.Value?.Trim();
            if (!string.Equals(rol, "SuperAdmin", StringComparison.OrdinalIgnoreCase))
                return Forbid();

            var empresa = await _db.Cuentas.FirstOrDefaultAsync(c => c.CuentaId == id);
            if (empresa == null) return NotFound(new { mensaje = "Empresa no encontrada." });

            var tieneSucursales = await _db.Sucursales.AnyAsync(s => s.CuentaId == id && s.Activa);
            if (tieneSucursales)
                return BadRequest(new { mensaje = "No se puede eliminar la empresa porque tiene sucursales activas. Elimina primero las sucursales." });

            var tieneUsuarios = await _db.Usuarios.AnyAsync(u => u.CuentaId == id);
            if (tieneUsuarios)
                return BadRequest(new { mensaje = "No se puede eliminar la empresa porque tiene usuarios asignados." });

            empresa.Estado = "Inactiva";
            await _db.SaveChangesAsync();

            return Ok(new { mensaje = "Empresa eliminada correctamente." });
        }
    }

    public class CrearEmpresaRequest
    {
        public string NombreComercial { get; set; } = string.Empty;
        public string? RFC { get; set; }
        public string? TipoCuenta { get; set; }
        public Guid? VendedorId { get; set; }
        public string? RazonSocial { get; set; }
        public string? RegimenFiscal { get; set; }
        public string? CodigoPostalFiscal { get; set; }
        public string? DireccionFiscal { get; set; }
        public string? CorreoFacturacion { get; set; }
        public bool FacturacionPorSucursal { get; set; } = false;
        public string? RegistroPatronal { get; set; }
        public string? LogotipoBase64 { get; set; }
        public decimal? CredencialAltoCm { get; set; }
        public decimal? CredencialAnchoCm { get; set; }
    }
}
