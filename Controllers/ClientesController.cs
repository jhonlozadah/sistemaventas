using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace Inventario.Controllers
{
    public class ClientesController : Controller
    {
        private readonly InventarioContext _context;
        private readonly BitacoraService _bitacora;

        public ClientesController(InventarioContext context, BitacoraService bitacora)
        {
            _context = context;
            _bitacora = bitacora;

        }

        // Página principal
        public IActionResult Index()
        {
            return View();
        }

        // ✅ Listar clientes con búsqueda, filtro y paginación
        [HttpGet]
        public JsonResult Listar(string? busqueda, string? estado = "todos", int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Clientes.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(c =>
                    c.Nombre.Contains(busqueda) ||
                    (c.Documento != null && c.Documento.Contains(busqueda)) ||
                    (c.Telefono != null && c.Telefono.Contains(busqueda)) ||
                    (c.Correo != null && c.Correo.Contains(busqueda))
                );
            }

            if (estado == "activos") query = query.Where(c => c.Estado);
            else if (estado == "inactivos") query = query.Where(c => !c.Estado);

            var total = query.Count();
            var clientes = query
                .OrderByDescending(c => c.FechaRegistro)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(c => new
                {
                    c.IdCliente,
                    c.Nombre,
                    c.Documento,
                    c.Telefono,
                    c.Correo,
                    c.Direccion,
                    Estado = c.Estado ? "Activo" : "Inactivo",
                    FechaRegistro = c.FechaRegistro.ToString("dd/MM/yyyy")
                })
                .ToList();

            return Json(new
            {
                data = clientes,
                totalRegistros = total,
                paginaActual = pagina,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina)
            });
        }

        // ✅ Crear cliente
        [HttpPost]
        public JsonResult Crear([FromBody] Cliente cliente)
        {
            try
            {
                cliente.FechaRegistro = DateTime.Now;
                cliente.Estado = true;

                _context.Clientes.Add(cliente);
                _context.SaveChanges();

                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;

                _bitacora.Registrar(idUser,
                "Crear Cliente",
                $"Se registró el cliente '{cliente.Nombre}' con ID {cliente.IdCliente}");

                return Json(new { success = true, message = "✅ Cliente agregado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al agregar el cliente: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult Editar([FromBody] Cliente cliente)
        {
            try
            {
                var original = _context.Clientes.Find(cliente.IdCliente);
                if (original == null)
                    return Json(new { success = false, message = "Cliente no encontrado." });

                original.Nombre = cliente.Nombre;
                original.Documento = cliente.Documento;
                original.Telefono = cliente.Telefono;
                original.Correo = cliente.Correo;
                original.Direccion = cliente.Direccion;
                original.Estado = cliente.Estado;

                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;

                _bitacora.Registrar(
                    idUser,
                    "Editar Cliente",
                    $"Se editó el cliente '{cliente.Nombre}' (ID {cliente.IdCliente})");

                return Json(new { success = true, message = "✅ Cliente actualizado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al editar el cliente: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult Eliminar(int id)
        {
            try
            {
                var cliente = _context.Clientes.Find(id);
                if (cliente == null)
                    return Json(new { success = false, message = "Cliente no encontrado." });

                _context.Clientes.Remove(cliente);
                _context.SaveChanges();
                int idUser = HttpContext.Session.GetInt32("AdminId") ?? 0;
                _bitacora.Registrar(
                    idUser,
                    "Eliminar Cliente",
                    $"Se eliminó el cliente '{cliente.Nombre}' (ID {cliente.IdCliente})");

                return Json(new { success = true, message = "🗑️ Cliente eliminado correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error al eliminar el cliente: " + ex.Message });
            }
        }
    }
}
