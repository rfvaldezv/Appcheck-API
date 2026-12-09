namespace AppCheck.Data.Entities;

public class FaltaJustificada
{
    public Guid FaltaJustificadaId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activa { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Cuenta Cuenta { get; set; } = null!;
    public ICollection<Incidencia> Incidencias { get; set; } = new List<Incidencia>();
}
