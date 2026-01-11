using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Linq;

namespace Inventario.Filters
{
    public class AdminDataFilter : ActionFilterAttribute
    {
        private readonly InventarioContext _context;

        public AdminDataFilter(InventarioContext context)
        {
            _context = context;
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            var controller = context.Controller as Controller;
            if (controller == null)
                return;

            int? idUser = controller.HttpContext.Session.GetInt32("AdminId");
            if (idUser != null)
            {
                var user = _context.UsuariosAdministradores.FirstOrDefault(u => u.IdUsuario == idUser);
                if (user != null)
                    controller.ViewBag.NombreCompleto = user.NombreCompleto ?? user.Usuario;
            }

            string GetCfg(string name, string def = null)
            {
                return _context.Configuracion.FirstOrDefault(c => c.NombreParametro == name)?.Valor ?? def;
            }

            controller.ViewBag.Theme = GetCfg("Theme", "light");
            controller.ViewBag.ColorPrimario = GetCfg("ColorPrimario", "#0d6efd");

            int itemsPerPage;
            if (!int.TryParse(GetCfg("ItemsPerPage", "10"), out itemsPerPage))
                itemsPerPage = 10;
            controller.ViewBag.ItemsPerPage = itemsPerPage;

            bool notificacionesActivas = GetCfg("NotificacionesActivas", "true") != "false";
            controller.ViewBag.NotificacionesActivas = notificacionesActivas;

            var notificaciones = new List<dynamic>();

            if (notificacionesActivas)
            {
                // STOCK BAJO
                var stockBajo = _context.Productos
                    .Where(p => p.StockActual <= p.StockMinimo && p.Estado == true)
                    .Select(p => new
                    {
                        Tipo = "warning",
                        Mensaje = $"El producto '{p.Nombre}' tiene stock bajo ({p.StockActual})."
                    })
                    .ToList();

                notificaciones.AddRange(stockBajo);
            }

            controller.ViewBag.Notificaciones = notificaciones;
        }
    }
}
