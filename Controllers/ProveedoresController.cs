using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace Inventario.Controllers
{
    public class ProveedoresController : Controller
    {
        private readonly InventarioContext _context;
        private readonly BitacoraService _bitacora;

        public ProveedoresController(InventarioContext context, BitacoraService bitacora)
        {
            _context = context;
            _bitacora = bitacora;
        }

        // Página principal
        public IActionResult Index()
        {
            return View();
        }

        // ✅ Listar proveedores con búsqueda, filtro y paginación
        [HttpGet]
        public JsonResult Listar(string? busqueda, string? estado = "todos", int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Proveedores.AsQueryable();

            // Búsqueda general
            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(p =>
                    p.RazonSocial.Contains(busqueda) ||
                    (p.RUC != null && p.RUC.Contains(busqueda)) ||
                    (p.Correo != null && p.Correo.Contains(busqueda)) ||
                    (p.Telefono != null && p.Telefono.Contains(busqueda))
                );
            }

            // Filtro por estado
            if (estado == "activos") query = query.Where(p => p.Estado);
            else if (estado == "inactivos") query = query.Where(p => !p.Estado);

            // Total y paginación
            var total = query.Count();
            var proveedores = query
                .OrderByDescending(p => p.FechaRegistro)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(p => new
                {
                    p.IdProveedor,
                    p.RazonSocial,
                    p.RUC,
                    p.Telefono,
                    p.Correo,
                    p.Direccion,
                    Estado = p.Estado ? "Activo" : "Inactivo",
                    FechaRegistro = p.FechaRegistro.ToString("dd/MM/yyyy")
                })
                .ToList();

            return Json(new
            {
                data = proveedores,
                totalRegistros = total,
                paginaActual = pagina,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina)
            });
        }

        // ✅ Crear proveedor
        [HttpPost]
        public JsonResult Crear([FromBody] Proveedor proveedor)
        {
            try
            {
                proveedor.FechaRegistro = DateTime.Now;
                proveedor.Estado = true;

                _context.Proveedores.Add(proveedor);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Crear Proveedor", $"Se registró al proveedor '{proveedor.RazonSocial}' con ID {proveedor.IdProveedor}");

                return Json(new { success = true, message = "✅ Proveedor creado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al crear el proveedor: " + ex.Message });
            }
        }

        // ✅ Editar proveedor
        [HttpPost]
        public JsonResult Editar([FromBody] Proveedor proveedor)
        {
            try
            {
                var original = _context.Proveedores.Find(proveedor.IdProveedor);
                if (original == null)
                    return Json(new { success = false, message = "Proveedor no encontrado." });

                original.RazonSocial = proveedor.RazonSocial;
                original.RUC = proveedor.RUC;
                original.Telefono = proveedor.Telefono;
                original.Correo = proveedor.Correo;
                original.Direccion = proveedor.Direccion;
                original.Estado = proveedor.Estado;

                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Editar Proveedor", $"Se Editó al proveedor '{proveedor.RazonSocial}' con ID {proveedor.IdProveedor}");

                return Json(new { success = true, message = "✅ Proveedor actualizado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al editar el proveedor: " + ex.Message });
            }
        }

        // ✅ Eliminar proveedor
        [HttpPost]
        public JsonResult Eliminar(int id)
        {
            try
            {
                var proveedor = _context.Proveedores.Find(id);
                if (proveedor == null)
                    return Json(new { success = false, message = "Proveedor no encontrado." });

                _context.Proveedores.Remove(proveedor);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Eliminar Proveedor", $"Se eliminó al proveedor '{proveedor.RazonSocial}' con ID {proveedor.IdProveedor}");

                return Json(new { success = true, message = "🗑️ Proveedor eliminado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al eliminar el proveedor: " + ex.Message });
            }
        }
    }
}
