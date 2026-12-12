namespace AppCheck.Data.Entities;

public class Suscripcion
{
    public Guid SuscripcionId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public Guid SucursalId { get; set; } // 👈 Ahora es obligatorio
    public Guid PlanId { get; set; }
    public DateTimeOffset FechaInicio { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FechaFin { get; set; }
    public string Estado { get; set; } = "Activa";
    public int LimiteEmpleados { get; set; } = 0;
    public int LimiteKioskos { get; set; } = 0;
    public bool TieneSimulador { get; set; } = false;

    public Cuenta Cuenta { get; set; } = null!;
    public Sucursal? Sucursal { get; set; } // 👈 NUEVO
    public Plan Plan { get; set; } = null!;
    public ICollection<SuscripcionDetalle> Detalles { get; set; } = new List<SuscripcionDetalle>();
}
