namespace AppCheck.Data.Entities;

public class Sexo
{
    public Guid SexoId { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;

    public ICollection<Empleado> Empleados { get; set; } = new List<Empleado>();
}
