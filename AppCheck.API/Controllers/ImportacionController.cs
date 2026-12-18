using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Text;
using ExcelDataReader;
using AppCheck.Data;
using AppCheck.Data.Entities;

namespace AppCheck.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ImportacionController : ControllerBase
{
    private readonly AppCheckDbContext _db;
    public ImportacionController(AppCheckDbContext db) => _db = db;

    public class ImportarChecadasRequest
    {
        public string ArchivoBase64 { get; set; } = string.Empty;
        public string NombreArchivo { get; set; } = string.Empty;
        public string ColumnaNumeroEmpleado { get; set; } = string.Empty;
        public string ColumnaTimestamp { get; set; } = string.Empty;
        public string? ColumnaTipoChecada { get; set; }
        public string? FormatoFecha { get; set; } = "yyyy-MM-dd HH:mm:ss";
    }

    [HttpPost("checadas")]
    public async Task<IActionResult> ImportarChecadas([FromBody] ImportarChecadasRequest req)
    {
        var cuentaIdClaim = User.FindFirst("CuentaId")?.Value;
        if (string.IsNullOrEmpty(cuentaIdClaim)) return Unauthorized();
        var cuentaId = Guid.Parse(cuentaIdClaim);

        if (string.IsNullOrEmpty(req.ArchivoBase64))
            return BadRequest(new { mensaje = "Debes subir un archivo." });

        // Decodificar el archivo
        byte[] fileBytes;
        try
        {
            fileBytes = Convert.FromBase64String(req.ArchivoBase64);
        }
        catch
        {
            return BadRequest(new { mensaje = "El archivo no es válido." });
        }

        // Leer el Excel
        var registros = new List<Dictionary<string, string>>();
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            using var stream = new MemoryStream(fileBytes);
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration
                {
                    UseHeaderRow = true
                }
            });

            if (dataSet.Tables.Count == 0)
                return BadRequest(new { mensaje = "El archivo no contiene datos." });

            var table = dataSet.Tables[0];
            foreach (DataRow row in table.Rows)
            {
                var dict = new Dictionary<string, string>();
                foreach (DataColumn col in table.Columns)
                {
                    dict[col.ColumnName] = row[col].ToString() ?? string.Empty;
                }
                registros.Add(dict);
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = $"Error al leer el archivo: {ex.Message}" });
        }

        if (registros.Count == 0)
            return BadRequest(new { mensaje = "El archivo está vacío." });

        // Validar que las columnas existan
        if (!registros[0].ContainsKey(req.ColumnaNumeroEmpleado))
            return BadRequest(new { mensaje = $"La columna '{req.ColumnaNumeroEmpleado}' no existe en el archivo." });

        if (!registros[0].ContainsKey(req.ColumnaTimestamp))
            return BadRequest(new { mensaje = $"La columna '{req.ColumnaTimestamp}' no existe en el archivo." });

        // Obtener los empleados de la cuenta
        var empleados = await _db.Empleados
            .Where(e => e.CuentaId == cuentaId)
            .ToDictionaryAsync(e => e.NumeroEmpleado, e => e.EmpleadoId);

        var nuevosRegistros = new List<RegistroJornada>();
        var errores = new List<string>();
        int importados = 0;
        int omitidos = 0;

        foreach (var row in registros)
        {
            var numeroEmpleado = row[req.ColumnaNumeroEmpleado]?.Trim() ?? string.Empty;
            var timestampStr = row[req.ColumnaTimestamp]?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(numeroEmpleado) || string.IsNullOrEmpty(timestampStr))
            {
                omitidos++;
                continue;
            }

            if (!empleados.TryGetValue(numeroEmpleado, out var empleadoId))
            {
                errores.Add($"Empleado {numeroEmpleado} no encontrado.");
                omitidos++;
                continue;
            }

            // Parsear el timestamp
            if (!DateTimeOffset.TryParse(timestampStr, out var timestamp))
            {
                errores.Add($"Fecha inválida: {timestampStr}");
                omitidos++;
                continue;
            }

            // Determinar el tipo de checada
            string tipoChecada = "Entrada";
            if (!string.IsNullOrEmpty(req.ColumnaTipoChecada) && row.ContainsKey(req.ColumnaTipoChecada))
            {
                var tipoStr = row[req.ColumnaTipoChecada]?.Trim().ToLower() ?? string.Empty;
                if (tipoStr.Contains("salida") || tipoStr.Contains("out"))
                    tipoChecada = "Salida";
            }

            // Generar hash
            var dataToHash = $"{empleadoId}|{tipoChecada}|{timestamp.ToUnixTimeSeconds()}|IMPORTACION";
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(dataToHash)));

            // Verificar si ya existe (evitar duplicados)
            var existe = await _db.RegistrosJornada
                .AnyAsync(r => r.EmpleadoId == empleadoId
                            && r.TipoChecada == tipoChecada
                            && r.TimestampServidor == timestamp);

            if (existe)
            {
                omitidos++;
                continue;
            }

            nuevosRegistros.Add(new RegistroJornada
            {
                EmpleadoId = empleadoId,
                PuntoLecturaId = null,
                TipoChecada = tipoChecada,
                TimestampServidor = timestamp,
                TimestampLocal = timestamp,
                MetodoUsado = "Importacion",
                HashRegistro = hash,
                EsOffline = false
            });
            importados++;
        }

        if (nuevosRegistros.Any())
        {
            _db.RegistrosJornada.AddRange(nuevosRegistros);
            await _db.SaveChangesAsync();
        }

        return Ok(new
        {
            mensaje = "Importación completada.",
            totalRegistros = registros.Count,
            importados,
            omitidos,
            errores = errores.Take(10).ToList(), // Solo los primeros 10 errores
            totalErrores = errores.Count
        });
    }

    [HttpGet("columnas")]
    public async Task<IActionResult> ObtenerColumnas([FromQuery] string archivoBase64)
    {
        try
        {
            var fileBytes = Convert.FromBase64String(archivoBase64);
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            using var stream = new MemoryStream(fileBytes);
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var dataSet = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration
                {
                    UseHeaderRow = true
                }
            });

            if (dataSet.Tables.Count == 0) return BadRequest(new { mensaje = "Archivo vacío." });

            var columnas = dataSet.Tables[0].Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList();
            return Ok(new { columnas });
        }
        catch (Exception ex)
        {
            return BadRequest(new { mensaje = $"Error al leer el archivo: {ex.Message}" });
        }
    }
}
