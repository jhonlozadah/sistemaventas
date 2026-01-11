using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Configuracion
    {
        [Key]
        public int IdConfig { get; set; }
        public string NombreParametro { get; set; }
        public string Valor { get; set; }
        public DateTime FechaRegistro { get; set; }
    }
}
