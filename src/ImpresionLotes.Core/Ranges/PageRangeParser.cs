using ImpresionLotes.Core.Models;

namespace ImpresionLotes.Core.Ranges;

/// <summary>Resultado de analizar un texto de rangos. Nunca se envía a impresión una selección inválida (RF-05).</summary>
public sealed record RangeParseResult
{
    public required IReadOnlyList<int> Pages { get; init; }

    /// <summary>Mensajes en español de México, uno por problema encontrado.</summary>
    public required IReadOnlyList<string> Errors { get; init; }

    /// <summary>Verdadero si no hubo errores. Un resultado válido puede tener cero páginas.</summary>
    public bool IsValid => Errors.Count == 0;

    public static RangeParseResult Ok(IEnumerable<int> pages) =>
        new() { Pages = pages.Distinct().OrderBy(p => p).ToList(), Errors = Array.Empty<string>() };

    public static RangeParseResult Fail(IEnumerable<int> pages, IEnumerable<string> errors) =>
        new() { Pages = pages.Distinct().OrderBy(p => p).ToList(), Errors = errors.ToList() };
}

/// <summary>
/// Analizador y formateador del campo de rangos por archivo (RF-05).
/// Sintaxis simple: “1-3, 5, 8-”, donde el guion final significa “hasta la última página”.
/// El campo se valida en vivo: los números fuera de rango generan un mensaje
/// que indica el total de páginas del archivo.
/// </summary>
public static class PageRangeParser
{
    /// <summary>Analiza el texto contra un archivo de <paramref name="totalPages"/> páginas (1-based).</summary>
    public static RangeParseResult Parse(string? text, int totalPages)
    {
        if (totalPages < 1)
            throw new ArgumentOutOfRangeException(nameof(totalPages), "Un PDF siempre tiene al menos una página.");

        if (string.IsNullOrWhiteSpace(text))
            return RangeParseResult.Ok(Enumerable.Empty<int>());

        var pages = new SortedSet<int>();
        var errors = new List<string>();
        var tokens = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var token in tokens)
        {
            ParseToken(token, totalPages, pages, errors);
        }

        return errors.Count == 0
            ? RangeParseResult.Ok(pages)
            : RangeParseResult.Fail(pages, errors);
    }

    private static void ParseToken(string token, int totalPages, SortedSet<int> pages, List<string> errors)
    {
        var guion = token.IndexOf('-');

        // Token suelto: “5”.
        if (guion < 0)
        {
            if (!TryReadPage(token, totalPages, out var page, errors))
                return;
            pages.Add(page);
            return;
        }

        // Rango abierto hacia el final: “8-” significa “hasta la última página”.
        var izquierda = token[..guion].Trim();
        var derecha = token[(guion + 1)..].Trim();

        if (!TryReadPage(izquierda, totalPages, out var inicio, errors))
            return;

        int fin;
        if (derecha.Length == 0)
        {
            fin = totalPages;
        }
        else if (!TryReadPage(derecha, totalPages, out fin, errors))
        {
            return;
        }

        if (inicio > fin)
        {
            errors.Add(Messages.RangeReversed(inicio, fin));
            return;
        }

        for (var p = inicio; p <= fin; p++)
            pages.Add(p);
    }

    private static bool TryReadPage(string texto, int totalPages, out int page, List<string> errors)
    {
        page = 0;
        if (texto.Length == 0 || !int.TryParse(texto, out page))
        {
            errors.Add(Messages.RangeNotANumber(texto));
            return false;
        }

        if (page < 1)
        {
            errors.Add(Messages.RangeTooSmall(page));
            return false;
        }

        if (page > totalPages)
        {
            errors.Add(Messages.RangePageDoesNotExist(page, totalPages));
            return false;
        }

        return true;
    }

    /// <summary>
    /// Formatea páginas de vuelta a texto compacto (“1-3, 5, 8-10”). Es la inversa de
    /// <see cref="Parse"/>: el texto y las miniaturas están sincronizados (RF-05).
    /// </summary>
    public static string Format(IEnumerable<int> pages)
    {
        var ordenadas = pages.Where(p => p >= 1).Distinct().OrderBy(p => p).ToList();
        if (ordenadas.Count == 0)
            return string.Empty;

        var partes = new List<string>();
        var inicio = ordenadas[0];
        var anterior = inicio;

        for (var i = 1; i <= ordenadas.Count; i++)
        {
            var continua = i < ordenadas.Count && ordenadas[i] == anterior + 1;
            if (continua)
            {
                anterior = ordenadas[i];
                continue;
            }

            partes.Add(inicio == anterior ? $"{inicio}" : $"{inicio}-{anterior}");
            if (i < ordenadas.Count)
            {
                inicio = ordenadas[i];
                anterior = inicio;
            }
        }

        return string.Join(", ", partes);
    }
}
