using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AppCheck.Data.Entities;

namespace AppCheck.API.Services;

public class JwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerarToken(Usuario usuario)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "ClaveSecretaSuperSegura1234567890");
        
        // 👇 INCLUIR TODOS LOS CLAIMS NECESARIOS 👇
        var claims = new List<Claim>
        {
            new Claim("UsuarioId", usuario.UsuarioId.ToString()), // 👈 CLAVE PARA CAMBIO DE CONTRASEÑA
            new Claim("CuentaId", usuario.CuentaId.ToString()),
            new Claim("Rol", usuario.Rol),
            new Claim("Nombre", usuario.Nombre),
            new Claim("SucursalId", usuario.SucursalId?.ToString() ?? ""),
            new Claim("Empresa", usuario.Cuenta?.NombreComercial ?? "AppCheck"), // 👈 NOMBRE DE EMPRESA
            new Claim("Sucursal", usuario.Sucursal?.Nombre ?? "Todas") // 👈 NOMBRE DE SUCURSAL
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddDays(7),
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }
}
