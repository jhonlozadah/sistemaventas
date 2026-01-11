using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Inventario.Controllers
{
    public class ProductosController : Controller
    {
        private readonly InventarioContext _context;
        private readonly BitacoraService _bitacora;

        public ProductosController(InventarioContext context, BitacoraService bitacora)
        {
            _context = context;
            _bitacora = bitacora;
        }

        public IActionResult Index()
        {
            return View();
        }

        // ✅ Listar productos con búsqueda, filtro y paginación
        [HttpGet]
        public JsonResult Listar(string? busqueda, int? idCategoria, int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Productos
                .Include(p => p.Categoria)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(p =>
                    p.Nombre.Contains(busqueda) ||
                    (p.Descripcion != null && p.Descripcion.Contains(busqueda))
                );
            }

            if (idCategoria.HasValue && idCategoria.Value > 0)
            {
                query = query.Where(p => p.IdCategoria == idCategoria);
            }

            var total = query.Count();
            var productos = query
                .OrderByDescending(p => p.FechaRegistro)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(p => new
                {
                    p.IdProducto,
                    p.Nombre,
                    p.Descripcion,
                    Categoria = p.Categoria != null ? p.Categoria.Nombre : "Sin categoría",
                    Precio = p.Precio.ToString("0.00"),
                    p.StockActual,
                    p.StockMinimo,
                    Estado = p.Estado ? "Activo" : "Inactivo",
                    FechaRegistro = p.FechaRegistro.ToString("dd/MM/yyyy")
                })
                .ToList();

            return Json(new
            {
                data = productos,
                totalRegistros = total,
                paginaActual = pagina,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina)
            });
        }

        // ✅ Obtener categorías para el filtro o combo
        [HttpGet]
        public JsonResult ListarCategorias()
        {
            var categorias = _context.Categorias
                .Select(c => new { c.IdCategoria, c.Nombre })
                .OrderBy(c => c.Nombre)
                .ToList();

            return Json(categorias);
        }

        // ✅ Crear producto
        [HttpPost]
        public JsonResult Crear([FromBody] Producto producto)
        {
            try
            {
                producto.FechaRegistro = DateTime.Now;
                producto.Estado = true;

                _context.Productos.Add(producto);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Crear Producto", $"Se registró el producto '{producto.Nombre}' con ID {producto.IdProducto}");

                return Json(new { success = true, message = "✅ Producto creado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al crear el producto: " + ex.Message });
            }
        }

        // ✅ Editar producto
        [HttpPost]
        public JsonResult Editar([FromBody] Producto producto)
        {
            try
            {
                var original = _context.Productos.Find(producto.IdProducto);
                if (original == null)
                    return Json(new { success = false, message = "Producto no encontrado." });

                original.Nombre = producto.Nombre;
                original.Descripcion = producto.Descripcion;
                original.IdCategoria = producto.IdCategoria;
                original.Precio = producto.Precio;
                original.StockActual = producto.StockActual;
                original.StockMinimo = producto.StockMinimo;
                original.Estado = producto.Estado;

                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Editar Producto", $"Se editó el producto '{producto.Nombre}' con ID {producto.IdProducto}");

                return Json(new { success = true, message = "✅ Producto actualizado correctamente." });
            }
            catch (Exception ex)
            {
                var mensaje = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return Json(new { success = false, message = "Error al editar el producto: " + mensaje });
            }

        }

        // ✅ Eliminar producto
        [HttpPost]
        public JsonResult Eliminar(int id)
        {
            try
            {
                var producto = _context.Productos.Find(id);
                if (producto == null)
                    return Json(new { success = false, message = "Producto no encontrado." });

                _context.Productos.Remove(producto);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(idUser, "Eliminar Producto", $"Se eliminó el producto '{producto.Nombre}' con ID {producto.IdProducto}");

                return Json(new { success = true, message = "🗑️ Producto eliminado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al eliminar el producto: " + ex.Message });
            }
        }
    }
}
