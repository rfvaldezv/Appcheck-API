using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppCheck.Data;
using AppCheck.Data.Entities;
using AppCheck.API.Services;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeeController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    private readonly FacialRecognitionService _facialService;

    private static readonly string[] MetodosValidos = new[] 
    { 
        "QR", "QR+Rostro", "ID+PIN", "ID+Rostro", "Rostro", "Huella" 
    };

    public EmployeeController(AppCheckDbContext db, FacialRecognitionService facialService)
    {
        _db = db;
        _facialService = facialService;
    }

    public class AltaEmpleadoRequest
    {
        public string NumeroEmpleado { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string PinRespaldo { get; set; } = string.Empty;
        public string MetodoLecturaPreferido { get; set; } = "QR";
        public Guid? SucursalId { get; set; }
        public Guid? TurnoId { get; set; }
        public Guid? AreaId { get; set; }
        public Guid? PuestoId { get; set; }
        public Guid? SexoId { get; set; }
        public string? CURP { get; set; }
        public List<string> FotosBase64 { get; set; } = new List<string>();
        public Guid? CuentaId { get; set; } // 👈 NUEVO: Para SuperAdmin/Vendedor
    }

    [HttpPost]
    public async Task<IActionResult> AltaEmpleado([FromBody] AltaEmpleadoRequest request)
    {
        var rol = User.FindFirst("Rol")?.Value;
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim))
            return Unauthorized(new { mensaje = "Token inválido o sin cuenta asociada." });

        Guid cuentaId;
        
        // 👇 SuperAdmin y Vendedor deben enviar la CuentaId en el request 👇
        if (rol == "SuperAdmin" || rol == "Vendedor")
        {
            if (!request.CuentaId.HasValue)
                return BadRequest(new { mensaje = "Debes seleccionar una empresa." });
            cuentaId = request.CuentaId.Value;
        }
        else
        {
            cuentaId = Guid.Parse(cuentaIdClaim);
        }

        // 👇 VALIDACIÓN DE LÍMITE DE EMPLEADOS (por sucursal) 👇
        if (request.SucursalId.HasValue)
        {
            var suscripcion = await _db.Suscripciones
                .FirstOrDefaultAsync(s => s.CuentaId == cuentaId 
                                       && s.SucursalId == request.SucursalId.Value
                                       && s.Estado == "Activa");

            if (suscripcion == null)
            {
                suscripcion = await _db.Suscripciones
                    .FirstOrDefaultAsync(s => s.CuentaId == cuentaId 
                                           && s.SucursalId == null 
                                           && s.Estado == "Activa");
            }

            if (suscripcion != null && suscripcion.LimiteEmpleados > 0)
            {
                var empleadosActuales = await _db.Empleados.CountAsync(e => 
                    e.CuentaId == cuentaId && 
                    e.SucursalId == request.SucursalId.Value && 
                    e.Estado == "Activo");
                
                if (empleadosActuales >= suscripcion.LimiteEmpleados)
                    return BadRequest(new { mensaje = $"Has alcanzado el límite de {suscripcion.LimiteEmpleados} empleados para esta sucursal." });
            }
        }
        // 👆 FIN DE LA VALIDACIÓN 👆

        if (!MetodosValidos.Contains(request.MetodoLecturaPreferido))
            return BadRequest(new { mensaje = $"Método inválido. Valores permitidos: {string.Join(", ", MetodosValidos)}" });

        if ((request.MetodoLecturaPreferido == "ID+PIN") && string.IsNullOrWhiteSpace(request.PinRespaldo))
            return BadRequest(new { mensaje = "El método ID+PIN requiere un PIN." });

        if (!string.IsNullOrWhiteSpace(request.PinRespaldo))
        {
            var parExiste = await _db.Empleados
                .AnyAsync(e => e.NumeroEmpleado == request.NumeroEmpleado
                            && e.PinRespaldo == request.PinRespaldo
                            && e.Estado == "Activo");

            if (parExiste)
                return BadRequest(new { mensaje = "El par (Número de Empleado + PIN) ya existe en AppCheck.", tipo = "par_duplicado" });
        }

        var existe = await _db.Empleados
            .AnyAsync(e => e.CuentaId == cuentaId && e.NumeroEmpleado == request.NumeroEmpleado);

        if (existe)
            return BadRequest(new { mensaje = $"Ya existe un empleado con el número {request.NumeroEmpleado}." });

        string? faceEmbeddingStr = null;
        if (request.FotosBase64 != null && request.FotosBase64.Count > 0)
        {
            var embedding = _facialService.GenerarEmbeddingPromediado(request.FotosBase64);
            if (embedding.Length > 0)
            {
                faceEmbeddingStr = string.Join(",", embedding);
            }
            else
            {
                return BadRequest(new { mensaje = "No se pudo detectar el rostro en ninguna de las fotos enviadas." });
            }
        }

        var metodosConRostro = new[] { "QR+Rostro", "ID+Rostro", "Rostro" };
        if (metodosConRostro.Contains(request.MetodoLecturaPreferido) && string.IsNullOrEmpty(faceEmbeddingStr))
            return BadRequest(new { mensaje = $"El método {request.MetodoLecturaPreferido} requiere al menos una foto." });

        var nuevoEmpleado = new Empleado
        {
            CuentaId = cuentaId,
            NumeroEmpleado = request.NumeroEmpleado,
            NombreCompleto = request.NombreCompleto,
            PinRespaldo = request.PinRespaldo,
            MetodoLecturaPreferido = request.MetodoLecturaPreferido,
            FaceTemplateHash = faceEmbeddingStr,
            Estado = "Activo",
            SucursalId = request.SucursalId,
            AreaId = request.AreaId,
            PuestoId = request.PuestoId,
            SexoId = request.SexoId,
            CURP = request.CURP
        };

        try
        {
            _db.Empleados.Add(nuevoEmpleado);
            await _db.SaveChangesAsync();

            if (request.TurnoId.HasValue)
            {
                _db.EmpleadoTurnos.Add(new EmpleadoTurno
                {
                    EmpleadoTurnoId = Guid.NewGuid(),
                    EmpleadoId = nuevoEmpleado.EmpleadoId,
                    TurnoId = request.TurnoId.Value,
                    FechaInicio = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR ALTA EMPLEADO] {ex.Message}");
            return StatusCode(500, new { mensaje = "No se pudo guardar el empleado. Verifica la Sucursal y Turno." });
        }

        // 👇 GENERAR ACUSE LEGAL 👇
        var acuse = $@"
	ACUSE DE ACUERDO DE REGISTRO ELECTRÓNICO DE JORNADA
	---------------------------------------------------
	Empleado: {nuevoEmpleado.NombreCompleto}
	Número de Empleado: {nuevoEmpleado.NumeroEmpleado}
	Método de lectura preferido: {nuevoEmpleado.MetodoLecturaPreferido}
	Fecha de alta: {DateTimeOffset.UtcNow:dd/MM/yyyy HH:mm:ss} UTC

	El empleado acepta que su jornada laboral será registrada mediante el sistema AppCheck,
	conforme al artículo 132, fracción XXXIV de la Ley Federal del Trabajo.
	";

        var acuerdo = new AcuerdoFirmado
        {
            EmpleadoId = nuevoEmpleado.EmpleadoId,
            DocumentoUrl = $"acuerdo_{nuevoEmpleado.EmpleadoId}.txt",
            FechaFirma = DateTimeOffset.UtcNow
        };
        _db.AcuerdosFirmados.Add(acuerdo);
        await _db.SaveChangesAsync();
        // 👆 FIN DEL ACUSE 👆

        return Ok(new
        {
            mensaje = "Empleado dado de alta correctamente.",
            empleadoId = nuevoEmpleado.EmpleadoId,
            numeroEmpleado = nuevoEmpleado.NumeroEmpleado,
            nombre = nuevoEmpleado.NombreCompleto,
            metodoLectura = nuevoEmpleado.MetodoLecturaPreferido,
            tieneRostro = !string.IsNullOrEmpty(nuevoEmpleado.FaceTemplateHash),
            acuseContenido = acuse,
            acuerdoId = acuerdo.AcuerdoId
        });
    }

        [HttpGet]
    public async Task<IActionResult> ListarEmpleados()
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

        var cuentaId = Guid.Parse(cuentaIdClaim);
        var rol = User.FindFirst("Rol")?.Value;

        IQueryable<Empleado> query = _db.Empleados.Include(e => e.Cuenta);

        if (rol != "SuperAdmin") query = query.Where(e => e.CuentaId == cuentaId);

        // 1. Traer los datos base de los empleados
        var empleadosBase = await query
            .Select(e => new
            {
                e.EmpleadoId,
                e.NumeroEmpleado,
                e.NombreCompleto,
                e.MetodoLecturaPreferido,
                e.Estado,
                Empresa = e.Cuenta.NombreComercial,
                CuentaId = e.CuentaId,
                TieneRostro = e.FaceTemplateHash != null,
                AreaId = e.AreaId,
                Area = e.Area != null ? e.Area.Nombre : null,
                PuestoId = e.PuestoId,
                Puesto = e.Puesto != null ? e.Puesto.Nombre : null,
                SexoId = e.SexoId,
                Sexo = e.Sexo != null ? e.Sexo.Nombre : null,
                SucursalId = e.SucursalId,
                Sucursal = e.Sucursal != null ? e.Sucursal.Nombre : null,
                e.CURP // 👈 NUEVO: Agregar CURP
            })
            .ToListAsync();

        // 2. Traer los turnos activos de esos empleados (consulta separada para evitar errores de LINQ)
        var empleadosIds = empleadosBase.Select(e => e.EmpleadoId).ToList();
        var turnosDict = await _db.EmpleadoTurnos
            .Include(et => et.Turno)
            .Where(et => empleadosIds.Contains(et.EmpleadoId) && et.FechaFin == null)
            .ToDictionaryAsync(
                et => et.EmpleadoId,
                et => new { et.TurnoId, TurnoNombre = et.Turno != null ? et.Turno.Nombre : null }
            );

        // 3. Combinar los datos (asignar turno si existe)
        var empleados = empleadosBase.Select(e => new
        {
            e.EmpleadoId,
            e.NumeroEmpleado,
            e.NombreCompleto,
            e.MetodoLecturaPreferido,
            e.Estado,
            e.Empresa,
            e.CuentaId,
            e.TieneRostro,
            e.AreaId,
            e.Area,
            e.PuestoId,
            e.Puesto,
            e.SexoId,
            e.Sexo,
            e.SucursalId,
            e.Sucursal,
            e.CURP, // 👈 NUEVO: Agregar CURP
            TurnoId = turnosDict.ContainsKey(e.EmpleadoId) ? turnosDict[e.EmpleadoId].TurnoId : (Guid?)null,
            TurnoNombre = turnosDict.ContainsKey(e.EmpleadoId) ? turnosDict[e.EmpleadoId].TurnoNombre : null
        }).ToList();

        return Ok(empleados);
    }

    [HttpGet("metodo-lectura/{numeroEmpleado}")]
    [AllowAnonymous]
    public async Task<IActionResult> ObtenerMetodoLectura(string numeroEmpleado, [FromQuery] string tokenKiosko)
    {
        var tokenHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(tokenKiosko)));
        
        var puntoLectura = await _db.PuntosLectura
            .FirstOrDefaultAsync(p => p.TokenHash == tokenHash && p.EstadoLicencia != "Suspendido");

        if (puntoLectura == null) return Unauthorized(new { mensaje = "Kiosko no autorizado." });

        var empleado = await _db.Empleados
            .FirstOrDefaultAsync(e => e.NumeroEmpleado == numeroEmpleado && e.CuentaId == puntoLectura.CuentaId);

        if (empleado == null) return NotFound(new { mensaje = "Empleado no encontrado." });

        return Ok(new
        {
            numeroEmpleado = empleado.NumeroEmpleado,
            nombre = empleado.NombreCompleto,
            metodoLectura = empleado.MetodoLecturaPreferido
        });
    }

    public class ValidarPinRequest
    {
        public string NumeroEmpleado { get; set; } = string.Empty;
        public string Pin { get; set; } = string.Empty;
    }

    [HttpPost("validar-pin")]
    [AllowAnonymous]
    public async Task<IActionResult> ValidarPin([FromBody] ValidarPinRequest request)
    {
        var empleado = await _db.Empleados
            .Include(e => e.Cuenta)
            .FirstOrDefaultAsync(e => e.NumeroEmpleado == request.NumeroEmpleado 
                                  && e.PinRespaldo == request.Pin 
                                  && e.Estado == "Activo");

        if (empleado == null) return Unauthorized(new { mensaje = "ID o PIN incorrecto." });

        return Ok(new
        {
            numeroEmpleado = empleado.NumeroEmpleado,
            nombre = empleado.NombreCompleto,
            metodoLectura = empleado.MetodoLecturaPreferido,
            empresa = empleado.Cuenta.NombreComercial
        });
    }

    public class EditarEmpleadoRequest
    {
        public string NumeroEmpleado { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string PinRespaldo { get; set; } = string.Empty;
        public string MetodoLecturaPreferido { get; set; } = "QR";
        public string Estado { get; set; } = "Activo";
        public List<string> FotosBase64 { get; set; } = new List<string>();
        public Guid? SucursalId { get; set; }
        public Guid? TurnoId { get; set; }
        public Guid? AreaId { get; set; }
        public Guid? PuestoId { get; set; }
        public Guid? SexoId { get; set; }
        public string? CURP { get; set; }
    }

    [HttpPut("{empleadoId}")]
    public async Task<IActionResult> EditarEmpleado(Guid empleadoId, [FromBody] EditarEmpleadoRequest request)
    {
        var rol = User.FindFirst("Rol")?.Value;
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

        var cuentaId = Guid.Parse(cuentaIdClaim);
        
        // 👇 SuperAdmin y Vendedor pueden editar empleados de cualquier cuenta 👇
        Empleado? empleado;
        if (rol == "SuperAdmin" || rol == "Vendedor")
        {
            empleado = await _db.Empleados.FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId);
        }
        else
        {
            empleado = await _db.Empleados.FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId && e.CuentaId == cuentaId);
        }

        if (empleado == null) return NotFound(new { mensaje = "Empleado no encontrado en tu cuenta." });

        if (!MetodosValidos.Contains(request.MetodoLecturaPreferido))
            return BadRequest(new { mensaje = "Método de lectura inválido." });

        // 👇 VALIDACIÓN DE LÍMITE AL CAMBIAR DE SUCURSAL 👇
        if (empleado.SucursalId != request.SucursalId)
        {
            var suscripcionDestino = await _db.Suscripciones
                .FirstOrDefaultAsync(s => s.CuentaId == empleado.CuentaId 
                                       && s.SucursalId == request.SucursalId
                                       && s.Estado == "Activa");

            if (suscripcionDestino == null)
            {
                suscripcionDestino = await _db.Suscripciones
                    .FirstOrDefaultAsync(s => s.CuentaId == empleado.CuentaId 
                                           && s.SucursalId == null 
                                           && s.Estado == "Activa");
            }

            if (suscripcionDestino != null && suscripcionDestino.LimiteEmpleados > 0)
            {
                var empleadosEnDestino = await _db.Empleados.CountAsync(e => 
                    e.CuentaId == empleado.CuentaId && 
                    e.SucursalId == request.SucursalId && 
                    e.Estado == "Activo" &&
                    e.EmpleadoId != empleadoId);

                if (empleadosEnDestino >= suscripcionDestino.LimiteEmpleados)
                    return BadRequest(new { mensaje = $"La sucursal destino ya alcanzó el límite de {suscripcionDestino.LimiteEmpleados} empleados." });
            }
        }
        // 👆 FIN DE LA VALIDACIÓN 👆

        if (!string.IsNullOrWhiteSpace(request.PinRespaldo))
        {
            var parExiste = await _db.Empleados
                .AnyAsync(e => e.NumeroEmpleado == request.NumeroEmpleado
                            && e.PinRespaldo == request.PinRespaldo
                            && e.EmpleadoId != empleadoId
                            && e.Estado == "Activo");

            if (parExiste)
                return BadRequest(new { mensaje = "El par (Número de Empleado + PIN) ya existe en AppCheck.", tipo = "par_duplicado" });
        }

        try
        {
            empleado.NumeroEmpleado = request.NumeroEmpleado;
            empleado.NombreCompleto = request.NombreCompleto;
            empleado.PinRespaldo = request.PinRespaldo;
            empleado.MetodoLecturaPreferido = request.MetodoLecturaPreferido;
            empleado.Estado = request.Estado;
            empleado.SucursalId = request.SucursalId;
            empleado.AreaId = request.AreaId;
            empleado.PuestoId = request.PuestoId;
            empleado.SexoId = request.SexoId;
            empleado.CURP = request.CURP;

            if (request.FotosBase64 != null && request.FotosBase64.Count > 0)
            {
                var embedding = _facialService.GenerarEmbeddingPromediado(request.FotosBase64);
                if (embedding.Length > 0)
                {
                    empleado.FaceTemplateHash = string.Join(",", embedding);
                }
                else
                {
                    return BadRequest(new { mensaje = "No se pudo detectar el rostro en las fotos enviadas." });
                }
            }

            await _db.SaveChangesAsync();

            if (request.TurnoId.HasValue)
            {
                var asignacionActiva = await _db.EmpleadoTurnos
                    .FirstOrDefaultAsync(et => et.EmpleadoId == empleadoId && et.FechaFin == null);

                if (asignacionActiva != null) asignacionActiva.FechaFin = DateTime.UtcNow.AddDays(-1);

                _db.EmpleadoTurnos.Add(new EmpleadoTurno
                {
                    EmpleadoTurnoId = Guid.NewGuid(),
                    EmpleadoId = empleadoId,
                    TurnoId = request.TurnoId.Value,
                    FechaInicio = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR EDITAR EMPLEADO] {ex.Message}");
            if (ex.InnerException != null) Console.WriteLine($"[INNER] {ex.InnerException.Message}");
            return StatusCode(500, new { mensaje = "No se pudo actualizar el empleado. Verifica los datos." });
        }

        return Ok(new
        {
            mensaje = "Empleado actualizado correctamente.",
            empleadoId,
            tieneRostro = !string.IsNullOrEmpty(empleado.FaceTemplateHash)
        });
    }

    [HttpDelete("{empleadoId}")]
    public async Task<IActionResult> EliminarEmpleado(Guid empleadoId)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

        var cuentaId = Guid.Parse(cuentaIdClaim);
        var empleado = await _db.Empleados.FirstOrDefaultAsync(e => e.EmpleadoId == empleadoId && e.CuentaId == cuentaId);

        if (empleado == null) return NotFound(new { mensaje = "Empleado no encontrado." });

        var tieneChecadas = await _db.RegistrosJornada.AnyAsync(r => r.EmpleadoId == empleadoId);
        if (tieneChecadas) return BadRequest(new { mensaje = "No se puede eliminar: tiene checadas registradas." });

        // 👇 ELIMINAR DEPENDENCIAS PRIMERO (la causa del error 500) 👇
        var turnosAsignados = await _db.EmpleadoTurnos
            .Where(et => et.EmpleadoId == empleadoId)
            .ToListAsync();
        _db.EmpleadoTurnos.RemoveRange(turnosAsignados);

        var acuerdos = await _db.AcuerdosFirmados
            .Where(a => a.EmpleadoId == empleadoId)
            .ToListAsync();
        _db.AcuerdosFirmados.RemoveRange(acuerdos);
        // 👆 FIN DE LO NUEVO 👆

        _db.Empleados.Remove(empleado);
        await _db.SaveChangesAsync();

        return Ok(new { mensaje = "Empleado eliminado correctamente." });
    }
}
