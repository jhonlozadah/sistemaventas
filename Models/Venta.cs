using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Venta
    {
        [Key]
        public int IdVenta { get; set; }
        public int IdCliente { get; set; }
        public DateTime FechaVenta { get; set; }
        public decimal Total { get; set; }
        public string Observacion { get; set; }

        public Cliente Cliente { get; set; }
        public ICollection<DetalleVenta> Detalles { get; set; }
    }
}
