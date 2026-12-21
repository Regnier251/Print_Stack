using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;

namespace ImpresionLotes.Core.Summary;

/// <summary>Clase de aviso del resumen de impresión (RF-06).</summary>
public enum SummaryWarningKind
{
    /// <summary>Archivo excluido por no poder cumplir la regla (por ejemplo, sin página N).</summary>
    ExcludedByRule,

    /// <summary>Archivo sin páginas marcadas: no se imprimirá.</summary>
    EmptySelection,

    /// <summary>El lote mezcla tamaños de papel distintos (§6.5).</summary>
    MixedPaperSizes
}

/// <summary>Un aviso del resumen, siempre en español de México.</summary>
public sealed record SummaryWarning(SummaryWarningKind Kind, string Message);

/// <summary>
/// El resumen de impresión: la confirmación final antes de gastar papel (RF-06).
/// Toda cifra de aquí se deriva de <see cref="PrintJobBuilder"/>, garantía de
/// RNF-04: el número de páginas del resumen coincide exactamente con las páginas
/// enviadas a impresión.
/// </summary>
public sealed record PrintSummary
{
    /// <summary>Secuencia exacta de hojas en orden de impresión, tal como irá a la cola.</summary>
    public required IReadOnlyList<PrintJobItem> JobItems { get; init; }

    /// <summary>Páginas seleccionadas en total (sin contar copias).</summary>
    public required int TotalSelectedPages { get; init; }

    /// <summary>Páginas que saldrán de la impresora, contando copias. Siempre es <c>JobItems.Count</c>.</summary>
    public required int TotalPrintedPages { get; init; }

    /// <summary>Hojas físicas de papel según el modo de doble cara y la agrupación de trabajos (§6.4).</summary>
    public required int TotalSheets { get; init; }

    /// <summary>Cantidad de archivos implicados en la impresión.</summary>
    public required int FilesInvolved { get; init; }

    /// <summary>Avisos del resumen (archivos excluidos, sin selección, mezcla de tamaños).</summary>
    public required IReadOnlyList<SummaryWarning> Warnings { get; init; }

    /// <summary>Texto grande de la barra inferior: “Se imprimirán 30 hojas de 30 archivos” (§7.1).</summary>
    public required string SummaryBarText { get; init; }

    /// <summary>Línea legible de opciones: “Una cara · Carta · 1 copia · Intercalado” (§7.2).</summary>
    public required string OptionsLine { get; init; }

    /// <summary>Cantidad de trabajos en la cola de Windows: 1 si es combinado, uno por archivo si no (§6.9).</summary>
    public int JobCount => JobItems.Select(i => i.JobIndex).Distinct().Count();
}

/// <summary>Calcula el resumen de impresión del lote (RF-06).</summary>
public static class PrintSummaryCalculator
{
    public static PrintSummary Calculate(IReadOnlyList<BatchFile> files, PrintOptions options)
    {
        var items = PrintJobBuilder.Build(files, options);
        var implicados = files.Where(f => f.HasSelection).ToList();

        // Hojas físicas: cada trabajo empieza en hoja nueva, y a doble cara cada dos
        // páginas impresas se usa una hoja (ceil por trabajo).
        var hojas = items
            .GroupBy(i => i.JobIndex)
            .Sum(g => options.Duplex == DuplexMode.None ? g.Count() : (g.Count() + 1) / 2);

        var avisos = new List<SummaryWarning>();

        foreach (var file in files)
        {
            if (!file.HasSelection && file.Warning is { } motivo)
                avisos.Add(new SummaryWarning(SummaryWarningKind.ExcludedByRule, $"«{file.FileName}»: {motivo}."));
            else if (!file.HasSelection)
                avisos.Add(new SummaryWarning(SummaryWarningKind.EmptySelection, Messages.FileWithoutSelection(file.FileName)));
        }

        var tamaños = implicados
            .Where(f => f.PageSizeHint is not null)
            .Select(f => f.PageSizeHint!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (tamaños.Count > 1)
            avisos.Add(new SummaryWarning(SummaryWarningKind.MixedPaperSizes, Messages.MixedPaperSizes(string.Join(", ", tamaños))));

        return new PrintSummary
        {
            JobItems = items,
            TotalSelectedPages = implicados.Sum(f => f.SelectedPages.Count),
            TotalPrintedPages = items.Count,
            TotalSheets = hojas,
            FilesInvolved = implicados.Count,
            Warnings = avisos,
            SummaryBarText = Messages.SummaryBar(hojas, implicados.Count),
            OptionsLine = Messages.OptionsLine(
                options.Duplex == DuplexMode.None,
                options.PaperLabel,
                Math.Max(1, options.Copies),
                options.Collate)
        };
    }
}
