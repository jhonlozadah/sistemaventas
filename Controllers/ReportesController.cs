using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;

namespace Inventario.Controllers
{
    public class ReportesController : Controller
    {
        private readonly InventarioContext _context;

        public ReportesController(InventarioContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public JsonResult Resumen(string tipo = "hoy", DateTime? desde = null, DateTime? hasta = null)
        {
            DateTime inicio, fin;
            var hoy = DateTime.Today;

            switch ((tipo ?? "hoy").ToLower())
            {
                case "semana":
                    inicio = hoy.AddDays(-6);
                    fin = hoy.AddDays(1);
                    break;

                case "mes":
                    inicio = new DateTime(hoy.Year, hoy.Month, 1);
                    fin = inicio.AddMonths(1);
                    break;

                case "rango":
                    if (desde == null || hasta == null)
                        return Json(new { success = false, message = "Debe seleccionar el rango de fechas." });

                    inicio = desde.Value.Date;
                    fin = hasta.Value.Date.AddDays(1);
                    break;

                default:
                    inicio = hoy;
                    fin = hoy.AddDays(1);
                    break;
            }

            var ventasQuery = _context.Ventas
                .Where(v => v.FechaVenta >= inicio && v.FechaVenta < fin);

            var total = ventasQuery.Sum(v => (decimal?)v.Total) ?? 0m;
            var cantidad = ventasQuery.Count();
            var promedio = cantidad > 0 ? total / cantidad : 0m;

            var detalle = ventasQuery
                .GroupBy(v => v.FechaVenta.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Fecha = g.Key,
                    Total = g.Sum(x => x.Total),
                    Cantidad = g.Count()
                })
                .ToList();

            var detalleJson = detalle.Select(d => new
            {
                fecha = d.Fecha.ToString("dd/MM/yyyy"),
                total = d.Total.ToString("0.00"),
                cantidad = d.Cantidad
            });

            return Json(new
            {
                success = true,
                resumen = new
                {
                    total = total.ToString("0.00"),
                    cantidad,
                    promedio = promedio.ToString("0.00")
                },
                detalle = detalleJson
            });
        }
        [HttpGet]
        public IActionResult ReportePDF(string tipo = "hoy", DateTime? desde = null, DateTime? hasta = null)
        {
            DateTime inicio, fin;
            var hoy = DateTime.Today;
            string descripcionPeriodo;

            switch ((tipo ?? "hoy").ToLower())
            {
                case "semana":
                    inicio = hoy.AddDays(-6);
                    fin = hoy.AddDays(1);
                    descripcionPeriodo = $"Últimos 7 días (del {inicio:dd/MM/yyyy} al {hoy:dd/MM/yyyy})";
                    break;

                case "mes":
                    inicio = new DateTime(hoy.Year, hoy.Month, 1);
                    fin = inicio.AddMonths(1);
                    descripcionPeriodo = $"Mes actual ({inicio:MM/yyyy})";
                    break;

                case "rango":
                    if (desde == null || hasta == null)
                        return Content("Debe seleccionar un rango de fechas válido.");

                    inicio = desde.Value.Date;
                    fin = hasta.Value.Date.AddDays(1);
                    descripcionPeriodo = $"Del {desde.Value:dd/MM/yyyy} al {hasta.Value:dd/MM/yyyy}";
                    break;

                default:
                    inicio = hoy;
                    fin = hoy.AddDays(1);
                    descripcionPeriodo = $"Hoy ({hoy:dd/MM/yyyy})";
                    break;
            }

            var ventasQuery = _context.Ventas
                .Where(v => v.FechaVenta >= inicio && v.FechaVenta < fin);

            var total = ventasQuery.Sum(v => (decimal?)v.Total) ?? 0m;
            var cantidad = ventasQuery.Count();
            var promedio = cantidad > 0 ? total / cantidad : 0m;

            var detalle = ventasQuery
                .GroupBy(v => v.FechaVenta.Date)
                .OrderBy(g => g.Key)
                .Select(g => new
                {
                    Fecha = g.Key,
                    Total = g.Sum(x => x.Total),
                    Cantidad = g.Count()
                })
                .ToList();

            using (var ms = new MemoryStream())
            {
                var writer = new PdfWriter(ms);
                var pdf = new PdfDocument(writer);
                var doc = new Document(pdf);

                // Fuentes
                var font = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);
                var fontBold = iText.Kernel.Font.PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA_BOLD);

                doc.SetFont(font);

                doc.Add(new Paragraph("REPORTE DE VENTAS")
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER)
                    .SetFont(fontBold)
                    .SetFontSize(18)
                );

                doc.Add(new Paragraph(descripcionPeriodo)
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER)
                    .SetFontSize(11)
                );

                doc.Add(new Paragraph($"Generado: {DateTime.Now:dd/MM/yyyy HH:mm}")
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER)
                    .SetFontSize(10)
                    .SetFontColor(iText.Kernel.Colors.ColorConstants.GRAY)
                );

                // Línea separadora
                doc.Add(new Paragraph("\n────────────────────────────────────────\n")
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER)
                );

                // ======= RESUMEN =======
                doc.Add(new Paragraph($"Total vendido: S/ {total:0.00}")
                    .SetFontSize(12)
                );
                doc.Add(new Paragraph($"Cantidad de ventas: {cantidad}")
                    .SetFontSize(12)
                );
                doc.Add(new Paragraph($"Ticket promedio: S/ {promedio:0.00}")
                    .SetFontSize(12)
                );

                doc.Add(new Paragraph("\n"));

                // ======= TABLA DETALLADA =======
                var table = new Table(new float[] { 3, 2, 3 }).UseAllAvailableWidth();

                // Encabezados estilizados
                table.AddHeaderCell(new Cell().Add(new Paragraph("Fecha").SetFont(fontBold)));
                table.AddHeaderCell(new Cell().Add(new Paragraph("N° Ventas").SetFont(fontBold)));
                table.AddHeaderCell(new Cell().Add(new Paragraph("Total (S/.)").SetFont(fontBold)));

                if (detalle.Count == 0)
                {
                    table.AddCell("Sin registros");
                    table.AddCell("-");
                    table.AddCell("-");
                }
                else
                {
                    foreach (var d in detalle)
                    {
                        table.AddCell(d.Fecha.ToString("dd/MM/yyyy"));
                        table.AddCell(d.Cantidad.ToString());
                        table.AddCell(d.Total.ToString("0.00"));
                    }
                }

                doc.Add(table);

                doc.Add(new Paragraph($"\nTotal general del periodo: S/ {total:0.00}")
                    .SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT)
                    .SetFont(fontBold)
                    .SetFontSize(13)
                );

                doc.Close();

                string fileName = $"Reporte_Ventas_{tipo}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
                return File(ms.ToArray(), "application/pdf", fileName);
            }
        }

    }
}
