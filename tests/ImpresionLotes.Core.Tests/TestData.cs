using ImpresionLotes.Core.Models;

namespace ImpresionLotes.Core.Tests;

/// <summary>Fábricas de apoyo para armar lotes de prueba.</summary>
internal static class TestData
{
    /// <summary>Crea un archivo del lote con la selección dada (1-based), con origen “regla”.</summary>
    public static BatchFile File(string name, int totalPages, params int[] selected)
    {
        var file = new BatchFile { Path = $@"C:\Documentos\{name}.pdf", TotalPages = totalPages };
        foreach (var page in selected)
            file.SelectPage(page, SelectionOrigin.Rule);
        return file;
    }

    /// <summary>Crea un archivo del lote con la selección dada marcada a mano (excepción manual).</summary>
    public static BatchFile ManualFile(string name, int totalPages, params int[] selected)
    {
        var file = new BatchFile { Path = $@"C:\Documentos\{name}.pdf", TotalPages = totalPages };
        foreach (var page in selected)
            file.SelectPage(page, SelectionOrigin.Manual);
        return file;
    }

    /// <summary>Generador determinista de lotes al azar, para la contabilidad de RNF-04.</summary>
    public static (List<BatchFile> Files, PrintOptions Options) RandomBatch(Random rng)
    {
        var files = new List<BatchFile>();
        var count = rng.Next(1, 25);
        for (var i = 0; i < count; i++)
        {
            var totalPages = rng.Next(1, 40);
            var file = new BatchFile { Path = $@"C:\Lote\archivo-{i + 1}.pdf", TotalPages = totalPages };

            // Selección al azar: a veces ninguna (archivo que no se imprime).
            if (rng.NextDouble() > 0.15)
            {
                var marcadas = rng.Next(1, totalPages + 1);
                for (var p = 1; p <= totalPages; p++)
                    if (rng.Next(totalPages) < marcadas)
                        file.SelectPage(p, rng.NextDouble() > 0.5 ? SelectionOrigin.Manual : SelectionOrigin.Rule);
            }

            if (rng.NextDouble() > 0.8)
                file.Copies = rng.Next(1, 4);

            if (rng.NextDouble() > 0.6)
                file.PageSizeHint = rng.Next(3) == 0 ? "A4" : "Carta";

            files.Add(file);
        }

        var options = new PrintOptions
        {
            Copies = rng.Next(1, 4),
            Collate = rng.NextDouble() > 0.3,
            Duplex = rng.Next(3) switch { 1 => DuplexMode.LongEdge, 2 => DuplexMode.ShortEdge, _ => DuplexMode.None },
            Order = rng.NextDouble() > 0.7 ? PrintOrder.Reverse : PrintOrder.ListOrder,
            JobMode = rng.NextDouble() > 0.6 ? JobMode.PerFile : JobMode.Combined
        };

        return (files, options);
    }
}
