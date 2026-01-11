using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Inventario.Controllers
{
    public class LoginController : Controller
    {
        private readonly InventarioContext _context;

        public LoginController(InventarioContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(string usuario, string clave)
        {
            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(clave))
            {
                ViewBag.Error = "Ingrese usuario y contraseña.";
                return View();
            }

            string claveHash = CalcularSHA256(clave);

            var admin = _context.UsuariosAdministradores
                .FirstOrDefault(u => u.Usuario == usuario && u.ClaveHash == claveHash && u.Activo);

            if (admin != null)
            {
                admin.UltimoAcceso = DateTime.Now;
                _context.SaveChanges();
                HttpContext.Session.SetInt32("AdminId", admin.IdUsuario);
                HttpContext.Session.SetString("AdminNombre", admin.NombreCompleto ?? "");
                HttpContext.Session.SetString("AdminRol", admin.Rol ?? "Administrador");

                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.Error = "Usuario o contraseña incorrectos.";
            return View();
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Login");
        }

        private string CalcularSHA256(string input)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.Unicode.GetBytes(input));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("X2"));
                }
                return sb.ToString();
            }
        }

    }
}
