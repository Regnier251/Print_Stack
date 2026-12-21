using System.IO;
using System.Printing;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Xps;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Core.Summary;

namespace ImpresionLotes.Wpf.Services;

/// <summary>Una impresora instalada, con su nombre visible (§6.1).</summary>
public sealed record ImpresoraDisponible(string Nombre, PrinterCapabilities Capacidades);

/// <summary>
/// Servicio de impresión (§8.1): conversa con la cola de Windows, sin abrir el
/// diálogo de impresión tradicional (RF-07). Construye el trabajo con las opciones
/// ya resueltas contra las capacidades reales de la impresora (RF-08) y reporta
/// avance para la barra de progreso.
/// </summary>
public sealed class PrintService
{
    /// <summary>Impresoras instaladas, incluidas las virtuales como “Microsoft Print to PDF”.</summary>
    public IReadOnlyList<ImpresoraDisponible> Impresoras()
    {
        var servidor = new LocalPrintServer();
        var lista = new List<ImpresoraDisponible>();
        foreach (var cola in servidor.GetPrintQueues())
            lista.Add(new ImpresoraDisponible(cola.Name, Capacidades(cola)));
        return lista;
    }

    /// <summary>Nombre de la impresora predeterminada de Windows (§6.1).</summary>
    public string ImpresoraPredeterminada() =>
        LocalPrintServer.GetDefaultPrintQueue().Name;

    private static PrinterCapabilities Capacidades(PrintQueue cola)
    {
        cola.Refresh();
        var opciones = cola.GetPrintCapabilities();

        var duplexAutomatico = opciones.DuplexingCapability.Contains(Duplexing.TwoSidedLongEdge)
                            || opciones.DuplexingCapability.Contains(Duplexing.TwoSidedShortEdge);
        var duplexManual = opciones.DuplexingCapability.Contains(Duplexing.OneSided) && !duplexAutomatico;

        var color = opciones.OutputColorCapability.Contains(OutputColor.Color);

        var papeles = new List<PaperSizeKind>();
        if (opciones.PageMediaSizeCapability.Count == 0 || ContienePapel(opciones, PageMediaSizeName.NorthAmericaLetter))
            papeles.Add(PaperSizeKind.Letter);
        if (ContienePapel(opciones, PageMediaSizeName.ISOA4))
            papeles.Add(PaperSizeKind.A4);
        if (ContienePapel(opciones, PageMediaSizeName.NorthAmericaLegal))
            papeles.Add(PaperSizeKind.Legal);
        if (papeles.Count == 0)
            papeles.Add(PaperSizeKind.Letter);

        return new PrinterCapabilities
        {
            Name = cola.Name,
            AutoDuplex = duplexAutomatico,
            ManualDuplex = duplexManual,
            Color = color,
            Papers = papeles
        };
    }

    private static bool ContienePapel(PrintCapabilities capacidades, PageMediaSizeName papel) =>
        capacidades.PageMediaSizeCapability.Any(p => p.PageMediaSizeName == papel);

    /// <summary>
    /// Envía el trabajo directamente a la impresora elegida (RF-07). Cada página del
    /// lote se dibuja —con el mismo render de PDFium que ve la persona— ya escalada
    /// al tamaño de papel elegido, y todo viaja como un documento fijo en un solo
    /// envío. Reporta avance por página para la barra de progreso, con cancelación.
    /// </summary>
    public async Task ImprimirAsync(
        string nombreImpresora,
        PrintSummary resumen,
        PrintOptions opciones,
        Func<int, Task<byte[]>> renderizarPagina,   // índice (1-based) dentro del lote → PNG
        IProgress<int>? avance = null,
        CancellationToken ct = default)
    {
        var cola = new PrintServer().GetPrintQueue(nombreImpresora)
                   ?? throw new InvalidOperationException(Messages.PrinterOffline(nombreImpresora));

        var (ancho, alto, tamanoPapel) = DimensionesPapel(opciones.Paper);
        var ticketSolicitado = new PrintTicket
        {
            Duplexing = opciones.Duplex switch
            {
                DuplexMode.LongEdge => Duplexing.TwoSidedLongEdge,
                DuplexMode.ShortEdge => Duplexing.TwoSidedShortEdge,
                _ => Duplexing.OneSided
            },
            PageMediaSize = new PageMediaSize(tamanoPapel)
        };
        var ticket = cola.MergeAndValidatePrintTicket(
            cola.DefaultPrintTicket ?? new PrintTicket(),
            ticketSolicitado).ValidatedPrintTicket;
        var areaImprimible = ObtenerAreaImprimible(cola.GetPrintCapabilities(ticket).PageImageableArea, ancho, alto);

        var documento = new FixedDocument();
        for (var i = 0; i < resumen.JobItems.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            var png = await renderizarPagina(i + 1);
            var imagen = CrearImagenFija(png, areaImprimible.Width, areaImprimible.Height);

            var pagina = new FixedPage { Width = ancho, Height = alto };
            pagina.Children.Add(imagen);
            FixedPage.SetLeft(imagen, areaImprimible.X + (areaImprimible.Width - imagen.Width) / 2);
            FixedPage.SetTop(imagen, areaImprimible.Y + (areaImprimible.Height - imagen.Height) / 2);

            var referencia = new PageContent();
            referencia.Child = pagina;
            documento.Pages.Add(referencia);

            avance?.Report(i + 1);
        }

        var escritor = PrintQueue.CreateXpsDocumentWriter(cola);
        var finalizacion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        escritor.WritingCompleted += (_, e) =>
        {
            if (e.Error is not null)
                finalizacion.TrySetException(e.Error);
            else if (e.Cancelled)
                finalizacion.TrySetCanceled();
            else
                finalizacion.TrySetResult(true);
        };
        escritor.WriteAsync(documento, ticket);
        await finalizacion.Task;
    }

    private static Rect ObtenerAreaImprimible(PageImageableArea? area, double ancho, double alto)
    {
        if (area is null || area.ExtentWidth <= 0 || area.ExtentHeight <= 0)
        {
            const double margenFallback = 0.25 * 96;
            return new Rect(margenFallback, margenFallback,
                ancho - 2 * margenFallback, alto - 2 * margenFallback);
        }

        var izquierda = Math.Clamp(area.OriginWidth, 0, ancho);
        var arriba = Math.Clamp(area.OriginHeight, 0, alto);
        var imprimibleAncho = Math.Clamp(area.ExtentWidth, 0, ancho - izquierda);
        var imprimibleAlto = Math.Clamp(area.ExtentHeight, 0, alto - arriba);
        if (imprimibleAncho <= 0 || imprimibleAlto <= 0)
        {
            const double margenFallback = 0.25 * 96;
            return new Rect(margenFallback, margenFallback,
                ancho - 2 * margenFallback, alto - 2 * margenFallback);
        }

        return new Rect(izquierda, arriba, imprimibleAncho, imprimibleAlto);
    }

    private static (double Ancho, double Alto, PageMediaSizeName Papel) DimensionesPapel(PaperSizeKind papel) =>
        papel switch
        {
            PaperSizeKind.A4 => (210 / 25.4 * 96, 297 / 25.4 * 96, PageMediaSizeName.ISOA4),
            PaperSizeKind.Legal => (8.5 * 96, 14 * 96, PageMediaSizeName.NorthAmericaLegal),
            _ => (8.5 * 96, 11 * 96, PageMediaSizeName.NorthAmericaLetter)
        };

    private static System.Windows.Controls.Image CrearImagenFija(byte[] png, double ancho, double alto)
    {
        var bitmap = new System.Windows.Media.Imaging.BitmapImage();
        using var flujo = new MemoryStream(png);
        bitmap.BeginInit();
        bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
        bitmap.StreamSource = flujo;
        bitmap.EndInit();
        bitmap.Freeze();

        return new System.Windows.Controls.Image
        {
            Source = bitmap,
            Width = ancho,
            Height = alto,
            Stretch = System.Windows.Media.Stretch.Uniform   // “ajustar a la página” (§6.5)
        };
    }
}
