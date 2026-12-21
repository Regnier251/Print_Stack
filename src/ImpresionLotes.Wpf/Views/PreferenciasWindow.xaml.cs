using System.Windows;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Presentation;
using ImpresionLotes.Wpf.Services;

namespace ImpresionLotes.Wpf.Views;

/// <summary>
/// Pantalla de preferencias (§7.3): la regla automática al agregar archivos, el
/// doble cara preferido, el tamaño de papel y la confirmación final.
/// </summary>
public partial class PreferenciasWindow : Window
{
    private readonly IAlmacenPreferencias _almacen;

    public PreferenciasWindow(AppServices servicios)
    {
        InitializeComponent();
        _almacen = servicios.Preferencias;
        Owner = null!;

        var p = _almacen.Valores;
        ChkReglaAutomatica.IsChecked = p.ReglaAutomatica;
        CajaN.Text = p.ReglaAutomaticaN.ToString();
        ChkVerConfirmacion.IsChecked = p.VerConfirmacionFinal;

        CboDobleCara.ItemsSource = new[]
        {
            "Una cara",
            "Doble cara (borde largo)",
            "Doble cara (borde corto)"
        };
        CboDobleCara.SelectedIndex = (int)p.DuplexPreferido;

        CboPapel.ItemsSource = new[]
        {
            "Carta (21.6 × 27.9 cm)",
            "A4 (21.0 × 29.7 cm)",
            "Oficio"
        };
        CboPapel.SelectedIndex = (int)p.PapelPreferido;
    }

    private void BtnGuardar_Click(object sender, RoutedEventArgs e)
    {
        var n = int.TryParse(CajaN.Text, out var leido) && leido >= 1 ? leido : 2;

        _almacen.Guardar(_almacen.Valores with
        {
            ReglaAutomatica = ChkReglaAutomatica.IsChecked == true,
            ReglaAutomaticaN = n,
            DuplexPreferido = (DuplexMode)CboDobleCara.SelectedIndex,
            PapelPreferido = (PaperSizeKind)CboPapel.SelectedIndex,
            VerConfirmacionFinal = ChkVerConfirmacion.IsChecked == true
        });

        Close();
    }
}
