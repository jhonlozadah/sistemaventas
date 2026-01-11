using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Inventario.Controllers
{
    public class BitacoraController : Controller
    {
        private readonly InventarioContext _context;

        public BitacoraController(InventarioContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public JsonResult Listar(string? busqueda, int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Bitacora
                .Include(b => b.Usuario)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(b =>
                    b.Accion.Contains(busqueda) ||
                    b.Detalle.Contains(busqueda) ||
                    b.Usuario.NombreCompleto.Contains(busqueda));
            }

            var total = query.Count();

            var lista = query
                .OrderByDescending(b => b.FechaAccion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(b => new
                {
                    fecha = b.FechaAccion.ToString("dd/MM/yyyy HH:mm"),
                    usuario = b.Usuario.NombreCompleto,
                    accion = b.Accion,
                    detalle = b.Detalle
                })
                .ToList();

            return Json(new
            {
                data = lista,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina),
                paginaActual = pagina
            });
        }
    }
}
