using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.ViewModels;

/// <summary>
/// Una miniatura numerada (RF-03): un clic marca o desmarca la página para
/// impresión, con palometa verde y realce de borde; el doble clic abre la vista
/// ampliada. La miniatura se genera en segundo plano y con caché.
/// La imagen en sí es opaca (object): WPF le asigna un BitmapImage congelado y
/// las pruebas pueden ver los bytes sin depender de Windows.
/// </summary>
public partial class PaginaViewModel : ObservableObject
{
    private readonly ArchivoItemViewModel _archivo;
    private readonly int _numero;
    private readonly ContextoVistas _ui;
    private IPdfDocument? _documento;

    public int Numero => _numero;

    /// <summary>Etiqueta visible: “Página 3”.</summary>
    public string Etiqueta => $"Página {_numero}";

    [ObservableProperty] private object? _miniatura;
    [ObservableProperty] private bool _marcada;

    public PaginaViewModel(ArchivoItemViewModel archivo, int numero, ContextoVistas ui)
    {
        _archivo = archivo;
        _numero = numero;
        _ui = ui;
    }

    /// <summary>Marca o desmarca la página para impresión.</summary>
    public void AlternarMarca()
    {
        if (Marcada)
            _archivo.Modelo.DeselectPage(_numero);
        else
            _archivo.Modelo.SelectPage(_numero, SelectionOrigin.Manual);

        RefrescarMarca();
        _archivo.PaginaCambio();
    }

    /// <summary>Sincroniza la marca visible con el modelo (por ejemplo, tras una regla).</summary>
    public void RefrescarMarca() =>
        Marcada = _archivo.Modelo.SelectedPages.Contains(_numero);

    /// <summary>
    /// Carga la miniatura en segundo plano y con caché (RNF-02): la ventana nunca
    /// se congela mientras se dibujan.
    /// </summary>
    public void CargarMiniatura()
    {
        if (Miniatura is not null)
            return;

        _ = Task.Run(async () =>
        {
            var bytes = await _ui.Servicios.CacheMiniaturas.ObtenerAsync(
                _archivo.Ruta, File.GetLastWriteTimeUtc(_archivo.Ruta), _numero,
                RenderizarAsync);

            var imagen = _ui.CreadorMiniaturas.Crear(bytes);
            _ui.Programador.EnHiloUi(() => Miniatura = imagen);
        });
    }

    private async Task<byte[]> RenderizarAsync()
    {
        _documento ??= _ui.Servicios.AbrirPdf(_archivo.Ruta);
        await _rendimiento.WaitAsync();
        try
        {
            return await _documento.RenderThumbnailAsync(_numero, maxDimension: 192);
        }
        finally
        {
            _rendimiento.Release();
        }
    }

    /// <summary>Vista ampliada de la página al hacer doble clic (RF-03).</summary>
    public void AbrirVistaAmpliada()
    {
        _ = Task.Run(async () =>
        {
            _documento ??= _ui.Servicios.AbrirPdf(_archivo.Ruta);
            await _rendimiento.WaitAsync();
            byte[] bytes;
            try
            {
                bytes = await _documento.RenderThumbnailAsync(_numero, maxDimension: 1400);
            }
            finally
            {
                _rendimiento.Release();
            }

            var imagen = _ui.CreadorMiniaturas.Crear(bytes);
            _ui.Programador.EnHiloUi(() =>
                _ui.Dialogos.AbrirVistaAmpliada(imagen, $"{_archivo.Nombre} · {Etiqueta}"));
        });
    }

    // Un semáforo por vista de página evita renderizar en paralelo sobre el mismo
    // documento PDFium, que no es seguro para subprocesos.
    private readonly SemaphoreSlim _rendimiento = new(1, 1);
}
