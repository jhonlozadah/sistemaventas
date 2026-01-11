using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Movimiento
    {
        [Key]
        public int IdMovimiento { get; set; }
        public int IdProducto { get; set; }
        public string Tipo { get; set; } 
        public int Cantidad { get; set; }
        public int? IdProveedor { get; set; }
        public string Observacion { get; set; }
        public DateTime FechaMovimiento { get; set; }

        public Producto Producto { get; set; }
        public Proveedor Proveedor { get; set; }
    }
}
