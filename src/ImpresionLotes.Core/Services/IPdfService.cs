namespace ImpresionLotes.Core.Services;

/// <summary>Información de un PDF abierto con éxito (RF-01).</summary>
public sealed record PdfDocumentInfo
{
    public required string Path { get; init; }
    public required int TotalPages { get; init; }
}

/// <summary>
/// Abstracción del motor de PDF (§8.1: PDFium vía PdfiumViewer en Windows).
/// Vive en Core para que la lógica y las pruebas puedan usar implementaciones
/// simuladas sin binarios nativos; la implementación real viaja en el proyecto WPF.
/// Todo lo que se ve (miniaturas, vista previa) y todo lo que se imprime sale del
/// mismo render: lo que se ve es lo que se imprime (RF-11, §8.2).
/// </summary>
public interface IPdfService
{
    /// <summary>Abre un PDF y devuelve su conteo exacto de páginas. Lanza <see cref="PdfProtectedException"/> si pide contraseña.</summary>
    Task<PdfDocumentInfo> OpenAsync(string path, string? password = null, CancellationToken ct = default);

    /// <summary>Abre un documento para renderizar y extraer páginas.</summary>
    IPdfDocument OpenDocument(string path, string? password = null);
}

/// <summary>Un documento PDF abierto. Se debe liberar con <see cref="Dispose"/>.</summary>
public interface IPdfDocument : IDisposable
{
    string Path { get; }
    int TotalPages { get; }

    /// <summary>Renderiza una miniatura (PNG) con la cara mayor acotada a <paramref name="maxDimension"/> píxeles (RF-03).</summary>
    Task<byte[]> RenderThumbnailAsync(int page, int maxDimension, CancellationToken ct = default);

    /// <summary>Renderiza la página completa a la resolución dada, para impresión y vista previa exacta (RF-11).</summary>
    Task<byte[]> RenderPageAsync(int page, double dpi, CancellationToken ct = default);
}

/// <summary>El PDF está protegido con contraseña y no se abrió (RF-01: se ofrece escribirla o excluirlo).</summary>
public sealed class PdfProtectedException : Exception
{
    public string Path { get; }

    public PdfProtectedException(string path) : base(Messages.FileProtected(System.IO.Path.GetFileName(path)))
        => Path = path;
}
