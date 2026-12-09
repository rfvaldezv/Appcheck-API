namespace AppCheck.Data.Entities;

public class Puesto
{
    public Guid PuestoId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

    public Cuenta Cuenta { get; set; } = null!;
    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
}
