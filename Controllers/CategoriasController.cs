using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace Inventario.Controllers
{
    public class CategoriasController : Controller
    {
        private readonly InventarioContext _context;
        private readonly BitacoraService _bitacora;

        public CategoriasController(InventarioContext context, BitacoraService bitacora)
        {
            _context = context;
            _bitacora = bitacora;
        }


        // ✅ Listar categorías (vista principal)
        public IActionResult Index()
        {
            return View();
        }

        // ✅ API: Obtener todas las categorías (para AJAX)
        [HttpGet]
        public JsonResult Listar()
        {
            var categorias = _context.Categorias
                .OrderByDescending(c => c.FechaRegistro)
                .Select(c => new
                {
                    c.IdCategoria,
                    c.Nombre,
                    c.Descripcion,
                    Estado = c.Estado ? "Activo" : "Inactivo",
                    FechaRegistro = c.FechaRegistro.ToString("dd/MM/yyyy")
                }).ToList();

            return Json(categorias);
        }

        // ✅ API: Crear categoría
        [HttpPost]
        public JsonResult Crear([FromBody] Categoria categoria)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(categoria.Nombre))
                    return Json(new { success = false, message = "El nombre es obligatorio." });

                categoria.Estado = true;
                categoria.FechaRegistro = DateTime.Now;

                _context.Categorias.Add(categoria);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser,
                               "Crear Categoria",
                               $"Se registró la categoria '{categoria.Nombre}' con ID {categoria.IdCategoria}");

                return Json(new { success = true, message = "✅ Categoría creada correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al crear la categoría: " + ex.Message });
            }
        }

        // ✅ API: Editar categoría
        [HttpPost]
        public JsonResult Editar([FromBody] Categoria categoria)
        {
            try
            {
                var original = _context.Categorias.Find(categoria.IdCategoria);
                if (original == null)
                    return Json(new { success = false, message = "Categoría no encontrada." });

                original.Nombre = categoria.Nombre;
                original.Descripcion = categoria.Descripcion;
                original.Estado = categoria.Estado;

                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;

                _bitacora.Registrar(
                   idUser,
                   "Editar Categoria",
                   $"Se editó la categoria '{categoria.Nombre}' (ID {categoria.IdCategoria})");

                return Json(new { success = true, message = "✅ Categoría actualizada correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al editar la categoría: " + ex.Message });
            }
        }

        // ✅ API: Eliminar categoría
        [HttpPost]
        public JsonResult Eliminar(int id)
        {
            try
            {
                var categoria = _context.Categorias.Find(id);
                if (categoria == null)
                    return Json(new { success = false, message = "Categoría no encontrada." });

                _context.Categorias.Remove(categoria);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(
                                    idUser,
                                    "Eliminar Categoria",
                                    $"Se eliminó la categoria '{categoria.Nombre}' (ID {categoria.IdCategoria})");

                return Json(new { success = true, message = "🗑️ Categoría eliminada correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al eliminar: " + ex.Message });
            }
        }
    }
}
