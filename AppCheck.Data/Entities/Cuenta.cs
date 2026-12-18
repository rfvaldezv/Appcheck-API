namespace AppCheck.Data.Entities;

public class Cuenta
{
    public Guid CuentaId { get; set; } = Guid.NewGuid();
    public Guid? CuentaPadreId { get; set; }
    public Guid? VendedorId { get; set; }
    public string TipoCuenta { get; set; } = string.Empty;
    public string NombreComercial { get; set; } = string.Empty;
    public string? RFC { get; set; }
    public string Estado { get; set; } = "Activa";
    public bool ModoConfianza { get; set; } = false;
    public decimal SaldoActual { get; set; } = 0;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Cuenta? CuentaPadre { get; set; }
    public ICollection<Cuenta> CuentasHijas { get; set; } = new List<Cuenta>();
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
    public ICollection<PuntoLectura> PuntosLectura { get; set; } = new List<PuntoLectura>();

    public bool EsHolding { get; set; } = false;

    public string? RazonSocial { get; set; }
    public string? RegimenFiscal { get; set; }
    public string? CodigoPostalFiscal { get; set; }
    public string? DireccionFiscal { get; set; }
    public string? CorreoFacturacion { get; set; }
    public bool FacturacionPorSucursal { get; set; } = false;

    // 👇 NUEVOS CAMPOS PARA EMPRESAS 👇
    public string? RegistroPatronal { get; set; }
    public string? LogotipoBase64 { get; set; } // Imagen en Base64
    public decimal? CredencialAltoCm { get; set; } // Alto en centímetros
    public decimal? CredencialAnchoCm { get; set; } // Ancho en centímetros
    // 👆 FIN DE NUEVOS CAMPOS 👆
}
