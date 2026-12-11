namespace AppCheck.Data.Entities;

public class SuscripcionDetalle
{
    public Guid SuscripcionDetalleId { get; set; } = Guid.NewGuid();
    public Guid SuscripcionId { get; set; }
    public Guid ConceptoId { get; set; }
    public int Cantidad { get; set; } = 1;
    public decimal PrecioUnitario { get; set; } // Precio al momento de contratar
    public decimal Subtotal => Cantidad * PrecioUnitario;

    public Suscripcion Suscripcion { get; set; } = null!;
    public Concepto Concepto { get; set; } = null!;
}
