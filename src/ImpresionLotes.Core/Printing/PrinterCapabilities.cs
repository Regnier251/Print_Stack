using ImpresionLotes.Core.Models;

namespace ImpresionLotes.Core.Printing;

/// <summary>
/// Capacidades reales de una impresora, tal como las reporta su controlador (RF-08).
/// La aplicación solo muestra las opciones que de verdad están disponibles.
/// </summary>
public sealed record PrinterCapabilities
{
    public required string Name { get; init; }

    /// <summary>Doble cara automático (§6.4). Si es falso, la opción no se ofrece o se desactiva con explicación.</summary>
    public bool AutoDuplex { get; init; }

    /// <summary>Doble cara manual: la aplicación lo indica y guía el volteo (§6.4).</summary>
    public bool ManualDuplex { get; init; }

    /// <summary>Impresión a color (§6.6).</summary>
    public bool Color { get; init; }

    /// <summary>Tamaños de papel aceptados (§6.5).</summary>
    public required IReadOnlyList<PaperSizeKind> Papers { get; init; }

    /// <summary>Una impresora genérica a una cara, Carta, sin color (para pruebas).</summary>
    public static PrinterCapabilities BasicOneSide(string name = "Impresora de oficina") =>
        new() { Name = name, AutoDuplex = false, ManualDuplex = false, Color = false, Papers = new[] { PaperSizeKind.Letter } };
}

/// <summary>Opciones ya ajustadas a lo que la impresora soporta de verdad (riesgo de la tabla 9: controladores).</summary>
public sealed record ResolvedPrintOptions
{
    /// <summary>Opciones efectivas: estas viajan al trabajo y estas se muestran en el resumen.</summary>
    public required PrintOptions Effective { get; init; }

    /// <summary>Capacidades consideradas.</summary>
    public required PrinterCapabilities Printer { get; init; }

    /// <summary>Avisos en español de México por cada ajuste realizado (qué pasó, qué significa, qué hacer).</summary>
    public required IReadOnlyList<string> Adjustments { get; init; }
}

/// <summary>
/// Ajusta las opciones pedidas a las capacidades reales de la impresora (RF-08 y
/// mitigación de la tabla 9: “el resumen muestra las opciones efectivas que reporta
/// la impresora, no solo las pedidas”).
/// </summary>
public static class EffectiveOptionsResolver
{
    public static ResolvedPrintOptions Resolve(PrintOptions requested, PrinterCapabilities printer)
    {
        var efectivas = requested;
        var avisos = new List<string>();

        // Doble cara: solo se respeta con soporte automático (§6.4).
        if (requested.Duplex != DuplexMode.None && !printer.AutoDuplex)
        {
            efectivas = efectivas with { Duplex = DuplexMode.None };
            avisos.Add(Messages.PrinterNoAutoDuplex(printer.Name));
        }

        // Color: sin soporte a color, se cae a escala de grises (§6.6).
        if (!printer.Color &&
            requested.Color is ColorMode.Color or ColorMode.Auto)
        {
            efectivas = efectivas with { Color = ColorMode.Grayscale };
            avisos.Add(Messages.PrinterNoColor(printer.Name));
        }

        // Tamaño de papel: si la impresora no lo tiene, se usa el mejor disponible (§6.5).
        if (!printer.Papers.Contains(efectivas.Paper))
        {
            var pedida = efectivas.PaperLabel;
            var respaldo = printer.Papers.Contains(PaperSizeKind.Letter)
                ? PaperSizeKind.Letter
                : printer.Papers.FirstOrDefault(PaperSizeKind.Letter);
            efectivas = efectivas with { Paper = respaldo };
            avisos.Add(Messages.PrinterPaperNotSupported(printer.Name, pedida, LabelOf(respaldo)));
        }

        var copias = Math.Max(1, efectivas.Copies);
        if (copias != efectivas.Copies)
            efectivas = efectivas with { Copies = copias };

        return new ResolvedPrintOptions
        {
            Effective = efectivas,
            Printer = printer,
            Adjustments = avisos
        };
    }

    private static string LabelOf(PaperSizeKind papel) => papel switch
    {
        PaperSizeKind.Letter => "Carta",
        PaperSizeKind.A4 => "A4",
        PaperSizeKind.Legal => "Oficio",
        _ => papel.ToString()
    };
}
