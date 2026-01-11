using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Bitacora
    {
        [Key]
        public int IdBitacora { get; set; }
        public int IdUsuario { get; set; }
        public string Accion { get; set; }
        public string Detalle { get; set; }
        public DateTime FechaAccion { get; set; }
        public UsuarioAdministrador Usuario { get; set; }
    }
}
