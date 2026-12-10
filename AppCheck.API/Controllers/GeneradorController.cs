using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GeneradorController : ControllerBase
    {
        private readonly AppCheckDbContext _db;
        public GeneradorController(AppCheckDbContext db) => _db = db;

        public class GenerarRequest
        {
            public DateTime FechaInicio { get; set; }
            public DateTime FechaFin { get; set; }
            public Guid? CuentaId { get; set; }
            public Guid? SucursalId { get; set; }
            public List<Guid> EmpleadoIds { get; set; } = new();
            public bool GenerarRetardos { get; set; } = false; // Si true, algunos llegan 5-15 min tarde
            public bool GenerarFaltas { get; set; } = false;   // Si true, algunos no checan (solo se crean si no hay vacación/justificada)
        }

        [HttpPost("generar-checadas")]
        public async Task<IActionResult> GenerarChecadas([FromBody] GenerarRequest request)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaId = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            // Validar fechas
            if (request.FechaFin < request.FechaInicio)
                return BadRequest(new { mensaje = "La fecha fin no puede ser menor a la fecha inicio." });

            // Cargar empleados (filtrando por cuenta y sucursal)
            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId);
            else if (request.CuentaId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.CuentaId == request.CuentaId.Value);
            if (request.SucursalId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.SucursalId == request.SucursalId.Value);
            if (request.EmpleadoIds != null && request.EmpleadoIds.Any())
                queryEmpleados = queryEmpleados.Where(e => request.EmpleadoIds.Contains(e.EmpleadoId));

            var empleados = await queryEmpleados.ToListAsync();
            if (!empleados.Any())
                return BadRequest(new { mensaje = "No se encontraron empleados con los filtros seleccionados." });

            var empleadosIds = empleados.Select(e => e.EmpleadoId).ToList();

            // Cargar catálogos de apoyo
            var turnosAsignados = await _db.EmpleadoTurnos
                .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                .Where(et => empleadosIds.Contains(et.EmpleadoId) && et.FechaFin == null)
                .ToDictionaryAsync(et => et.EmpleadoId, et => et);

            var vacaciones = await _db.Vacaciones
                .Where(v => empleadosIds.Contains(v.EmpleadoId) && v.Estatus == "Aprobado"
                         && v.FechaInicio.Date <= request.FechaFin.Date
                         && v.FechaFin.Date >= request.FechaInicio.Date)
                .ToListAsync();

            var incidencias = await _db.Incidencias
                .Where(i => empleadosIds.Contains(i.EmpleadoId)
                         && i.Fecha.Date >= request.FechaInicio.Date
                         && i.Fecha.Date <= request.FechaFin.Date)
                .ToListAsync();

            var diasFeriados = await _db.DiasFeriados
                .Where(d => d.Activo && d.Fecha.Date >= request.FechaInicio.Date && d.Fecha.Date <= request.FechaFin.Date)
                .Select(d => d.Fecha.Date)
                .ToListAsync();

            // Limpiar checadas existentes en el rango (para no duplicar)
            var existentes = await _db.RegistrosJornada
                .Where(r => empleadosIds.Contains(r.EmpleadoId)
                         && r.TimestampServidor.Date >= request.FechaInicio.Date
                         && r.TimestampServidor.Date <= request.FechaFin.Date
                         && r.MetodoUsado == "Simulacion")
                .ToListAsync();
            if (existentes.Any()) _db.RegistrosJornada.RemoveRange(existentes);

            int totalRegistrosCreados = 0;
            int totalDiasOmitidos = 0;
            var random = new Random();
            var nuevosRegistros = new List<RegistroJornada>();

            // Iterar por cada empleado y cada día
            foreach (var emp in empleados)
            {
                // Si no tiene turno, se omite
                if (!turnosAsignados.ContainsKey(emp.EmpleadoId)) continue;
                var turno = turnosAsignados[emp.EmpleadoId].Turno;
                if (turno == null || turno.Detalles == null || !turno.Detalles.Any()) continue;

                for (var dia = request.FechaInicio.Date; dia <= request.FechaFin.Date; dia = dia.AddDays(1))
                {
                    // 1. Si es día feriado, se omite
                    if (diasFeriados.Contains(dia))
                    {
                        totalDiasOmitidos++;
                        continue;
                    }

                    // 2. Si está en vacaciones aprobadas, se omite
                    var enVacaciones = vacaciones.Any(v =>
                        v.EmpleadoId == emp.EmpleadoId &&
                        v.FechaInicio.Date <= dia &&
                        v.FechaFin.Date >= dia);
                    if (enVacaciones)
                    {
                        totalDiasOmitidos++;
                        continue;
                    }

                    // 3. Si tiene una incidencia justificada (permiso, falta justificada, etc.), se omite
                    var tieneIncidencia = incidencias.Any(i =>
                        i.EmpleadoId == emp.EmpleadoId &&
                        i.Fecha.Date == dia &&
                        i.FaltaJustificadaId.HasValue);
                    if (tieneIncidencia)
                    {
                        totalDiasOmitidos++;
                        continue;
                    }

                    // 4. Ver si es día laborable (AQUÍ FALTABA ESTO)
                    int diaSemana = (int)dia.DayOfWeek;
                    if (diaSemana == 0) diaSemana = 7;
                    var regla = turno.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);

                    if (regla == null || !regla.EsLaborable)
                    {
                        totalDiasOmitidos++;
                        continue;
                    }

                    // 5. Si el cliente pidió "Generar Faltas", con un 10% de probabilidad no se crea checada
                    if (request.GenerarFaltas && random.Next(0, 100) < 10)
                    {
                        totalDiasOmitidos++;
                        continue;
                    }

                    // 👇 6. GENERAR CHECADAS 👇
                    var toleranciaMin = regla.ToleranciaMin;
                    var horaEntradaTurno = dia.Add(regla.HoraEntrada);
                    var desfaseEntrada = 0;

                    // Si se piden retardos, el 15% de las veces se pasa de la tolerancia
                    if (request.GenerarRetardos && random.Next(0, 100) < 15)
                    {
                        desfaseEntrada = random.Next(toleranciaMin + 1, toleranciaMin + 20); // Retardo
                    }
                    else
                    {
                        desfaseEntrada = random.Next(0, Math.Max(1, toleranciaMin)); // Puntual
                    }

                    var horaEntrada = horaEntradaTurno.AddMinutes(desfaseEntrada);

                    // Hash de Entrada 1
                    var hashEntrada = Convert.ToHexString(SHA256.HashData(
                        Encoding.UTF8.GetBytes($"{emp.EmpleadoId}|Entrada|{new DateTimeOffset(horaEntrada, TimeSpan.Zero).ToUnixTimeSeconds()}|SIMULACION")
                    ));

                    nuevosRegistros.Add(new RegistroJornada
                    {
                        RegistroId = Guid.NewGuid(),
                        EmpleadoId = emp.EmpleadoId,
                        PuntoLecturaId = null,
                        TipoChecada = "Entrada",
                        TimestampServidor = new DateTimeOffset(horaEntrada, TimeSpan.Zero),
                        TimestampLocal = new DateTimeOffset(horaEntrada, TimeSpan.Zero),
                        MetodoUsado = "Simulacion",
                        HashRegistro = hashEntrada,
                        EsOffline = false,
                        Latitud = null,
                        Longitud = null
                    });
                    totalRegistrosCreados++;

                    // 7. Generar Salida 1 (si el turno tiene 4 checadas) o Salida Final (si tiene 2)
                    if (regla.HoraRegreso.HasValue)
                    {
                        // Turno de 4 checadas: Salida 1 (comida)
                        var horaSalida1 = dia.Add(regla.HoraComida ?? regla.HoraSalida).AddMinutes(random.Next(-5, 6));
                        var hashSalida1 = Convert.ToHexString(SHA256.HashData(
                            Encoding.UTF8.GetBytes($"{emp.EmpleadoId}|Salida|{new DateTimeOffset(horaSalida1, TimeSpan.Zero).ToUnixTimeSeconds()}|SIMULACION")
                        ));
                        nuevosRegistros.Add(new RegistroJornada
                        {
                            RegistroId = Guid.NewGuid(),
                            EmpleadoId = emp.EmpleadoId,
                            PuntoLecturaId = null,
                            TipoChecada = "Salida",
                            TimestampServidor = new DateTimeOffset(horaSalida1, TimeSpan.Zero),
                            TimestampLocal = new DateTimeOffset(horaSalida1, TimeSpan.Zero),
                            MetodoUsado = "Simulacion",
                            HashRegistro = hashSalida1,
                            EsOffline = false,
                            Latitud = null,
                            Longitud = null
                        });
                        totalRegistrosCreados++;

                        // Entrada 2 (regreso de comida)
                        var desfaseEntrada2 = random.Next(0, Math.Max(1, toleranciaMin));
                        var horaEntrada2 = dia.Add(regla.HoraRegreso.Value).AddMinutes(desfaseEntrada2);
                        var hashEntrada2 = Convert.ToHexString(SHA256.HashData(
                            Encoding.UTF8.GetBytes($"{emp.EmpleadoId}|Entrada|{new DateTimeOffset(horaEntrada2, TimeSpan.Zero).ToUnixTimeSeconds()}|SIMULACION")
                        ));
                        nuevosRegistros.Add(new RegistroJornada
                        {
                            RegistroId = Guid.NewGuid(),
                            EmpleadoId = emp.EmpleadoId,
                            PuntoLecturaId = null,
                            TipoChecada = "Entrada",
                            TimestampServidor = new DateTimeOffset(horaEntrada2, TimeSpan.Zero),
                            TimestampLocal = new DateTimeOffset(horaEntrada2, TimeSpan.Zero),
                            MetodoUsado = "Simulacion",
                            HashRegistro = hashEntrada2,
                            EsOffline = false,
                            Latitud = null,
                            Longitud = null
                        });
                        totalRegistrosCreados++;
                    }

                    // 8. Salida Final
                    var horaSalidaFinal = dia.Add(regla.HoraSalida).AddMinutes(random.Next(-5, 6));
                    // Si hubo retardo en la entrada, se compensa en la salida
                    if (desfaseEntrada > toleranciaMin)
                    {
                        horaSalidaFinal = horaSalidaFinal.AddMinutes(desfaseEntrada);
                    }

                    var hashSalidaFinal = Convert.ToHexString(SHA256.HashData(
                        Encoding.UTF8.GetBytes($"{emp.EmpleadoId}|Salida|{new DateTimeOffset(horaSalidaFinal, TimeSpan.Zero).ToUnixTimeSeconds()}|SIMULACION")
                    ));

                    nuevosRegistros.Add(new RegistroJornada
                    {
                        RegistroId = Guid.NewGuid(),
                        EmpleadoId = emp.EmpleadoId,
                        PuntoLecturaId = null,
                        TipoChecada = "Salida",
                        TimestampServidor = new DateTimeOffset(horaSalidaFinal, TimeSpan.Zero),
                        TimestampLocal = new DateTimeOffset(horaSalidaFinal, TimeSpan.Zero),
                        MetodoUsado = "Simulacion",
                        HashRegistro = hashSalidaFinal,
                        EsOffline = false,
                        Latitud = null,
                        Longitud = null
                    });
                    totalRegistrosCreados++;
                }
            }

            if (nuevosRegistros.Any())
            {
                _db.RegistrosJornada.AddRange(nuevosRegistros);
                await _db.SaveChangesAsync();
            }

            return Ok(new
            {
                mensaje = "Generación completada.",
                totalEmpleados = empleados.Count,
                totalRegistrosCreados,
                totalDiasOmitidos,
                fechaInicio = request.FechaInicio.ToString("yyyy-MM-dd"),
                fechaFin = request.FechaFin.ToString("yyyy-MM-dd")
            });
        }
    }
}
