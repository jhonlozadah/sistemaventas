using Inventario.Models;
using System;

namespace Inventario.Services
{
    public class BitacoraService
    {
        private readonly InventarioContext _context;

        public BitacoraService(InventarioContext context)
        {
            _context = context;
        }

        public void Registrar(int idUsuario, string accion, string detalle)
        {
            var log = new Bitacora
            {
                IdUsuario = idUsuario,
                Accion = accion,
                Detalle = detalle,
                FechaAccion = DateTime.Now
            };

            _context.Bitacora.Add(log);
            _context.SaveChanges();
        }
    }
}
