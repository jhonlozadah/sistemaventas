using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Linq;

namespace Inventario.Controllers
{
    public class DashboardController : Controller
    {
        private readonly InventarioContext _context;

        public DashboardController(InventarioContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var adminId = HttpContext.Session.GetInt32("AdminId");
            if (adminId == null)
                return RedirectToAction("Index", "Login");

            var admin = _context.UsuariosAdministradores.FirstOrDefault(u => u.IdUsuario == adminId);
            if (admin == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Index", "Login");
            }

            ViewBag.NombreCompleto = admin.NombreCompleto;

            var notificaciones = new List<dynamic>();

            var productos = _context.Productos
                .Select(p => new
                {
                    p.Nombre,
                    StockActual = (int?)p.StockActual ?? 0
                })
                .ToList();

            foreach (var p in productos)
            {
                if (p.StockActual == 0)
                {
                    notificaciones.Add(new
                    {
                        Tipo = "error",
                        Mensaje = $"❌ El producto '{p.Nombre}' está AGOTADO. ¡Actualice el stock!"
                    });
                }
                else if (p.StockActual >= 1 && p.StockActual <= 5)
                {
                    notificaciones.Add(new
                    {
                        Tipo = "error",
                        Mensaje = $"⚠️ El producto '{p.Nombre}' tiene STOCK CRÍTICO ({p.StockActual} unidades)"
                    });
                }
                else if (p.StockActual >= 6 && p.StockActual <= 15)
                {
                    notificaciones.Add(new
                    {
                        Tipo = "warning",
                        Mensaje = $"🟠 El producto '{p.Nombre}' tiene STOCK BAJO ({p.StockActual} unidades)"
                    });
                }
            }

            ViewBag.Notificaciones = notificaciones;
            ViewBag.TotalProductos = _context.Productos.Count();
            ViewBag.TotalClientes = _context.Clientes.Count();
            ViewBag.TotalProveedores = _context.Proveedores.Count();
            ViewBag.TotalVentas = _context.Ventas.Count();

            ViewBag.GananciaTotal = _context.Ventas.Sum(v => (decimal?)v.Total) ?? 0;

            ViewBag.PromedioVenta = _context.Ventas.Any()
                ? _context.Ventas.Average(v => v.Total)
                : 0;

            ViewBag.StockTotal = _context.Productos.Sum(p => (int?)p.StockActual) ?? 0;

            ViewBag.ClientesActivos = _context.Clientes.Count(c => c.Estado);
            ViewBag.TotalClientes = _context.Clientes.Count();

            ViewBag.ProveedoresActivos = _context.Proveedores.Count(p => p.Estado);
            ViewBag.TotalProveedores = _context.Proveedores.Count();

            var ventasPorMes = _context.Ventas
                .GroupBy(v => v.FechaVenta.Month)
                .Select(g => new { Mes = "Mes " + g.Key, Total = g.Sum(v => v.Total) })
                .OrderBy(g => g.Mes)
                .ToList();

            ViewBag.LabelsVentas = JsonConvert.SerializeObject(ventasPorMes.Select(v => v.Mes));
            ViewBag.DataVentas = JsonConvert.SerializeObject(ventasPorMes.Select(v => v.Total));

            var productosPorCategoria = _context.Categorias
                .GroupJoin(
                    _context.Productos,
                    c => c.IdCategoria,
                    p => p.IdCategoria,
                    (c, productos) => new
                    {
                        Categoria = c.Nombre,
                        Total = productos.Count()
                    }
                )
                .OrderBy(c => c.Categoria)
                .ToList();

            ViewBag.LabelsCategorias = JsonConvert.SerializeObject(productosPorCategoria.Select(c => c.Categoria));
            ViewBag.DataCategorias = JsonConvert.SerializeObject(productosPorCategoria.Select(c => c.Total));

            var movimientos = _context.Movimientos
            .GroupBy(m => new { m.FechaMovimiento.Year, m.FechaMovimiento.Month, m.Tipo })
            .Select(g => new
            {
                Mes = g.Key.Month,
                Anio = g.Key.Year,
                Tipo = g.Key.Tipo,
                Cantidad = g.Sum(x => x.Cantidad)
            })
            .ToList();

            var meses = Enumerable.Range(1, 12)
                .Select(m => new DateTime(DateTime.Now.Year, m, 1).ToString("MMMM"))
                .ToList();

            var entradas = new List<int>();
            var salidas = new List<int>();

            for (int i = 1; i <= 12; i++)
            {
                entradas.Add(
                    movimientos.FirstOrDefault(x => x.Mes == i && x.Tipo == "ENTRADA")?.Cantidad ?? 0
                );

                salidas.Add(
                    movimientos.FirstOrDefault(x => x.Mes == i && x.Tipo == "SALIDA")?.Cantidad ?? 0
                );
            }

            ViewBag.LabelsMov = JsonConvert.SerializeObject(meses);
            ViewBag.DataEntradas = JsonConvert.SerializeObject(entradas);
            ViewBag.DataSalidas = JsonConvert.SerializeObject(salidas);

            var topProductos = _context.DetalleVentas
                .Include(d => d.Producto)
                .GroupBy(d => d.Producto.Nombre)
                .Select(g => new
                {
                    Producto = g.Key,
                    TotalVendido = g.Sum(x => x.Cantidad)
                })
                .OrderByDescending(x => x.TotalVendido)
                .Take(10) 
                .ToList();

            ViewBag.LabelsTopProductos = System.Text.Json.JsonSerializer.Serialize(
                topProductos.Select(t => t.Producto)
            );

            ViewBag.DataTopProductos = System.Text.Json.JsonSerializer.Serialize(
                topProductos.Select(t => t.TotalVendido)
            );

            var paleta = new[] { "#0d6efd", "#198754", "#ffc107", "#dc3545", "#6f42c1", "#20c997", "#fd7e14", "#6610f2", "#adb5bd" };
            var colores = productosPorCategoria.Select((c, i) => paleta[i % paleta.Length]).ToList();
            ViewBag.ColoresCategorias = JsonConvert.SerializeObject(colores);

            return View();
        }
    }
}
