using System.IO;
using System.Windows;
using System.Windows.Input;
using ImpresionLotes.Presentation;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Wpf;

/// <summary>
/// Ventana principal (§7.1): una sola pantalla para agregar, revisar e imprimir.
/// El code-behind se limita a lo genuinamente de vista: arrastres, diálogo de
/// archivos y clics de miniaturas; la lógica vive en el view model.
/// </summary>
public partial class MainWindow : Window
{
    private MainWindowViewModel Vm => (MainWindowViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();

        // Cableado explícito: los view models reciben interfaces, la ventana
        // aporta las implementaciones Windows (§8.1).
        var dialogos = new DialogosWpf(this, App.Servicios);
        var vm = new MainWindowViewModel(new ContextoVistas
        {
            Servicios = App.Servicios,
            Dialogos = dialogos,
            Programador = new ProgramadorWpf(),
            CreadorMiniaturas = new CreadorMiniaturasWpf()
        });
        DataContext = vm;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => Vm.CargarPreferencias();

    // ── Arrastrar y soltar (RF-01) ─────────────────────────────────────────

    private void ZonaArrastre_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void ZonaArrastre_DragLeave(object sender, DragEventArgs e) => e.Handled = true;

    private void ZonaArrastre_DragDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] rutas)
            return;

        // Se aceptan PDF sueltos y carpetas completas de las que se extraen los PDF (RF-01).
        var pdfs = new List<string>();
        foreach (var ruta in rutas)
        {
            if (Directory.Exists(ruta))
                pdfs.AddRange(Directory.EnumerateFiles(ruta, "*.pdf", SearchOption.TopDirectoryOnly));
            else if (string.Equals(Path.GetExtension(ruta), ".pdf", StringComparison.OrdinalIgnoreCase))
                pdfs.Add(ruta);
        }

        Vm.AgregarArchivos(pdfs);
        e.Handled = true;
    }

    // ── Miniaturas (RF-03) ─────────────────────────────────────────────────

    /// <summary>Un clic marca o desmarca la página; un doble clic abre la vista ampliada.</summary>
    private void Miniatura_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PaginaViewModel pagina })
        {
            if (e.ClickCount == 2)
                pagina.AbrirVistaAmpliada();
            else
                pagina.AlternarMarca();
            e.Handled = true;
        }
    }
}
