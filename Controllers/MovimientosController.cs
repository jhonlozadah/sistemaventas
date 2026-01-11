using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Inventario.Controllers
{
    public class MovimientosController : Controller
    {
        private readonly InventarioContext _context;
        private readonly BitacoraService _bitacora;

        public MovimientosController(InventarioContext context, BitacoraService bitacora)
        {
            _context = context;
            _bitacora = bitacora;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public JsonResult Listar(string? busqueda, string? tipo, int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Movimientos
                .Include(m => m.Producto)
                .Include(m => m.Proveedor)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
                query = query.Where(m => m.Producto.Nombre.Contains(busqueda));

            if (!string.IsNullOrWhiteSpace(tipo) && tipo != "todos")
                query = query.Where(m => m.Tipo == tipo.ToUpper());

            var total = query.Count();

            var data = query
                .OrderByDescending(m => m.FechaMovimiento)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(m => new
                {
                    m.IdMovimiento,
                    Producto = m.Producto.Nombre,
                    m.Tipo,
                    m.Cantidad,
                    Proveedor = m.Proveedor != null ? m.Proveedor.RazonSocial : "-",
                    m.Observacion,
                    Fecha = m.FechaMovimiento.ToString("dd/MM/yyyy HH:mm")
                })
                .ToList();

            return Json(new
            {
                data,
                totalRegistros = total,
                paginaActual = pagina,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina)
            });
        }

        // ====================================
        //   LISTAR PRODUCTOS Y PROVEEDORES
        // ====================================
        [HttpGet]
        public JsonResult Combos()
        {
            var productos = _context.Productos
                .Where(p => p.Estado == true)
                .Select(p => new { p.IdProducto, p.Nombre })
                .ToList();

            var proveedores = _context.Proveedores
                .Where(p => p.Estado == true)
                .Select(p => new { p.IdProveedor, p.RazonSocial })
                .ToList();

            return Json(new { productos, proveedores });
        }

        // ============================
        //     REGISTRAR MOVIMIENTO
        // ============================
        [HttpPost]
        public JsonResult Registrar([FromBody] Movimiento mov)
        {
            try
            {
                var producto = _context.Productos.Find(mov.IdProducto);
                if (producto == null)
                    return Json(new { success = false, message = "Producto no encontrado." });

                mov.FechaMovimiento = DateTime.Now;

                // Lógica de stock
                if (mov.Tipo == "ENTRADA")
                {
                    producto.StockActual += mov.Cantidad;
                }
                else if (mov.Tipo == "SALIDA")
                {
                    if (producto.StockActual < mov.Cantidad)
                        return Json(new { success = false, message = "Stock insuficiente para salida." });

                    producto.StockActual -= mov.Cantidad;
                }

                _context.Movimientos.Add(mov);
                _context.SaveChanges();

                // 🔥 REGISTRAR EN BITÁCORA
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;

                _bitacora.Registrar(
                    idUser,
                    "Movimiento de Inventario",
                    $"Se registró un movimiento {mov.Tipo} de {mov.Cantidad} unidades del producto '{producto.Nombre}'."
                );

                return Json(new { success = true, message = "Movimiento registrado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error: " + ex.InnerException?.Message ?? ex.Message
                });
            }
        }
    }
}
