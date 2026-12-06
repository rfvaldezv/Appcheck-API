using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AppCheck.Data.Entities
{
    [Table("DiasFeriados")]
    public class DiaFeriado
    {
        [Key]
        public Guid DiaFeriadoId { get; set; } = Guid.NewGuid();
        public Guid CuentaId { get; set; }
        public DateTime Fecha { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
        public DateTimeOffset FechaCreacion { get; set; } = DateTimeOffset.UtcNow;

        public Cuenta? Cuenta { get; set; }
    }
}
