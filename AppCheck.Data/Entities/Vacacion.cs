namespace AppCheck.Data.Entities;

public class Vacacion
{
    public Guid VacacionId { get; set; } = Guid.NewGuid();
    public Guid EmpleadoId { get; set; }
    public DateTimeOffset FechaInicio { get; set; }
    public DateTimeOffset FechaFin { get; set; }
    public int DiasTotales { get; set; }
    public string Estatus { get; set; } = "Aprobado";
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Empleado Empleado { get; set; } = null!;
}
