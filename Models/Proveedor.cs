using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class Proveedor
    {
        [Key]
        public int IdProveedor { get; set; }
        public string RazonSocial { get; set; }
        public string RUC { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string Direccion { get; set; }
        public bool Estado { get; set; }
        public DateTime FechaRegistro { get; set; }
    }
}
