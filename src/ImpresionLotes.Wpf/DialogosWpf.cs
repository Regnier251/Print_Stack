using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Summary;
using ImpresionLotes.Presentation;
using ImpresionLotes.Wpf.Services;
using ImpresionLotes.Wpf.Views;
using Microsoft.Win32;

namespace ImpresionLotes.Wpf;

/// <summary>
/// Implementación Windows de <see cref="IDialogos"/>: cada método abre la ventana
/// o el mensaje real, con botones en español de México (RNF-09). Los view models
/// no conocen ninguna de estas ventanas.
/// </summary>
public sealed class DialogosWpf : IDialogos
{
    private readonly Window _propietaria;
    private readonly AppServices _servicios;

    public DialogosWpf(Window propietaria, AppServices servicios)
    {
        _propietaria = propietaria;
        _servicios = servicios;
    }

    public bool ConfirmarSobrescribirManuales(int archivosConMarcasManuales) =>
        MessageBox.Show(
            _propietaria,
            Messages.ManualSelectionsWouldBeOverwritten(archivosConMarcasManuales),
            "Hay marcas manuales",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question) == MessageBoxResult.Yes;

    public void Aviso(string mensaje, string titulo) =>
        MessageBox.Show(_propietaria, mensaje, titulo, MessageBoxButton.OK, MessageBoxImage.Warning);

    public IReadOnlyList<string>? ElegirArchivosPdf()
    {
        var dialogo = new OpenFileDialog
        {
            Title = "Elegir archivos PDF",
            Filter = "Archivos PDF (*.pdf)|*.pdf",
            Multiselect = true
        };

        return dialogo.ShowDialog(_propietaria) == true ? dialogo.FileNames.ToList() : null;
    }

    public void AbrirResumenImpresion(PrintSummary resumen, IReadOnlyList<BatchFile> archivos, PrintOptions opciones)
    {
        var ventana = new ResumenImpresionWindow(_servicios, resumen, archivos, opciones)
        {
            Owner = _propietaria
        };
        ventana.ShowDialog();
    }

    public void AbrirPreferencias()
    {
        var ventana = new PreferenciasWindow(_servicios) { Owner = _propietaria };
        ventana.ShowDialog();
    }

    public void AbrirVistaAmpliada(object imagen, string titulo)
    {
        if (imagen is not BitmapImage mapa)
            return;

        var ventana = new VistaAmpliadaWindow(mapa, titulo)
        {
            Owner = System.Windows.Application.Current?.MainWindow
        };
        ventana.Show();
    }
}

/// <summary>
/// Ejecuta acciones en el hilo de la interfaz vía el despachador de WPF; las
/// miniaturas se dibujan en segundo plano y se publican sin congelar la ventana.
/// </summary>
public sealed class ProgramadorWpf : IProgramadorUi
{
    public void EnHiloUi(Action accion) =>
        _ = System.Windows.Application.Current?.Dispatcher?.BeginInvoke(accion);
}

/// <summary>Convierte el PNG del render en un BitmapImage congelado, listo para la UI.</summary>
public sealed class CreadorMiniaturasWpf : ICreadorMiniaturas
{
    public object Crear(byte[] png)
    {
        var imagen = new BitmapImage();
        using (var flujo = new MemoryStream(png))
        {
            imagen.BeginInit();
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.StreamSource = flujo;
            imagen.EndInit();
        }
        imagen.Freeze();
        return imagen;
    }
}
