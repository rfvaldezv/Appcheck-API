using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using AppCheck.API.DTOs;
using AppCheck.API.Services;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    private readonly JwtService _jwtService;

    public AuthController(AppCheckDbContext db, JwtService jwtService)
    {
        _db = db;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        // 👇 IMPORTANTE: Incluir Cuenta y Sucursal para que el token tenga los nombres 👇
        var usuario = await _db.Usuarios
            .Include(u => u.Cuenta)
            .Include(u => u.Sucursal)
            .FirstOrDefaultAsync(u => u.Email == req.Email && u.Activo);

        if (usuario == null) return Unauthorized(new { mensaje = "Credenciales incorrectas." });

        // Comparar con SHA256
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(req.Password));
        var hashIngresado = Convert.ToHexString(bytes);

        if (usuario.PasswordHash != hashIngresado)
            return Unauthorized(new { mensaje = "Credenciales incorrectas." });

        var token = _jwtService.GenerarToken(usuario);

        return Ok(new
        {
            token,
            usuario = new
            {
                usuario.UsuarioId,
                usuario.Nombre,
                usuario.Email,
                usuario.Rol,
                usuario.CuentaId,
                Empresa = usuario.Cuenta?.NombreComercial ?? "AppCheck",
                Sucursal = usuario.Sucursal?.Nombre ?? "Todas",
                usuario.SucursalId
            }
        });
    }

    [HttpPost("seed")]
    public async Task<IActionResult> Seed()
    {
        var cuentaAppCheck = await _db.Cuentas
            .FirstOrDefaultAsync(c => c.NombreComercial == "AppCheck SA de CV");

        if (cuentaAppCheck == null)
        {
            cuentaAppCheck = new Cuenta
            {
                TipoCuenta = "Independiente",
                NombreComercial = "AppCheck SA de CV",
                RFC = "APC260101ABC",
                Estado = "Activa"
            };
            _db.Cuentas.Add(cuentaAppCheck);
            await _db.SaveChangesAsync();
        }

        var admin = await _db.Usuarios
            .FirstOrDefaultAsync(u => u.Email == "admin@appcheck.com.mx");

        if (admin == null)
        {
            admin = new Usuario
            {
                CuentaId = cuentaAppCheck.CuentaId,
                Email = "admin@appcheck.com.mx",
                PasswordHash = "Admin123!", // 👈 Se hashea abajo
                Nombre = "SuperAdmin AppCheck",
                Rol = "SuperAdmin",
                Activo = true
            };

            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes("Admin123!"));
            admin.PasswordHash = Convert.ToHexString(bytes);

            _db.Usuarios.Add(admin);
            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            mensaje = "Seed ejecutado correctamente.",
            cuentaId = cuentaAppCheck.CuentaId,
            usuarioId = admin.UsuarioId,
            email = admin.Email,
            password = "Admin123!"
        });
    }
}
