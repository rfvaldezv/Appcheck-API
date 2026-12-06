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
    public class DiaFeriadoController : ControllerBase
    {
        private readonly AppCheckDbContext _db;
        public DiaFeriadoController(AppCheckDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Listar()
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaId = Guid.Parse(cuentaIdClaim);

            var dias = await _db.DiasFeriados
                .Where(d => d.CuentaId == cuentaId && d.Activo)
                .OrderBy(d => d.Fecha)
                .Select(d => new { d.DiaFeriadoId, d.Fecha, d.Descripcion })
                .ToListAsync();

            return Ok(dias);
        }

        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearDiaFeriadoRequest req)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaId = Guid.Parse(cuentaIdClaim);

            var nuevo = new DiaFeriado
            {
                CuentaId = cuentaId,
                Fecha = req.Fecha,
                Descripcion = req.Descripcion
            };

            _db.DiasFeriados.Add(nuevo);
            await _db.SaveChangesAsync();

            return Ok(new { mensaje = "Día feriado creado", diaFeriadoId = nuevo.DiaFeriadoId });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Eliminar(Guid id)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaId = Guid.Parse(cuentaIdClaim);

            var dia = await _db.DiasFeriados.FirstOrDefaultAsync(d => d.DiaFeriadoId == id && d.CuentaId == cuentaId);
            if (dia == null) return NotFound(new { mensaje = "Día feriado no encontrado." });

            dia.Activo = false;
            await _db.SaveChangesAsync();

            return Ok(new { mensaje = "Día feriado eliminado." });
        }
    }

    public class CrearDiaFeriadoRequest
    {
        public DateTime Fecha { get; set; }
        public string Descripcion { get; set; } = string.Empty;
    }
}
