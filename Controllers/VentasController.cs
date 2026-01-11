using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Inventario.Controllers
{
    public class VentasController : Controller
    {
        private readonly InventarioContext _context;

        public VentasController(InventarioContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        // ✅ Listar ventas con filtros y paginación
        [HttpGet]
        public JsonResult Listar(string? busqueda, DateTime? desde, DateTime? hasta, int pagina = 1, int tamanoPagina = 10)
        {
            var query = _context.Ventas
                .Include(v => v.Cliente)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                query = query.Where(v =>
                    (v.Cliente != null && v.Cliente.Nombre.Contains(busqueda)) ||
                    (v.Observacion != null && v.Observacion.Contains(busqueda))
                );
            }

            if (desde.HasValue)
            {
                var d = desde.Value.Date;
                query = query.Where(v => v.FechaVenta >= d);
            }

            if (hasta.HasValue)
            {
                var h = hasta.Value.Date.AddDays(1); // incluir todo el día
                query = query.Where(v => v.FechaVenta < h);
            }

            var total = query.Count();

            var ventas = query
                .OrderByDescending(v => v.FechaVenta)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .Select(v => new
                {
                    v.IdVenta,
                    Cliente = v.Cliente != null ? v.Cliente.Nombre : "Sin cliente",
                    Fecha = v.FechaVenta.ToString("dd/MM/yyyy HH:mm"),
                    Total = v.Total.ToString("0.00"),
                    v.Observacion
                })
                .ToList();

            return Json(new
            {
                data = ventas,
                totalRegistros = total,
                paginaActual = pagina,
                totalPaginas = (int)Math.Ceiling((double)total / tamanoPagina)
            });
        }

        // ✅ Obtener detalle de una venta
        [HttpGet]
        public JsonResult Detalle(int id)
        {
            var venta = _context.Ventas
                .Include(v => v.Cliente)
                .FirstOrDefault(v => v.IdVenta == id);

            if (venta == null)
                return Json(new { success = false, message = "Venta no encontrada." });

            var detalles = _context.DetalleVentas
                .Include(d => d.Producto)
                .Where(d => d.IdVenta == id)
                .Select(d => new
                {
                    Producto = d.Producto != null ? d.Producto.Nombre : "Producto eliminado",
                    d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario.ToString("0.00"),
                    SubTotal = (d.Cantidad * d.PrecioUnitario).ToString("0.00")
                })
                .ToList();

            return Json(new
            {
                success = true,
                cabecera = new
                {
                    venta.IdVenta,
                    Cliente = venta.Cliente != null ? venta.Cliente.Nombre : "Sin cliente",
                    Fecha = venta.FechaVenta.ToString("dd/MM/yyyy HH:mm"),
                    Total = venta.Total.ToString("0.00"),
                    venta.Observacion
                },
                detalles
            });
        }

        [HttpPost]
        public JsonResult Registrar([FromBody] Venta venta)
        {
            using var transaccion = _context.Database.BeginTransaction();
            try
            {
                if (venta.Detalles == null || venta.Detalles.Count == 0)
                    return Json(new { success = false, message = "Debe agregar al menos un producto." });

                if (!_context.Clientes.Any(c => c.IdCliente == venta.IdCliente))
                    return Json(new { success = false, message = "Cliente no válido." });

                var detallesEntrada = venta.Detalles
                    .Select(d => new
                    {
                        d.IdProducto,
                        d.Cantidad,
                        d.PrecioUnitario,
                        SubTotal = d.Cantidad * d.PrecioUnitario
                    })
                    .ToList();

                // Limpia detalles para que EF NO los inserte automáticamente otra vez
                venta.Detalles = null;

                venta.FechaVenta = DateTime.Now;
                venta.Total = detallesEntrada.Sum(d => d.SubTotal);

                _context.Ventas.Add(venta);
                _context.SaveChanges();

                var detalles = new List<DetalleVenta>();

                foreach (var d in detallesEntrada)
                {
                    var producto = _context.Productos.Find(d.IdProducto);
                    if (producto == null)
                        throw new Exception($"El producto con ID {d.IdProducto} no existe.");

                    if (producto.StockActual < d.Cantidad)
                        throw new Exception($"Stock insuficiente para '{producto.Nombre}'.");

                    var det = new DetalleVenta
                    {
                        IdVenta = venta.IdVenta,
                        IdProducto = d.IdProducto,
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario
                    };

                    detalles.Add(det);

                    producto.StockActual -= d.Cantidad;
                    _context.Entry(producto).State = EntityState.Modified;
                }

                _context.DetalleVentas.AddRange(detalles);
                _context.SaveChanges();
                transaccion.Commit();

                return Json(new { success = true, message = "Venta registrada correctamente." });
            }
            catch (Exception ex)
            {
                transaccion.Rollback();
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpGet]
        public IActionResult BoletaPDF(int id)
        {
            var venta = _context.Ventas
                .Include(v => v.Cliente)
                .Include(v => v.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefault(v => v.IdVenta == id);

            if (venta == null)
                return Content("Venta no encontrada");

            using (var ms = new MemoryStream())
            {
                var writer = new iText.Kernel.Pdf.PdfWriter(ms);
                var pdf = new iText.Kernel.Pdf.PdfDocument(writer);
                var doc = new iText.Layout.Document(pdf);

                // =============================
                // 📌 FUENTES
                // =============================
                var fontBold = iText.Kernel.Font.PdfFontFactory
                    .CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);

                var fontNormal = iText.Kernel.Font.PdfFontFactory
                    .CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);

                // =============================
                // 🏢 ENCABEZADO EMPRESARIAL
                // =============================
                var titulo = new iText.Layout.Element.Paragraph("ElectroPerú Max  S.A.C")
                    .SetFont(fontBold)
                    .SetFontSize(18)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER);

                var ruc = new iText.Layout.Element.Paragraph("RUC: 2034546678901")
                    .SetFont(fontNormal)
                    .SetFontSize(12)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER);

                var direccion = new iText.Layout.Element.Paragraph("Av. España 379 - Trujillo, Perú")
                    .SetFont(fontNormal)
                    .SetFontSize(10)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER);

                var boletaNum = new iText.Layout.Element.Paragraph($"BOLETA DE VENTA N° B001-{venta.IdVenta:000000}")
                    .SetFont(fontBold)
                    .SetFontSize(14)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER)
                    .SetMarginTop(10);

                doc.Add(titulo);
                doc.Add(ruc);
                doc.Add(direccion);
                doc.Add(boletaNum);

                doc.Add(new iText.Layout.Element.LineSeparator(new iText.Kernel.Pdf.Canvas.Draw.SolidLine(1)));

                // =============================
                // 👤 DATOS DEL CLIENTE
                // =============================
                doc.Add(new iText.Layout.Element.Paragraph("\nCLIENTE")
                    .SetFont(fontBold)
                    .SetFontSize(12));

                doc.Add(new iText.Layout.Element.Paragraph($"Nombre: {venta.Cliente.Nombre}").SetFont(fontNormal));
                doc.Add(new iText.Layout.Element.Paragraph($"Fecha: {venta.FechaVenta:dd/MM/yyyy HH:mm}\n"));

                // =============================
                // 📋 TABLA DE DETALLE
                // =============================
                var tabla = new iText.Layout.Element.Table(new float[] { 4, 1, 2, 2 });
                tabla.SetWidth(iText.Layout.Properties.UnitValue.CreatePercentValue(100));

                // Encabezados
                tabla.AddHeaderCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph("Producto").SetFont(fontBold)));
                tabla.AddHeaderCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph("Cant.").SetFont(fontBold)));
                tabla.AddHeaderCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph("P. Unit").SetFont(fontBold)));
                tabla.AddHeaderCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph("Subtotal").SetFont(fontBold)));

                foreach (var d in venta.Detalles)
                {
                    tabla.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(d.Producto.Nombre)));
                    tabla.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(d.Cantidad.ToString())));
                    tabla.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(d.PrecioUnitario.ToString("0.00"))));
                    tabla.AddCell(new iText.Layout.Element.Cell().Add(new iText.Layout.Element.Paragraph(d.SubTotal.ToString("0.00"))));
                }

                doc.Add(tabla);

                // =============================
                // 💲 TOTAL
                // =============================
                doc.Add(new iText.Layout.Element.Paragraph($"\nTOTAL A PAGAR: S/ {venta.Total:0.00}")
                    .SetFont(fontBold)
                    .SetFontSize(14)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT));

                doc.Add(new iText.Layout.Element.LineSeparator(new iText.Kernel.Pdf.Canvas.Draw.SolidLine(1)));

                // =============================
                // 📝 PIE DE PÁGINA
                // =============================
                doc.Add(new iText.Layout.Element.Paragraph("\nGracias por su compra")
                    .SetFont(fontNormal)
                    .SetFontSize(11)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));

                doc.Add(new iText.Layout.Element.Paragraph("www.iestptrujillo.com.pe")
                    .SetFont(fontNormal)
                    .SetFontSize(10)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER));

                doc.Close();

                return File(ms.ToArray(), "application/pdf", $"Boleta_Venta_{venta.IdVenta}.pdf");
            }
        }
    }
}
