using ImpresionLotes.Core.Models;

namespace ImpresionLotes.Core.Printing;

/// <summary>
/// Una hoja concreta dentro del trabajo de impresión. Es la unidad mínima que viaja
/// a la cola de Windows: página original <paramref name="PageNumber"/> del archivo
/// <paramref name="FileName"/>, en la copia <paramref name="CopyIndex"/>.
/// </summary>
public sealed record PrintJobItem(
    int JobIndex,
    string FilePath,
    string FileName,
    int PageNumber,
    int CopyIndex);

/// <summary>
/// Construye la secuencia exacta de hojas que se envía a la impresora (§8.2).
/// Es la única fuente de verdad de RNF-04: el conteo del resumen se deriva de aquí,
/// nunca al revés, de modo que “resumen == impresión” es estructural, no casual.
/// </summary>
public static class PrintJobBuilder
{
    /// <summary>
    /// Construye la secuencia completa. Respeta: el orden de la lista, el orden natural
    /// o inverso de páginas (§6.8), el intercalado (§6.3), las copias globales y por
    /// archivo (§6.2) y la agrupación en uno o varios trabajos (§6.9).
    /// </summary>
    public static IReadOnlyList<PrintJobItem> Build(IReadOnlyList<BatchFile> files, PrintOptions options)
    {
        var copies = Math.Max(1, options.Copies);
        var invertir = options.Order == PrintOrder.Reverse;
        var combinado = options.JobMode == JobMode.Combined;
        var items = new List<PrintJobItem>();
        var jobIndex = 0;

        var elegibles = files.Where(f => f.HasSelection).ToList();

        if (combinado && options.Collate)
        {
            // Intercalado a nivel de lote: primero el juego completo de todos los
            // archivos, luego el segundo juego, y así (§6.3). Con copias por archivo
            // distintas, cada archivo aporta a los juegos que le tocan.
            var maximo = elegibles.Count == 0 ? 0 : elegibles.Max(f => Math.Max(1, f.Copies ?? copies));
            for (var copia = 1; copia <= maximo; copia++)
            {
                foreach (var file in elegibles)
                {
                    var fileCopies = Math.Max(1, file.Copies ?? copies);
                    if (copia > fileCopies)
                        continue;

                    var paginas = file.SelectedPages.ToList();
                    if (invertir)
                        paginas.Reverse();

                    for (var i = 0; i < paginas.Count; i++)
                        items.Add(new PrintJobItem(0, file.Path, file.FileName, paginas[i], copia));
                }
            }

            return items;
        }

        foreach (var file in elegibles)
        {
            var job = combinado ? 0 : jobIndex++;
            var fileCopies = Math.Max(1, file.Copies ?? copies);
            var paginas = file.SelectedPages.ToList();
            if (invertir)
                paginas.Reverse();

            AddFile(items, job, file, paginas, fileCopies, options.Collate);
        }

        return items;
    }

    private static void AddFile(List<PrintJobItem> items, int job, BatchFile file, List<int> paginas, int fileCopies, bool collate)
    {
        if (collate)
        {
            // Intercalado por archivo: A B C, A B C dentro de este archivo.
            for (var copia = 1; copia <= fileCopies; copia++)
                for (var i = 0; i < paginas.Count; i++)
                    items.Add(new PrintJobItem(job, file.Path, file.FileName, paginas[i], copia));
        }
        else
        {
            // Sin intercalado: A A A, B B B (cada página repetida seguida, útil para separatas).
            for (var i = 0; i < paginas.Count; i++)
                for (var copia = 1; copia <= fileCopies; copia++)
                    items.Add(new PrintJobItem(job, file.Path, file.FileName, paginas[i], copia));
        }
    }
}
