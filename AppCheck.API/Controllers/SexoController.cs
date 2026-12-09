using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SexoController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public SexoController(AppCheckDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var sexos = await _db.Sexos
            .OrderBy(s => s.Nombre)
            .Select(s => new { s.SexoId, s.Nombre })
            .ToListAsync();
        return Ok(sexos);
    }
}
