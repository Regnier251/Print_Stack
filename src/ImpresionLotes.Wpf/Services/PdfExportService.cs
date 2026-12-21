using System.IO;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace ImpresionLotes.Wpf.Services;

/// <summary>
/// Exportación de la selección a un solo PDF combinado (RF-10), en el mismo orden
/// que tendría la impresión. Mismo contenido y orden que lo que se enviaría a la
/// impresora local; sirve para llevar el lote a una copiadora, enviarlo por correo
/// o archivarlo, y es la base de la vista previa exacta (RF-11).
/// </summary>
public static class PdfExportService
{
    public static void Exportar(IEnumerable<(string Ruta, int Pagina)> paginasEnOrden, string destino)
    {
        using var combinado = new PdfDocument();

        // Una entrada por página en orden de impresión: el documento final es la
        // concatenación de las páginas seleccionadas, en orden (RF-11).
        foreach (var (ruta, pagina) in paginasEnOrden)
        {
            // Abrir en modo importación: nunca se modifica el archivo original.
            using var origen = PdfReader.Open(ruta, PdfDocumentOpenMode.Import);
            if (pagina >= 1 && pagina <= origen.PageCount)
                combinado.AddPage(origen.Pages[pagina - 1]);
        }

        combinado.Save(destino);
    }
}
