namespace AppCheck.Data.Entities;

public class Empleado
{
    public Guid EmpleadoId { get; set; } = Guid.NewGuid();
    public Guid CuentaId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string PinRespaldo { get; set; } = string.Empty;
    public string MetodoLecturaPreferido { get; set; } = "Mix";
    public string? FaceTemplateHash { get; set; }
    public string Estado { get; set; } = "Activo";
    public bool PuedeUsarHuella { get; set; } = false;

    public Guid? AreaId { get; set; }
    public Guid? PuestoId { get; set; }
    public Guid? SexoId { get; set; }
    public Guid? SucursalId { get; set; }

    public Sucursal? Sucursal { get; set; }
    public Area? Area { get; set; }
    public Puesto? Puesto { get; set; }
    public Sexo? Sexo { get; set; }
    public Cuenta Cuenta { get; set; } = null!;

    public ICollection<RegistroJornada> RegistrosJornada { get; set; } = new List<RegistroJornada>();
    public ICollection<AcuerdoFirmado> AcuerdosFirmados { get; set; } = new List<AcuerdoFirmado>();
    public ICollection<Vacacion> Vacaciones { get; set; } = new List<Vacacion>();
    public ICollection<Incidencia> Incidencias { get; set; } = new List<Incidencia>();

    public string? CURP { get; set; } // 👈 NUEVO CAMPO
}
