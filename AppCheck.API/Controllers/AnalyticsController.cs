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
    public class AnalyticsController : ControllerBase
    {
        private readonly AppCheckDbContext _db;
        public AnalyticsController(AppCheckDbContext db) => _db = db;

        // =====================================================
        // 1. DASHBOARD
        // =====================================================
        [HttpGet("dashboard")]
        public async Task<IActionResult> ObtenerDashboard(
            [FromQuery] DateTime? fechaInicio = null,
            [FromQuery] DateTime? fechaFin = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaId = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            var inicio = (fechaInicio ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)).Date;
            var fin = (fechaFin ?? DateTime.UtcNow).Date;

            var queryChecadas = _db.RegistrosJornada
                .Include(r => r.Empleado)
                .Where(r => r.TimestampServidor.Date >= inicio && r.TimestampServidor.Date <= fin);

            if (rol != "SuperAdmin") queryChecadas = queryChecadas.Where(r => r.Empleado.CuentaId == cuentaId);
            var checadasList = await queryChecadas.ToListAsync();

            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId);
            var totalEmpleados = await queryEmpleados.CountAsync();

            var entradas = checadasList.Where(r => r.TipoChecada == "Entrada").ToList();
            int puntuales = 0;
            int retardos = 0;
            var empleadosIds = entradas.Select(e => e.EmpleadoId).Distinct().ToList();
            var turnosAsignados = await _db.EmpleadoTurnos
                .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                .Where(et => empleadosIds.Contains(et.EmpleadoId))
                .ToListAsync();

            foreach (var checada in entradas)
            {
                int diaSemana = (int)checada.TimestampServidor.DayOfWeek;
                if (diaSemana == 0) diaSemana = 7;
                var turno = turnosAsignados.FirstOrDefault(t => t.EmpleadoId == checada.EmpleadoId 
                    && t.FechaInicio <= checada.TimestampServidor.Date 
                    && (t.FechaFin == null || t.FechaFin >= checada.TimestampServidor.Date));
                if (turno != null)
                {
                    var regla = turno.Turno?.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);
                    if (regla != null && regla.EsLaborable)
                    {
                        var horaEsperada = checada.TimestampServidor.Date.Add(regla.HoraEntrada);
                        var tolerancia = TimeSpan.FromMinutes(regla.ToleranciaMin);
                        if (checada.TimestampServidor <= horaEsperada + tolerancia) puntuales++;
                        else retardos++;
                    }
                }
            }

            var porcentajePuntuales = entradas.Count > 0 ? (puntuales * 100 / entradas.Count) : 0;
            var porcentajeRetardos = entradas.Count > 0 ? (retardos * 100 / entradas.Count) : 0;
            var empleadosConChecada = checadasList.Select(r => r.EmpleadoId).Distinct().Count();
            var ausencias = totalEmpleados - empleadosConChecada;
            if (ausencias < 0) ausencias = 0;

            var checadasPorDia = checadasList
                .GroupBy(r => r.TimestampServidor.Date)
                .Select(g => new { fecha = g.Key.ToString("yyyy-MM-dd"), total = g.Count() })
                .OrderBy(x => x.fecha).ToList();

            var metodosUsados = checadasList
                .GroupBy(r => r.MetodoUsado ?? "Manual")
                .Select(g => new { metodo = g.Key, total = g.Count() }).ToList();

            // 👇 Calcular KPIs adicionales de vacaciones y faltas justificadas 👇
            var hoy = DateTime.UtcNow.Date;
            var empleadosEnVacacionesHoy = await _db.Vacaciones
                .Where(v => v.Estatus == "Aprobado" && v.FechaInicio.Date <= hoy && v.FechaFin.Date >= hoy)
                .Where(v => rol != "SuperAdmin" ? v.Empleado.CuentaId == cuentaId : true)
                .Select(v => v.EmpleadoId)
                .Distinct()
                .CountAsync();

            var empleadosConFaltaJustificadaHoy = await _db.Incidencias
                .Where(i => i.Fecha.Date == hoy && i.FaltaJustificadaId != null)
                .Where(i => rol != "SuperAdmin" ? i.Empleado.CuentaId == cuentaId : true)
                .Select(i => i.EmpleadoId)
                .Distinct()
                .CountAsync();

            return Ok(new
            {
                periodo = new { inicio = inicio.ToString("yyyy-MM-dd"), fin = fin.ToString("yyyy-MM-dd") },
                kpis = new
                {
                    totalChecadas = checadasList.Count,
                    totalEmpleados,
                    porcentajePuntuales,
                    porcentajeRetardos,
                    horasExtra = 0,
                    ausencias,
                    totalSucursales = await _db.Sucursales.CountAsync(s => s.Activa),
                    totalKioskos = await _db.PuntosLectura.CountAsync(p => p.EstadoLicencia == "Activa"),
                    vacacionesHoy = empleadosEnVacacionesHoy,
                    faltasJustificadasHoy = empleadosConFaltaJustificadaHoy
                },
                graficos = new { checadasPorDia, metodosUsados }
            });
        }

        // =====================================================
        // 2. ASISTENCIA POR PERIODO (con Geofence Auditor)
        // =====================================================
        [HttpGet("asistencia")]
        public async Task<IActionResult> AsistenciaPorPeriodo(
            [FromQuery] DateTime? fechaInicio = null,
            [FromQuery] DateTime? fechaFin = null,
            [FromQuery] Guid? cuentaId = null,
            [FromQuery] Guid? sucursalId = null,
            [FromQuery] Guid? empleadoId = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();

            var cuentaIdToken = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            var inicio = (fechaInicio ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)).Date;
            var fin = (fechaFin ?? DateTime.UtcNow).Date;

            if (fin < inicio) return BadRequest(new { mensaje = "La fecha fin no puede ser menor a la fecha inicio." });

            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaIdToken);
            else if (cuentaId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId.Value);
            if (sucursalId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.SucursalId == sucursalId.Value);
            if (empleadoId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.EmpleadoId == empleadoId.Value);

            var empleados = await queryEmpleados.ToListAsync();
            var resultado = new List<object>();

            for (var dia = inicio; dia <= fin; dia = dia.AddDays(1))
            {
                int diaSemana = (int)dia.DayOfWeek;
                if (diaSemana == 0) diaSemana = 7;

                foreach (var emp in empleados)
                {
                    var turnoAsignado = await _db.EmpleadoTurnos
                        .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                        .FirstOrDefaultAsync(et => et.EmpleadoId == emp.EmpleadoId 
                                                && et.FechaInicio <= dia 
                                                && (et.FechaFin == null || et.FechaFin >= dia));

                    string estatus = "Sin Turno";
                    string? horaEntradaTurno = null;
                    string? horaEntradaReal = null;
                    int minutosRetardo = 0;
                    bool fueraDeRango = false; // 👈 NUEVO

                    if (turnoAsignado != null && turnoAsignado.Turno != null)
                    {
                        var reglaDia = turnoAsignado.Turno.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);
                        if (reglaDia != null && reglaDia.EsLaborable)
                        {
                            horaEntradaTurno = reglaDia.HoraEntrada.ToString(@"hh\:mm");
                            var checada = await _db.RegistrosJornada
                                .Where(r => r.EmpleadoId == emp.EmpleadoId && r.TipoChecada == "Entrada" && r.TimestampServidor.Date == dia)
                                .OrderBy(r => r.TimestampServidor).FirstOrDefaultAsync();

				if (checada == null)
				{
				    // 👇 Verificar si es vacación, falta justificada o falta injustificada 👇
				    var esVacacion = await _db.Vacaciones.AnyAsync(v =>
				        v.EmpleadoId == emp.EmpleadoId &&
				        v.Estatus == "Aprobado" &&
				        v.FechaInicio.Date <= dia && v.FechaFin.Date >= dia);

				    if (esVacacion)
				    {
				        estatus = "Vacaciones";
			    }
			    else
				    {
				        var incidenciaJustificada = await _db.Incidencias
				            .Include(i => i.FaltaJustificada)
				            .FirstOrDefaultAsync(i => i.EmpleadoId == emp.EmpleadoId && i.Fecha.Date == dia && i.FaltaJustificadaId != null);
				
				        if (incidenciaJustificada != null)
				        {
				            estatus = "Falta Justificada";
				        }
				        else
			        {
				            estatus = "Falta";
				        }
				    }
				}
				else
				{
				    horaEntradaReal = checada.TimestampServidor.ToString("HH:mm");
				    var horaEsperada = dia.Add(reglaDia.HoraEntrada);
				    var tolerancia = TimeSpan.FromMinutes(reglaDia.ToleranciaMin);
				    if (checada.TimestampServidor <= horaEsperada + tolerancia) estatus = "Puntual";
				    else { estatus = "Retardo"; minutosRetardo = (int)(checada.TimestampServidor - horaEsperada).TotalMinutes; }

				    // 👇 GEOFENCE AUDITOR 👇
				    if (emp.SucursalId.HasValue && checada.Latitud.HasValue && checada.Longitud.HasValue)
                                    {
                                    var sucursal = await _db.Sucursales.FindAsync(emp.SucursalId.Value);
                                    if (sucursal?.Latitud.HasValue == true && sucursal?.Longitud.HasValue == true)
                                    {
					var distancia = CalcularDistanciaMetros(
					    (double)checada.Latitud.Value, (double)checada.Longitud.Value,
					    (double)sucursal.Latitud.Value, (double)sucursal.Longitud.Value
					);
                                        fueraDeRango = distancia > sucursal.RadioMetros;
                                    }
                                }
                                // 👆 FIN DEL GEOFENCE AUDITOR 👆
                            }
                        }
                        else if (reglaDia != null && !reglaDia.EsLaborable) estatus = "Día Descanso";
                    }

                    if (estatus != "Día Descanso" && estatus != "Sin Turno")
                    {
                        resultado.Add(new
                        {
                            fecha = dia.ToString("yyyy-MM-dd"),
                            diaSemana,
                            empleadoId = emp.EmpleadoId,
                            numeroEmpleado = emp.NumeroEmpleado,
                            nombreCompleto = emp.NombreCompleto,
                            sucursalId = emp.SucursalId,
                            turnoNombre = turnoAsignado?.Turno?.Nombre ?? "Ninguno",
                            horaEntradaTurno,
                            horaEntradaReal,
                            estatus,
                            minutosRetardo,
                            fueraDeRango // 👈 NUEVO CAMPO
                        });
                    }
                }
            }

            return Ok(new
            {
                fechaInicio = inicio.ToString("yyyy-MM-dd"),
                fechaFin = fin.ToString("yyyy-MM-dd"),
                resumen = new
                {
                    totalRegistros = resultado.Count,
                    puntuales = resultado.Count(r => ((dynamic)r).estatus == "Puntual"),
                    retardos = resultado.Count(r => ((dynamic)r).estatus == "Retardo"),
                    faltas = resultado.Count(r => ((dynamic)r).estatus == "Falta"),
                    faltasJustificadas = resultado.Count(r => ((dynamic)r).estatus == "Falta Justificada"),
                    vacaciones = resultado.Count(r => ((dynamic)r).estatus == "Vacaciones"),
                },
                detalle = resultado
            });
        }

        // =====================================================
        // 3. HORAS EXTRA
        // =====================================================
        [HttpGet("horas-extra")]
        public async Task<IActionResult> ReporteHorasExtra(
            [FromQuery] DateTime? fechaInicio = null, [FromQuery] DateTime? fechaFin = null,
            [FromQuery] Guid? cuentaId = null, [FromQuery] Guid? sucursalId = null, [FromQuery] Guid? empleadoId = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaIdToken = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            var inicio = (fechaInicio ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)).Date;
            var fin = (fechaFin ?? DateTime.UtcNow).Date;

            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaIdToken);
            else if (cuentaId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId.Value);
            if (sucursalId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.SucursalId == sucursalId.Value);
            if (empleadoId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.EmpleadoId == empleadoId.Value);

            var empleados = await queryEmpleados.ToListAsync();
            var resultado = new List<object>();

            for (var dia = inicio; dia <= fin; dia = dia.AddDays(1))
            {
                int diaSemana = (int)dia.DayOfWeek;
                if (diaSemana == 0) diaSemana = 7;

                foreach (var emp in empleados)
                {
                    var turnoAsignado = await _db.EmpleadoTurnos
                        .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                        .FirstOrDefaultAsync(et => et.EmpleadoId == emp.EmpleadoId && et.FechaInicio <= dia && (et.FechaFin == null || et.FechaFin >= dia));

                    if (turnoAsignado?.Turno != null)
                    {
                        var reglaDia = turnoAsignado.Turno.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);
                        if (reglaDia != null && reglaDia.EsLaborable)
                        {
                            var checadas = await _db.RegistrosJornada
                                .Where(r => r.EmpleadoId == emp.EmpleadoId && r.TimestampServidor.Date == dia)
                                .OrderBy(r => r.TimestampServidor).ToListAsync();
                            var entrada = checadas.FirstOrDefault(r => r.TipoChecada == "Entrada");
                            var salida = checadas.LastOrDefault(r => r.TipoChecada == "Salida");

                            double horasTrabajadas = 0;
                            double horasEsperadas = (reglaDia.HoraSalida - reglaDia.HoraEntrada).TotalHours;
                            double horasExtra = 0;

                            if (entrada != null && salida != null)
                            {
                                horasTrabajadas = (salida.TimestampServidor - entrada.TimestampServidor).TotalHours;
                                if (horasTrabajadas > horasEsperadas) horasExtra = horasTrabajadas - horasEsperadas;
                            }
                            if (entrada != null || salida != null)
                            {
                                resultado.Add(new {
                                    fecha = dia.ToString("yyyy-MM-dd"), empleadoId = emp.EmpleadoId,
                                    numeroEmpleado = emp.NumeroEmpleado, nombreCompleto = emp.NombreCompleto,
                                    turnoNombre = turnoAsignado.Turno.Nombre,
                                    horaEntrada = entrada?.TimestampServidor.ToString("HH:mm"),
                                    horaSalida = salida?.TimestampServidor.ToString("HH:mm"),
                                    horasTrabajadas = Math.Round(horasTrabajadas, 2),
                                    horasEsperadas = Math.Round(horasEsperadas, 2),
                                    horasExtra = Math.Round(horasExtra, 2)
                                });
                            }
                        }
                    }
                }
            }
            return Ok(new { fechaInicio = inicio.ToString("yyyy-MM-dd"), fechaFin = fin.ToString("yyyy-MM-dd"),
		resumen = new { 
		    totalRegistros = resultado.Count, 
		    totalHorasExtra = Math.Round((double)resultado.Sum(r => ((dynamic)r).horasExtra), 2)
		},
          });  // ← ✅ CORRECTO (cierra Ok y punto y coma)

	}

        // =====================================================
        // 4. RETARDOS
        // =====================================================
        [HttpGet("retardos")]
        public async Task<IActionResult> ReporteRetardos(
            [FromQuery] DateTime? fechaInicio = null, [FromQuery] DateTime? fechaFin = null,
            [FromQuery] Guid? cuentaId = null, [FromQuery] Guid? sucursalId = null, [FromQuery] Guid? empleadoId = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaIdToken = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            var inicio = (fechaInicio ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)).Date;
            var fin = (fechaFin ?? DateTime.UtcNow).Date;

            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaIdToken);
            else if (cuentaId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId.Value);
            if (sucursalId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.SucursalId == sucursalId.Value);
            if (empleadoId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.EmpleadoId == empleadoId.Value);

            var empleados = await queryEmpleados.ToListAsync();
            var resultado = new List<object>();

            for (var dia = inicio; dia <= fin; dia = dia.AddDays(1))
            {
                int diaSemana = (int)dia.DayOfWeek;
                if (diaSemana == 0) diaSemana = 7;

                foreach (var emp in empleados)
                {
                    var turnoAsignado = await _db.EmpleadoTurnos
                        .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                        .FirstOrDefaultAsync(et => et.EmpleadoId == emp.EmpleadoId && et.FechaInicio <= dia && (et.FechaFin == null || et.FechaFin >= dia));

                    if (turnoAsignado?.Turno != null)
                    {
                        var reglaDia = turnoAsignado.Turno.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);
                        if (reglaDia != null && reglaDia.EsLaborable)
                        {
                            var checada = await _db.RegistrosJornada
                                .Where(r => r.EmpleadoId == emp.EmpleadoId && r.TipoChecada == "Entrada" && r.TimestampServidor.Date == dia)
                                .OrderBy(r => r.TimestampServidor).FirstOrDefaultAsync();
                            if (checada != null)
                            {
                                var horaEsperada = dia.Add(reglaDia.HoraEntrada);
                                var tolerancia = TimeSpan.FromMinutes(reglaDia.ToleranciaMin);
                                if (checada.TimestampServidor > horaEsperada + tolerancia)
                                {
                                    var minutosRetardo = (int)(checada.TimestampServidor - horaEsperada).TotalMinutes;
                                    resultado.Add(new { fecha = dia.ToString("yyyy-MM-dd"), empleadoId = emp.EmpleadoId,
                                        numeroEmpleado = emp.NumeroEmpleado, nombreCompleto = emp.NombreCompleto,
                                        turnoNombre = turnoAsignado.Turno.Nombre, horaEntradaTurno = reglaDia.HoraEntrada.ToString(@"hh\:mm"),
                                        horaEntradaReal = checada.TimestampServidor.ToString("HH:mm"), minutosRetardo });
                                }
                            }
                        }
                    }
                }
            }
            return Ok(new { fechaInicio = inicio.ToString("yyyy-MM-dd"), fechaFin = fin.ToString("yyyy-MM-dd"),
                resumen = new { totalRetardos = resultado.Count, totalMinutos = resultado.Sum(r => ((dynamic)r).minutosRetardo) },
                detalle = resultado });
        }

        // =====================================================
        // 5. AUSENCIAS
        // =====================================================
        [HttpGet("ausencias")]
        public async Task<IActionResult> ReporteAusencias(
            [FromQuery] DateTime? fechaInicio = null, [FromQuery] DateTime? fechaFin = null,
            [FromQuery] Guid? cuentaId = null, [FromQuery] Guid? sucursalId = null, [FromQuery] Guid? empleadoId = null)
        {
            var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
            if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
            var cuentaIdToken = Guid.Parse(cuentaIdClaim);
            var rol = User.FindFirst("Rol")?.Value;

            var inicio = (fechaInicio ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1)).Date;
            var fin = (fechaFin ?? DateTime.UtcNow).Date;

            var queryEmpleados = _db.Empleados.Where(e => e.Estado == "Activo");
            if (rol != "SuperAdmin") queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaIdToken);
            else if (cuentaId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.CuentaId == cuentaId.Value);
            if (sucursalId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.SucursalId == sucursalId.Value);
            if (empleadoId.HasValue) queryEmpleados = queryEmpleados.Where(e => e.EmpleadoId == empleadoId.Value);

            var empleados = await queryEmpleados.ToListAsync();
            var resultado = new List<object>();

            // 👇 Cargar vacaciones e incidencias en un solo query por eficiencia 👇
            var empleadosIds = empleados.Select(e => e.EmpleadoId).ToList();
            var vacaciones = await _db.Vacaciones
                .Where(v => empleadosIds.Contains(v.EmpleadoId) && v.Estatus == "Aprobado")
                .ToListAsync();
            var incidencias = await _db.Incidencias
                .Include(i => i.FaltaJustificada)
                .Where(i => empleadosIds.Contains(i.EmpleadoId))
                .ToListAsync();
            // 👇 Cargar días feriados del período 👇
            var diasFeriados = await _db.DiasFeriados
                .Where(d => d.CuentaId == cuentaIdToken && d.Activo && d.Fecha.Date >= inicio && d.Fecha.Date <= fin)
                .Select(d => d.Fecha.Date)
                .ToListAsync();

            for (var dia = inicio; dia <= fin; dia = dia.AddDays(1))
            {
                int diaSemana = (int)dia.DayOfWeek;
                if (diaSemana == 0) diaSemana = 7;

                // 👇 Si es día feriado, se salta completo 👇
                if (diasFeriados.Contains(dia)) continue;

                foreach (var emp in empleados)
                {
                    var turnoAsignado = await _db.EmpleadoTurnos
                        .Include(et => et.Turno).ThenInclude(t => t.Detalles)
                        .FirstOrDefaultAsync(et => et.EmpleadoId == emp.EmpleadoId && et.FechaInicio <= dia && (et.FechaFin == null || et.FechaFin >= dia));

                    if (turnoAsignado?.Turno != null)
                    {
                        var reglaDia = turnoAsignado.Turno.Detalles.FirstOrDefault(d => d.DiaSemana == diaSemana);
                        if (reglaDia != null && reglaDia.EsLaborable)
                        {
                            var tieneChecada = await _db.RegistrosJornada
                                .AnyAsync(r => r.EmpleadoId == emp.EmpleadoId && r.TipoChecada == "Entrada" && r.TimestampServidor.Date == dia);

                            if (!tieneChecada)
                            {
                                // 👇 Verificar si está en vacaciones ese día 👇
                                var vacacion = vacaciones.FirstOrDefault(v =>
                                    v.EmpleadoId == emp.EmpleadoId &&
                                    v.FechaInicio.Date <= dia && v.FechaFin.Date >= dia);

                                if (vacacion != null)
                                {
                                    resultado.Add(new
                                    {
                                        fecha = dia.ToString("yyyy-MM-dd"),
                                        empleadoId = emp.EmpleadoId,
                                        numeroEmpleado = emp.NumeroEmpleado,
                                        nombreCompleto = emp.NombreCompleto,
                                        turnoNombre = turnoAsignado.Turno.Nombre,
                                        horaEntradaTurno = reglaDia.HoraEntrada.ToString(@"hh\:mm"),
                                        tipoAusencia = "Vacaciones",
                                        justificada = true,
                                        detalle = $"Vacaciones del {vacacion.FechaInicio:dd/MM/yyyy} al {vacacion.FechaFin:dd/MM/yyyy}",
                                        faltaJustificada = (string?)null
                                    });
                                    continue;
                                }

                                // 👇 Verificar si tiene una incidencia justificada ese día 👇
                                var incidencia = incidencias.FirstOrDefault(i =>
                                    i.EmpleadoId == emp.EmpleadoId &&
                                    i.Fecha.Date == dia);

                                if (incidencia != null && incidencia.FaltaJustificadaId.HasValue)
                                {
                                    resultado.Add(new
                                    {
                                        fecha = dia.ToString("yyyy-MM-dd"),
                                        empleadoId = emp.EmpleadoId,
                                        numeroEmpleado = emp.NumeroEmpleado,
                                        nombreCompleto = emp.NombreCompleto,
                                        turnoNombre = turnoAsignado.Turno.Nombre,
                                        horaEntradaTurno = reglaDia.HoraEntrada.ToString(@"hh\:mm"),
                                        tipoAusencia = "Falta Justificada",
                                        justificada = true,
                                        detalle = incidencia.Comentarios ?? incidencia.FaltaJustificada?.Nombre ?? "Sin detalle",
                                        faltaJustificada = incidencia.FaltaJustificada?.Nombre
                                    });
                                    continue;
                                }

                                // 👇 Si no está justificada, es falta injustificada 👇
                                resultado.Add(new
                                {
                                    fecha = dia.ToString("yyyy-MM-dd"),
                                    empleadoId = emp.EmpleadoId,
                                    numeroEmpleado = emp.NumeroEmpleado,
                                    nombreCompleto = emp.NombreCompleto,
                                    turnoNombre = turnoAsignado.Turno.Nombre,
                                    horaEntradaTurno = reglaDia.HoraEntrada.ToString(@"hh\:mm"),
                                    tipoAusencia = "Falta Injustificada",
                                    justificada = false,
                                    detalle = (string?)null,
                                    faltaJustificada = (string?)null
                                });
                            }
                        }
                    }
                }
            }

            // 👇 Resumen con desglose 👇
            var totalAusencias = resultado.Count;
            var justificadas = resultado.Count(r => ((dynamic)r).justificada == true);
            var injustificadas = resultado.Count(r => ((dynamic)r).justificada == false);

            return Ok(new
            {
                fechaInicio = inicio.ToString("yyyy-MM-dd"),
                fechaFin = fin.ToString("yyyy-MM-dd"),
                resumen = new
                {
                    totalAusencias,
                    justificadas,
                    injustificadas
                },
                detalle = resultado
            });
        }

        /// <summary>
        /// Calcula la distancia en metros entre dos coordenadas usando la fórmula de Haversine.
        /// </summary>
        private double CalcularDistanciaMetros(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000; // Radio de la Tierra en metros
            var dLat = (lat2 - lat1) * Math.PI / 180;
            var dLon = (lon2 - lon1) * Math.PI / 180;
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }
  }
}
