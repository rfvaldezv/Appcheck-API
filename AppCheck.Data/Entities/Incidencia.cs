namespace AppCheck.Data.Entities;

public class Incidencia
{
    public Guid IncidenciaId { get; set; } = Guid.NewGuid();
    public Guid EmpleadoId { get; set; }
    public DateTimeOffset Fecha { get; set; }
    public Guid? FaltaJustificadaId { get; set; }
    public string? Comentarios { get; set; }
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Empleado Empleado { get; set; } = null!;
    public FaltaJustificada? FaltaJustificada { get; set; }
}
