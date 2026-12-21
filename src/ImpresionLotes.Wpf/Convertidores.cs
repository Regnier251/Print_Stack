using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace ImpresionLotes.Wpf;

/// <summary>Convierte boleanos a Visibility (visible u oculto).</summary>
public sealed class BoolAVisibilidad : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Visible;
}

/// <summary>Convierte boleanos a Visibility invertido.</summary>
public sealed class BoolAVisibilidadInversa : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Collapsed;
}

/// <summary>
/// Realce de borde de la miniatura: palomeada → borde verde grueso (confirmación
/// visual de RF-03); sin marcar → borde gris delgado.
/// </summary>
public sealed class BoolABorde : IValueConverter
{
    private static readonly Brush Verde = new SolidColorBrush(Color.FromRgb(0x1E, 0x8E, 0x3E));
    private static readonly Brush Gris = new SolidColorBrush(Color.FromRgb(0xD0, 0xD0, 0xD0));

    static BoolABorde()
    {
        Verde.Freeze();
        Gris.Freeze();
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Verde : Gris;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
