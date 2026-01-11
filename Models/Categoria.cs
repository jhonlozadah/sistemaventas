using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Categoria
    {
        [Key]
        public int IdCategoria { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public bool Estado { get; set; }
        public DateTime FechaRegistro { get; set; }

        // Relación
        public ICollection<Producto> Productos { get; set; }
    }
}
