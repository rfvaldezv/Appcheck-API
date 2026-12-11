namespace AppCheck.Data.Entities;

public class Cargo
{
    public Guid CargoId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public Guid SuscripcionId { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateTimeOffset FechaCargo { get; set; } = DateTimeOffset.UtcNow;
    public string Periodo { get; set; } = string.Empty; // Ej. "2026-12"
    public bool Facturado { get; set; } = false;
    public Guid? FacturaId { get; set; }

    public Cuenta Cuenta { get; set; } = null!;
    public Suscripcion Suscripcion { get; set; } = null!;
    public Factura? Factura { get; set; }
}
