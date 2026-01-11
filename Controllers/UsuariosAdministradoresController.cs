using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Inventario.Controllers
{
    public class UsuariosAdministradoresController : Controller
    {
        private readonly InventarioContext _context;

        public UsuariosAdministradoresController(InventarioContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        // ✅ Listar administradores
        [HttpGet]
        public JsonResult Listar()
        {
            var data = _context.UsuariosAdministradores
                .OrderByDescending(u => u.FechaRegistro)
                .Select(u => new
                {
                    u.IdUsuario,
                    u.Usuario,
                    u.NombreCompleto,
                    u.Correo,
                    u.Rol,
                    Estado = u.Activo ? "Activo" : "Inactivo",
                    Fecha = u.FechaRegistro.ToString("dd/MM/yyyy")
                })
                .ToList();

            return Json(new { data });
        }

        // ✅ Crear o editar administrador
        [HttpPost]
        public JsonResult Guardar([FromBody] UsuarioAdministrador admin)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(admin.Usuario))
                    return Json(new { success = false, message = "⚠️ El campo Usuario es obligatorio." });

                // Crear nuevo
                if (admin.IdUsuario == 0)
                {
                    if (_context.UsuariosAdministradores.Any(u => u.Usuario == admin.Usuario))
                        return Json(new { success = false, message = "⚠️ Ya existe un usuario con ese nombre." });

                    admin.ClaveHash = CalcularSHA256("123456"); // contraseña inicial
                    admin.FechaRegistro = DateTime.Now;
                    admin.Activo = true;
                    _context.UsuariosAdministradores.Add(admin);
                }
                else
                {
                    var original = _context.UsuariosAdministradores.Find(admin.IdUsuario);
                    if (original == null)
                        return Json(new { success = false, message = "Administrador no encontrado." });

                    original.NombreCompleto = admin.NombreCompleto;
                    original.Correo = admin.Correo;
                    original.Rol = admin.Rol;
                    original.Activo = admin.Activo;
                }

                _context.SaveChanges();
                return Json(new { success = true, message = "✅ Administrador guardado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // ✅ Eliminar
        [HttpPost]
        public JsonResult Eliminar(int id)
        {
            var user = _context.UsuariosAdministradores.Find(id);
            if (user == null)
                return Json(new { success = false, message = "Administrador no encontrado." });

            _context.UsuariosAdministradores.Remove(user);
            _context.SaveChanges();

            return Json(new { success = true, message = "🗑️ Administrador eliminado correctamente." });
        }

        // ✅ Cambiar contraseña — con verificación de contraseña anterior
        [HttpPost]
        public JsonResult CambiarClave([FromBody] CambiarClaveModel model)
        {
            try
            {
                var user = _context.UsuariosAdministradores.Find(model.IdUsuario);
                if (user == null)
                    return Json(new { success = false, message = "Administrador no encontrado." });

                string hashActual = CalcularSHA256(model.ClaveActual);
                if (user.ClaveHash != hashActual)
                    return Json(new { success = false, message = "⚠️ La contraseña actual no es correcta." });

                if (string.IsNullOrWhiteSpace(model.NuevaClave) || model.NuevaClave.Length < 4)
                    return Json(new { success = false, message = "⚠️ La nueva contraseña debe tener al menos 4 caracteres." });

                if (model.NuevaClave != model.ConfirmarClave)
                    return Json(new { success = false, message = "❌ Las contraseñas nuevas no coinciden." });

                user.ClaveHash = CalcularSHA256(model.NuevaClave);
                _context.SaveChanges();

                return Json(new { success = true, message = "🔐 Contraseña actualizada correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // 🔒 Método para encriptar contraseñas
        private string CalcularSHA256(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes)
                    builder.Append(b.ToString("x2"));
                return builder.ToString().ToUpper();
            }
        }
    }

    // DTO temporal para cambio de contraseña
    public class CambiarClaveModel
    {
        public int IdUsuario { get; set; }
        public string ClaveActual { get; set; }
        public string NuevaClave { get; set; }
        public string ConfirmarClave { get; set; }
    }
}
