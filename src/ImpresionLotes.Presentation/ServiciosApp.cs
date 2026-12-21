using ImpresionLotes.Core.Services;

namespace ImpresionLotes.Presentation;

/// <summary>
/// Caché de miniaturas en disco (§8.3): devuelve el PNG de una página, de la caché
/// si existe o renderizándolo si no. Abstraída para que los view models se puedan
/// probar sin disco ni PDFium.
/// </summary>
public interface ICacheMiniaturas
{
    Task<byte[]> ObtenerAsync(string rutaPdf, DateTime modificado, int pagina, Func<Task<byte[]>> renderizar);
}

/// <summary>
/// Los servicios que consumen los view models (tabla 6 de §8.1), vistos como
/// interfaces: preferencias, lotes, caché de miniaturas y el motor de PDF. La
/// aplicación real los implementa en un solo lugar (AppServices); las pruebas,
/// con simulaciones.
/// </summary>
public interface IServiciosApp
{
    IAlmacenPreferencias Preferencias { get; }

    ICacheMiniaturas CacheMiniaturas { get; }

    IPdfService Pdf { get; }

    /// <summary>Abre un documento para render; la implementación real comparte la misma instancia del motor.</summary>
    IPdfDocument AbrirPdf(string ruta, string? contrasena = null);
}
