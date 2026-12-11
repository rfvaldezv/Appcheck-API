namespace AppCheck.Data.Entities;

public class Sucursal
{
    public Guid SucursalId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public int RadioMetros { get; set; } = 50;
    public bool Activa { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    // 👇 NUEVOS CAMPOS FISCALES 👇
    public bool UsaDatosFiscalesDeEmpresa { get; set; } = true;
    public string? RFC { get; set; }
    public string? RazonSocial { get; set; }
    public string? RegimenFiscal { get; set; }
    public string? CodigoPostalFiscal { get; set; }
    public string? DireccionFiscal { get; set; }
    public string? CorreoFacturacion { get; set; }

    public Cuenta Cuenta { get; set; } = null!;
}
