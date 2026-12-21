using System.Windows;
using System.Windows.Media.Imaging;

namespace ImpresionLotes.Wpf.Views;

/// <summary>Vista ampliada de una página, para confirmar el contenido (RF-03).</summary>
public partial class VistaAmpliadaWindow : Window
{
    public VistaAmpliadaWindow(BitmapImage imagen, string titulo)
    {
        InitializeComponent();
        Title = titulo;
        ImgPagina.Source = imagen;
    }
}
