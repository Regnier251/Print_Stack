using System.IO;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Presentation;
using ImpresionLotes.Wpf.Services;

namespace ImpresionLotes.Wpf;

/// <summary>
/// Contenedor de servicios simple y explícito (§8.1, tabla 6). Sin bibliotecas de
/// inyección de dependencias: todo se construye aquí, en un solo lugar legible.
/// Implementa <see cref="IServiciosApp"/> para que los view models —que viven en
/// ImpresionLotes.Presentation y se prueban con xUnit— consuman solo interfaces.
/// </summary>
public sealed class AppServices : IServiciosApp, IDisposable
{
    public IAlmacenPreferencias Preferencias { get; }

    /// <summary>Solo lo necesita la pantalla de resumen; no forma parte de la interfaz probada.</summary>
    public PrintService Impresion { get; }

    public ICacheMiniaturas CacheMiniaturas { get; }

    private readonly PdfiumPdfService _pdf = new();

    public IPdfService Pdf => _pdf;

    /// <summary>Abre documentos para render; la propiedad PDF está protegida para UI.</summary>
    public IPdfDocument AbrirPdf(string ruta, string? contrasena = null) => _pdf.OpenDocument(ruta, contrasena);

    public AppServices()
    {
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ImpresionLotes");

        Preferencias = new PreferencesStore(Path.Combine(baseDir, "preferencias.json"));
        CacheMiniaturas = new ThumbnailCache(Path.Combine(baseDir, "cache-miniaturas"), cuotaBytes: 200 * 1024 * 1024);
        Impresion = new PrintService();
    }

    public void Dispose()
    {
        _pdf.Dispose();
        (CacheMiniaturas as IDisposable)?.Dispose();
    }
}
