using System;
using System.ComponentModel.DataAnnotations;

namespace Inventario.Models
{
    public class UsuarioAdministrador
    {
        [Key]
        public int IdUsuario { get; set; }

        [Required(ErrorMessage = "El campo Usuario es obligatorio.")]
        [StringLength(50)]
        public string Usuario { get; set; }

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        public string ClaveHash { get; set; }

        [StringLength(100)]
        public string NombreCompleto { get; set; }

        [StringLength(100)]
        public string Correo { get; set; }

        public string Rol { get; set; }
        public DateTime? UltimoAcceso { get; set; }
        public bool Activo { get; set; }
        public DateTime FechaRegistro { get; set; }
    }
}
