namespace AppCheck.Data.Entities;

public class Concepto
{
    public Guid ConceptoId { get; set; } = Guid.NewGuid();
    public Guid? CuentaId { get; set; } // Nullable: null = concepto global (SuperAdmin)
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal PrecioUnitario { get; set; }
    public bool EsRecurrente { get; set; } = true; // Si se cobra cada mes
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Cuenta? Cuenta { get; set; }
}
