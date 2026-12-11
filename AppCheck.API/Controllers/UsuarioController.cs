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
    }

    // Helper para hashear la contraseña con SHA256
    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rol = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        
        var cuentaId = Guid.Parse(cuentaIdClaim);
        IQueryable<Usuario> query = _db.Usuarios.Include(u => u.Sucursal);

        if (rol != "SuperAdmin") query = query.Where(u => u.CuentaId == cuentaId);

        var usuarios = await query.Select(u => new {
            u.UsuarioId,
            u.Nombre,
            u.Email,
            u.Rol,
            u.Activo,
            SucursalId = u.SucursalId,
            Sucursal = u.Sucursal != null ? u.Sucursal.Nombre : null
        }).ToListAsync();

        return Ok(usuarios);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        var rolActual = User.FindFirst("Rol")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        if (await _db.Usuarios.AnyAsync(u => u.Email == req.Email))
            return BadRequest(new { mensaje = "El correo ya está registrado." });

        if (rolActual != "SuperAdmin" && req.Rol == "SuperAdmin")
            return Forbid();

        var nuevoUsuario = new Usuario
        {
            CuentaId = cuentaId,
            Nombre = req.Nombre,
            Email = req.Email,
            PasswordHash = HashPassword(req.Password),
            Rol = req.Rol,
            SucursalId = req.Rol == "SucursalAdmin" ? req.SucursalId : null,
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
}
