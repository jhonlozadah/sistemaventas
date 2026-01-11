using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Producto
    {
        [Key]
        public int IdProducto { get; set; }
        public string Nombre { get; set; }
        public string Descripcion { get; set; }
        public int IdCategoria { get; set; }
        public decimal Precio { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public bool Estado { get; set; }
        public DateTime FechaRegistro { get; set; }

        // Relaciones
        public Categoria Categoria { get; set; }
    }
}
