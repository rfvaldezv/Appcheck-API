using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsuarioController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public UsuarioController(AppCheckDbContext db) => _db = db;

    public class CrearUsuarioRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Rol { get; set; } = "SucursalAdmin";
        public Guid? SucursalId { get; set; }
        public Guid? CuentaId { get; set; } // Para SuperAdmin/Vendedor
    }

    // 👇 ÚNICO HELPER DE HASH 👇
    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }
    // 👆 FIN DEL HELPER 👆

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        
        var cuentaId = Guid.Parse(cuentaIdClaim);
        IQueryable<Usuario> query = _db.Usuarios.Include(u => u.Sucursal).Include(u => u.Cuenta);

        if (rol == "SuperAdmin")
        {
            // Ve todos los usuarios
        }
        else if (rol == "Vendedor")
        {
            query = query.Where(u => u.Cuenta.VendedorId == cuentaId);
        }
        else
        {
            query = query.Where(u => u.CuentaId == cuentaId);
        }

        var usuarios = await query.Select(u => new {
            u.UsuarioId,
            u.Nombre,
            u.Email,
            u.Rol,
            u.Activo,
            u.CuentaId,
            SucursalId = u.SucursalId,
            Sucursal = u.Sucursal != null ? u.Sucursal.Nombre : null,
            Empresa = u.Cuenta.NombreComercial
        }).ToListAsync();

        return Ok(usuarios);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rolActual = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaIdActual = Guid.Parse(cuentaIdClaim);
        
        if (rolActual != "SuperAdmin" && (req.Rol == "SuperAdmin" || req.Rol == "Vendedor"))
            return Forbid();

        Guid? cuentaDestino;
        
        if (rolActual == "SuperAdmin")
        {
            if (!req.CuentaId.HasValue) return BadRequest(new { mensaje = "Debes seleccionar una empresa." });
            cuentaDestino = req.CuentaId.Value;
        }
        else if (rolActual == "Vendedor")
        {
            if (!req.CuentaId.HasValue) return BadRequest(new { mensaje = "Debes seleccionar una empresa." });
            var empresaEsDelVendedor = await _db.Cuentas.AnyAsync(c => c.CuentaId == req.CuentaId.Value && c.VendedorId == cuentaIdActual);
            if (!empresaEsDelVendedor) return Forbid();
            cuentaDestino = req.CuentaId.Value;
        }
        else
        {
            cuentaDestino = cuentaIdActual;
        }

        if (await _db.Usuarios.AnyAsync(u => u.Email == req.Email))
            return BadRequest(new { mensaje = "El correo ya está registrado." });

        var nuevoUsuario = new Usuario
        {
            CuentaId = cuentaDestino.Value,
            Nombre = req.Nombre,
            Email = req.Email,
            PasswordHash = HashPassword(req.Password),
            Rol = req.Rol,
            SucursalId = (req.Rol == "SucursalAdmin" || req.Rol == "RH") ? req.SucursalId : null,
            Activo = true
        };

        _db.Usuarios.Add(nuevoUsuario);
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Usuario creado correctamente", usuarioId = nuevoUsuario.UsuarioId });
    }

    [HttpPut("{id}/estado")]
    public async Task<IActionResult> CambiarEstado(Guid id)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound();
        
        usuario.Activo = !usuario.Activo;
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Estado actualizado", activo = usuario.Activo });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Editar(Guid id, [FromBody] CrearUsuarioRequest req)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });

        usuario.Nombre = req.Nombre;
        usuario.Email = req.Email;
        if (!string.IsNullOrEmpty(req.Password))
            usuario.PasswordHash = HashPassword(req.Password);
        usuario.Rol = req.Rol;
        usuario.SucursalId = (req.Rol == "SucursalAdmin" || req.Rol == "RH") ? req.SucursalId : null;

        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Usuario actualizado correctamente." });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(Guid id)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });

        usuario.Activo = false;
        await _db.SaveChangesAsync();
        return Ok(new { mensaje = "Usuario desactivado correctamente." });
    }

    [HttpGet("empresas")]
    public async Task<IActionResult> ListarEmpresas()
    {
        var rol = User.FindFirst("Rol")?.Value;
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        IQueryable<Cuenta> query = _db.Cuentas.Where(c => !c.EsHolding && c.Estado == "Activa");

        if (rol == "SuperAdmin")
        {
            // Ve todas las empresas
        }
        else if (rol == "Vendedor")
        {
            query = query.Where(c => c.VendedorId == cuentaId);
        }
        else
        {
            query = query.Where(c => c.CuentaId == cuentaId);
        }

        var empresas = await query
            .Select(c => new { c.CuentaId, c.NombreComercial })
            .ToListAsync();

        return Ok(empresas);
    }

    public class CambiarPasswordRequest
    {
        public string PasswordActual { get; set; } = string.Empty;
        public string PasswordNueva { get; set; } = string.Empty;
    }

    [HttpPost("cambiar-password")]
    public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordRequest req)
    {
        var usuarioIdClaim = User.FindFirst("UsuarioId")?.Value;
        if (string.IsNullOrEmpty(usuarioIdClaim)) return Unauthorized(new { mensaje = "Token inválido o sin UsuarioId." });
        var usuarioId = Guid.Parse(usuarioIdClaim);

        var usuario = await _db.Usuarios.FindAsync(usuarioId);
        if (usuario == null) return NotFound(new { mensaje = "Usuario no encontrado." });

        if (usuario.PasswordHash != HashPassword(req.PasswordActual))
            return BadRequest(new { mensaje = "La contraseña actual es incorrecta." });

        if (string.IsNullOrWhiteSpace(req.PasswordNueva))
            return BadRequest(new { mensaje = "La nueva contraseña no puede estar vacía." });

        usuario.PasswordHash = HashPassword(req.PasswordNueva);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Contraseña actualizada correctamente." });
    }
}
