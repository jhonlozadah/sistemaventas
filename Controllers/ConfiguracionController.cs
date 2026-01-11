using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Inventario.Controllers
{
    public class ConfiguracionController : Controller
    {
        private readonly InventarioContext _context;

        public ConfiguracionController(InventarioContext context)
        {
            _context = context;
        }

        // Página principal
        public IActionResult Index()
        {
            var datos = _context.Configuracion
                .OrderBy(c => c.NombreParametro)
                .ToList();

            return View(datos);
        }

        // Guardar un parámetro
        [HttpPost]
        public IActionResult Guardar([FromBody] Configuracion config)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(config.NombreParametro))
                    return Json(new { success = false, message = "Nombre de parámetro inválido." });

                var existente = _context.Configuracion
                    .FirstOrDefault(c => c.NombreParametro == config.NombreParametro);

                if (existente == null)
                {
                    config.FechaRegistro = DateTime.Now;
                    _context.Configuracion.Add(config);
                }
                else
                {
                    existente.Valor = config.Valor;
                    existente.FechaRegistro = DateTime.Now;
                }

                _context.SaveChanges();
                return Json(new { success = true, message = "Configuración guardada correctamente." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}
