using System.IO;
using ImpresionLotes.Core.Services;
using PDFtoImage;
using SkiaSharp;

namespace ImpresionLotes.Wpf.Services;

/// <summary>
/// Implementación del servicio de PDF sobre PDFium (§8.1), el mismo motor que usan
/// millones de navegadores al mostrar PDFs, lo que garantiza fidelidad de render:
/// abrir archivos, contar páginas y dibujar páginas como imagen para miniaturas,
/// vista previa e impresión (RF-11: lo que se ve es lo que se imprime).
/// La API de PDFium no es segura para subprocesos: los accesos se serializan.
/// </summary>
public sealed class PdfiumPdfService : IPdfService, IDisposable
{
    private readonly object _candado = new();

    public Task<PdfDocumentInfo> OpenAsync(string path, string? password = null, CancellationToken ct = default)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException(path);

        return Task.Run(() =>
        {
            var bytes = File.ReadAllBytes(path);
            lock (_candado)
            {
                try
                {
                    var total = Conversion.GetPageCount(bytes, password);
                    return new PdfDocumentInfo { Path = path, TotalPages = total };
                }
                catch (Exception ex) when (ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase))
                {
                    throw new PdfProtectedException(path);
                }
            }
        }, ct);
    }

    public IPdfDocument OpenDocument(string path, string? password = null) =>
        new PdfiumDocument(path, password, _candado);

    public void Dispose() { }

    private sealed class PdfiumDocument : IPdfDocument
    {
        private readonly byte[] _bytes;
        private readonly string? _password;
        private readonly object _candado;
        private bool _liberado;

        public PdfiumDocument(string path, string? password, object candado)
        {
            Path = path;
            _bytes = File.ReadAllBytes(path);
            _password = password;
            _candado = candado;
        }

        public string Path { get; }

        public int TotalPages
        {
            get
            {
                lock (_candado)
                    return Conversion.GetPageCount(_bytes, _password);
            }
        }

        public Task<byte[]> RenderThumbnailAsync(int page, int maxDimension, CancellationToken ct = default) =>
            Task.Run(() => Render(page, dpi: 0, maxDimension), ct);

        public Task<byte[]> RenderPageAsync(int page, double dpi, CancellationToken ct = default) =>
            Task.Run(() => Render(page, (int)dpi, maxDimension: 0), ct);

        /// <summary>
        /// Dibuja la página a PNG. Con dpi > 0 se usa la resolución pedida (impresión
        /// y vista previa); si no, se escala para que la cara mayor mida maxDimension
        /// píxeles (miniaturas, RF-03). PDFtoImage es 0-based; la app es 1-based.
        /// </summary>
        private byte[] Render(int page, int dpi, int maxDimension)
        {
            lock (_candado)
            {
                if (_liberado)
                    throw new ObjectDisposedException(nameof(PdfiumDocument));

                var total = Conversion.GetPageCount(_bytes, _password);
                if (page < 1 || page > total)
                    throw new ArgumentOutOfRangeException(nameof(page), $"La página {page} no existe: el archivo tiene {total}.");

                RenderOptions opciones;
                if (dpi > 0)
                {
                    opciones = new RenderOptions(Dpi: dpi, WithAnnotations: true);
                }
                else
                {
                    var tam = Conversion.GetPageSize(_bytes, page - 1, _password);
                    var escala = Math.Min(
                        maxDimension / Math.Max(1f, tam.Width),
                        maxDimension / Math.Max(1f, tam.Height));
                    opciones = new RenderOptions(
                        Width: Math.Max(1, (int)(tam.Width * escala)),
                        Height: Math.Max(1, (int)(tam.Height * escala)),
                        WithAnnotations: true);
                }

                using var flujo = new MemoryStream();
                Conversion.SavePng(flujo, _bytes, page - 1, _password, opciones);
                return flujo.ToArray();
            }
        }

        public void Dispose()
        {
            lock (_candado)
                _liberado = true;
        }
    }
}
