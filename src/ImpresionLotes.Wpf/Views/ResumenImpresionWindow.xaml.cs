using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.Input;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Core.Summary;
using ImpresionLotes.Wpf.Services;
using Microsoft.Win32;

namespace ImpresionLotes.Wpf.Views;

/// <summary>
/// Pantalla de resumen de impresión (RF-06, §7.2): confirmación final antes de
/// gastar papel. Muestra destino, lista final de páginas en orden, conteos y
/// avisos; permite hojear la vista previa exacta (RF-11), guardar como PDF (RF-10)
/// o imprimir ahora (RF-07).
/// </summary>
public partial class ResumenImpresionWindow : Window, INotifyPropertyChanged
{
    private readonly AppServices _servicios;
    private readonly IReadOnlyList<BatchFile> _archivos;
    private readonly PrintSummary _resumen;
    private readonly PrintOptions _opcionesPedidas;
    private List<ImpresoraDisponible> _impresoras = new();
    private ResolvedPrintOptions _resueltas = null!;
    private int _indiceVista;
    private int _solicitudVista;

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<string> Avisos { get; } = new();
    public ObservableCollection<ItemPaginaResumen> Paginas { get; } = new();
    public IReadOnlyList<string> ArchivosSinSeleccion { get; }
    public bool TieneArchivosSinSeleccion => ArchivosSinSeleccion.Count > 0;

    public record ItemPaginaResumen(int Numero, string Archivo, int Pagina);

    public ResumenImpresionWindow(AppServices servicios, PrintSummary resumen,
        IReadOnlyList<BatchFile> archivos, PrintOptions opcionesPedidas)
    {
        InitializeComponent();
        _servicios = servicios;
        _resumen = resumen;
        _archivos = archivos;
        _opcionesPedidas = opcionesPedidas;
        ArchivosSinSeleccion = archivos
            .Where(a => !a.HasSelection)
            .Select(a => a.Warning is { } motivo ? $"{a.FileName}: {motivo}" : a.FileName)
            .ToList();
        DataContext = this;

        CargarImpresoras();
        LlenarPaginas();
        var vistaPaginas = CollectionViewSource.GetDefaultView(Paginas);
        vistaPaginas.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ItemPaginaResumen.Archivo)));
        DgPaginas.ItemsSource = vistaPaginas;
        LstAvisos.ItemsSource = Avisos;
        TxtOpciones.Text = resumen.OptionsLine;
        TxtPaginas.Text = $"{resumen.TotalPrintedPages}";
        TxtHojas.Text = $"({resumen.TotalSheets} hojas de papel)";
        RefrescarAvisos();
    }

    private void CargarImpresoras()
    {
        try
        {
            _impresoras = _servicios.Impresion.Impresoras().ToList();
        }
        catch (Exception ex) when (ex is System.Printing.PrintSystemException)
        {
            // Sin servidor de impresión accesible (pruebas automáticas): seguimos
            // solo con la opción de guardar como PDF.
            _impresoras = new List<ImpresoraDisponible>();
        }

        CboImpresoras.ItemsSource = _impresoras;
        var predeterminada = _impresoras.FirstOrDefault(i => i.Nombre == _servicios.Impresion.ImpresoraPredeterminada())
                             ?? _impresoras.FirstOrDefault();
        if (predeterminada is not null)
            CboImpresoras.SelectedItem = predeterminada;
    }

    private void CboImpresoras_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (CboImpresoras.SelectedItem is not ImpresoraDisponible impresora)
            return;

        // Tabla 9: el resumen muestra las opciones efectivas que reporta la
        // impresora, no solo las pedidas.
        _resueltas = EffectiveOptionsResolver.Resolve(OpcionesPedidas(), impresora.Capacidades);
        TxtOpciones.Text = _resueltas.Effective.DuplexLabel + " · " + _resueltas.Effective.PaperLabel
            + $" · {_resueltas.Effective.Copies} {(_resueltas.Effective.Copies == 1 ? "copia" : "copias")}"
            + (_resueltas.Effective.Collate ? " · Intercalado" : " · Sin intercalar");
        RefrescarAvisos();
    }

    private PrintOptions OpcionesPedidas() => _opcionesPedidas;

    private void LlenarPaginas()
    {
        for (var i = 0; i < _resumen.JobItems.Count; i++)
        {
            var item = _resumen.JobItems[i];
            Paginas.Add(new ItemPaginaResumen(i + 1, item.FileName, item.PageNumber));
        }
    }

    private void RefrescarAvisos()
    {
        Avisos.Clear();
        foreach (var aviso in _resumen.Warnings.Where(a =>
                     a.Kind is not (SummaryWarningKind.EmptySelection or SummaryWarningKind.ExcludedByRule)))
            Avisos.Add(aviso.Message);
        if (_resueltas is not null)
            foreach (var ajuste in _resueltas.Adjustments)
                Avisos.Add(ajuste);
    }

    // ── Vista previa exacta (RF-11): hojear la concatenación de la selección ──

    private void BtnAnterior_Click(object sender, RoutedEventArgs e) => MoverVista(-1);
    private void BtnSiguiente_Click(object sender, RoutedEventArgs e) => MoverVista(+1);

    private void ResumenImpresionWindow_Loaded(object sender, RoutedEventArgs e) => MoverVista(0);

    private void DgPaginas_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (DgPaginas.SelectedItem is not ItemPaginaResumen item)
            return;

        _indiceVista = item.Numero - 1;
        MostrarVistaPrevia(item);
    }

    private void MoverVista(int delta)
    {
        if (Paginas.Count == 0)
            return;
        var indice = Math.Clamp(_indiceVista + delta, 0, Paginas.Count - 1);
        var item = Paginas[indice];
        DgPaginas.SelectedItem = item;
        DgPaginas.ScrollIntoView(item);
    }

    private void MostrarVistaPrevia(ItemPaginaResumen paginaSeleccionada)
    {
        var item = _resumen.JobItems[paginaSeleccionada.Numero - 1];
        TxtIndiceVista.Text = $"{paginaSeleccionada.Numero} de {_resumen.JobItems.Count}";
        var solicitud = Interlocked.Increment(ref _solicitudVista);
        _ = Task.Run(async () =>
        {
            var png = await _servicios.AbrirPdf(item.FilePath).RenderPageAsync(item.PageNumber, dpi: 150);
            var imagen = new BitmapImage();
            using var flujo = new MemoryStream(png);
            imagen.BeginInit();
            imagen.CacheOption = BitmapCacheOption.OnLoad;
            imagen.StreamSource = flujo;
            imagen.EndInit();
            imagen.Freeze();

            _ = Dispatcher.BeginInvoke(() =>
            {
                if (solicitud == Volatile.Read(ref _solicitudVista))
                    ImgVistaPrevia.Source = imagen;
            });
        });
    }

    // ── Acciones finales (RF-07, RF-10) ────────────────────────────────────

    [RelayCommand]
    private async Task ImprimirAhora()
    {
        if (CboImpresoras.SelectedItem is not ImpresoraDisponible impresora)
        {
            MessageBox.Show(this, "Elige una impresora de la lista para poder imprimir.",
                "Falta la impresora", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var elementos = _resumen.JobItems;
        var progreso = new Progress<int>(hechas =>
            TxtIndiceVista.Text = $"Enviando… {hechas} de {elementos.Count}");

        try
        {
            await _servicios.Impresion.ImprimirAsync(
                impresora.Nombre,
                _resumen,
                _resueltas.Effective,
                indice => RenderizarParaImpresion(elementos, indice),
                progreso);

            MessageBox.Show(this, Messages.PrintJobSent(_resumen.TotalPrintedPages),
                "Impresión enviada", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (OperationCanceledException)
        {
            MessageBox.Show(this, "Se detuvo el envío del lote. Las hojas ya salidas siguen en la impresora.",
                "Envío cancelado", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex) when (ex is IOException or System.Printing.PrintSystemException or InvalidOperationException)
        {
            MessageBox.Show(this, Messages.PrintJobFailed(impresora.Nombre, ex.Message),
                "No se pudo imprimir", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private Task<byte[]> RenderizarParaImpresion(IReadOnlyList<PrintJobItem> elementos, int indice)
    {
        var item = elementos[indice - 1];
        return _servicios.AbrirPdf(item.FilePath).RenderPageAsync(item.PageNumber, dpi: 300);
    }

    [RelayCommand]
    private void GuardarPdf()
    {
        var dialogo = new SaveFileDialog
        {
            Title = "Guardar como PDF",
            Filter = "Archivo PDF (*.pdf)|*.pdf",
            FileName = $"Lote {DateTime.Now:yyyy-MM-dd}.pdf"
        };

        if (dialogo.ShowDialog(this) != true)
            return;

        try
        {
            PdfExportService.Exportar(
                _resumen.JobItems.Select(i => (i.FilePath, i.PageNumber)),
                dialogo.FileName);

            MessageBox.Show(this, Messages.PdfExported(dialogo.FileName),
                "PDF guardado", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (IOException)
        {
            MessageBox.Show(this, "No se pudo escribir el archivo. Revisa que no esté abierto en otro programa.",
                "No se pudo guardar", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Notificar([CallerMemberName] string? nombre = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
}
