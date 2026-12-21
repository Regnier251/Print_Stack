using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Core.Summary;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.Tests;

// ── Simulaciones de los servicios y diálogos (§8.1: interfaces en Core/Presentation,
//    implementaciones de mentira aquí, sin disco ni ventanas ni PDFium). ──────────

/// <summary>Motor de PDF simulado: se registran rutas con su número de páginas.</summary>
public sealed class PdfServiceSimulado : IPdfService
{
    private readonly Dictionary<string, (int Paginas, bool Protegido)> _archivos =
        new(StringComparer.OrdinalIgnoreCase);

    public int Aperturas { get; private set; }

    public void Registrar(string ruta, int paginas, bool protegido = false) =>
        _archivos[ruta] = (paginas, protegido);

    public Task<PdfDocumentInfo> OpenAsync(string path, string? password = null, CancellationToken ct = default)
    {
        Aperturas++;

        if (!_archivos.TryGetValue(path, out var info))
            throw new IOException($"No existe el archivo simulado: {path}");

        if (info.Protegido && string.IsNullOrEmpty(password))
            throw new PdfProtectedException(path);

        return Task.FromResult(new PdfDocumentInfo { Path = path, TotalPages = info.Paginas });
    }

    public IPdfDocument OpenDocument(string path, string? password = null) =>
        new PdfDocumentSimulado(path, _archivos.TryGetValue(path, out var info) ? info.Paginas : 1);
}

/// <summary>Documento simulado: “renderiza” tres bytes, suficiente para la lógica de UI.</summary>
public sealed class PdfDocumentSimulado : IPdfDocument
{
    public PdfDocumentSimulado(string path, int totalPaginas)
    {
        Path = path;
        TotalPages = totalPaginas;
    }

    public string Path { get; }
    public int TotalPages { get; }

    public Task<byte[]> RenderThumbnailAsync(int page, int maxDimension, CancellationToken ct = default) =>
        Task.FromResult(new byte[] { 1, 2, 3 });

    public Task<byte[]> RenderPageAsync(int page, double dpi, CancellationToken ct = default) =>
        Task.FromResult(new byte[] { 4, 5, 6 });

    public void Dispose()
    {
    }
}

/// <summary>Almacén de preferencias en memoria, con valores iniciales configurables.</summary>
public sealed class AlmacenPreferenciasSimulado : IAlmacenPreferencias
{
    public AlmacenPreferenciasSimulado(Preferencias? iniciales = null) => Valores = iniciales ?? new Preferencias();

    public Preferencias Valores { get; set; }

    public int Guardadas { get; private set; }

    public void Guardar(Preferencias valores)
    {
        Valores = valores;
        Guardadas++;
    }
}

/// <summary>Caché de miniaturas que no guarda nada: siempre manda renderizar.</summary>
public sealed class CacheMiniaturasSimulado : ICacheMiniaturas
{
    public int Peticiones { get; private set; }

    public Task<byte[]> ObtenerAsync(string rutaPdf, DateTime modificado, int pagina, Func<Task<byte[]>> renderizar)
    {
        Peticiones++;
        return renderizar();
    }
}

/// <summary>
/// Diálogos simulados: registran todo lo que se muestra y contestan lo que la
/// prueba decida. Así se verifica qué ve la persona y qué contesta (RF-04).
/// </summary>
public sealed class DialogosSimulados : IDialogos
{
    /// <summary>Avisos mostrados (archivo protegido, regla sin aplicar, etc.).</summary>
    public List<string> Avisos { get; } = new();

    /// <summary>Respuestas en cola para ConfirmarSobrescribirManuales; vacío = acepta.</summary>
    public Queue<bool> RespuestasSobrescribir { get; } = new();

    /// <summary>Archivos que devuelve ElegirArchivosPdf (null = cancelado).</summary>
    public IReadOnlyList<string>? ArchivosAElegir { get; set; }

    /// <summary>Resúmenes de impresión abiertos, con archivos y opciones pedidas.</summary>
    public List<(PrintSummary Resumen, IReadOnlyList<BatchFile> Archivos, PrintOptions Opciones)> ResumenesAbiertos { get; } = new();

    public int VecesPreferencias { get; private set; }

    /// <summary>Vistas ampliadas abiertas (RF-03), con imagen y título.</summary>
    public List<(object Imagen, string Titulo)> VistasAmpliadas { get; } = new();

    public bool ConfirmarSobrescribirManuales(int archivosConMarcasManuales) =>
        RespuestasSobrescribir.Count > 0 ? RespuestasSobrescribir.Dequeue() : true;

    public void Aviso(string mensaje, string titulo) => Avisos.Add(mensaje);

    public IReadOnlyList<string>? ElegirArchivosPdf() => ArchivosAElegir;

    public void AbrirResumenImpresion(PrintSummary resumen, IReadOnlyList<BatchFile> archivos, PrintOptions opciones) =>
        ResumenesAbiertos.Add((resumen, archivos, opciones));

    public void AbrirPreferencias() => VecesPreferencias++;

    public void AbrirVistaAmpliada(object imagen, string titulo) => VistasAmpliadas.Add((imagen, titulo));
}

/// <summary>Ejecuta las acciones de UI al instante: no hay hilo de ventana en las pruebas.</summary>
public sealed class ProgramadorInmediato : IProgramadorUi
{
    public int Ejecutadas { get; private set; }

    public void EnHiloUi(Action accion)
    {
        Ejecutadas++;
        accion();
    }
}

/// <summary>“Creador de imágenes” que conserva los bytes PNG tal cual.</summary>
public sealed class CreadorMiniaturasSimulado : ICreadorMiniaturas
{
    public List<byte[]> Creadas { get; } = new();

    public object Crear(byte[] png)
    {
        Creadas.Add(png);
        return png;
    }
}

/// <summary>Servicios completos simulados, como AppServices pero sin Windows.</summary>
public sealed class ServiciosSimulados : IServiciosApp
{
    public ServiciosSimulados(
        IAlmacenPreferencias preferencias,
        IPdfService pdf,
        ICacheMiniaturas cache)
    {
        Preferencias = preferencias;
        Pdf = pdf;
        CacheMiniaturas = cache;
    }

    public IAlmacenPreferencias Preferencias { get; }
    public IPdfService Pdf { get; }
    public ICacheMiniaturas CacheMiniaturas { get; }

    public IPdfDocument AbrirPdf(string ruta, string? contrasena = null) =>
        Pdf.OpenDocument(ruta, contrasena);
}

/// <summary>
/// Escenario completo de la ventana principal: view model real + todas las
/// simulaciones. Es la misma lógica que corre en Windows, sin la ventana.
/// </summary>
public sealed class EscenarioMainWindow : IDisposable
{
    public PdfServiceSimulado Pdf { get; } = new();
    public DialogosSimulados Dialogos { get; } = new();
    public AlmacenPreferenciasSimulado Preferencias { get; }
    public CacheMiniaturasSimulado Cache { get; } = new();
    public ProgramadorInmediato Programador { get; } = new();
    public CreadorMiniaturasSimulado Creador { get; } = new();
    public MainWindowViewModel Vm { get; }

    public EscenarioMainWindow(Preferencias? preferencias = null)
    {
        Preferencias = new AlmacenPreferenciasSimulado(preferencias);
        Vm = new MainWindowViewModel(new ContextoVistas
        {
            Servicios = new ServiciosSimulados(Preferencias, Pdf, Cache),
            Dialogos = Dialogos,
            Programador = Programador,
            CreadorMiniaturas = Creador
        });
    }

    /// <summary>Registra un PDF simulado y lo agrega a la ventana principal.</summary>
    public async Task<ArchivoItemViewModel> AgregarAsync(string ruta, int paginas, bool protegido = false)
    {
        Pdf.Registrar(ruta, paginas, protegido);
        await Vm.AgregarArchivosAsync(new[] { ruta });
        return Vm.Archivos.Single(a => a.Ruta == ruta);
    }

    /// <summary>No hay recursos que liberar; permite escribir “using” en las pruebas.</summary>
    public void Dispose()
    {
    }
}
