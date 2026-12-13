namespace AppCheck.Data.Entities;

public class Pago
{
    public Guid PagoId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public Guid? SucursalId { get; set; }
    public Guid? FacturaId { get; set; }
    public decimal Monto { get; set; }
    public DateTimeOffset FechaPago { get; set; } = DateTimeOffset.UtcNow;
    public string MetodoPago { get; set; } = "Transferencia"; // Transferencia, Efectivo, Tarjeta
    public string? Referencia { get; set; }
    public string? ComprobanteUrl { get; set; }
    public bool Conciliado { get; set; } = false;

    public Cuenta Cuenta { get; set; } = null!;
    public Sucursal? Sucursal { get; set; }
    public Factura? Factura { get; set; }
}
