using System.Globalization;
using System.Windows;
using ImpresionLotes.Wpf.Services;

namespace ImpresionLotes.Wpf;

/// <summary>
/// Punto de entrada de la aplicación. Cablea los servicios y fija la cultura
/// es-MX para que fechas y unidades se muestren como en México (RNF-09).
/// </summary>
public partial class App : Application
{
    public static AppServices Servicios { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var cultura = new CultureInfo("es-MX");
        Thread.CurrentThread.CurrentCulture = cultura;
        Thread.CurrentThread.CurrentUICulture = cultura;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("es-MX")));

        Servicios = new AppServices();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Servicios?.Dispose();
        base.OnExit(e);
    }
}
