using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;
using Xunit;

namespace ImpresionLotes.Core.Tests;

/// <summary>
/// §6.2, §6.3, §6.8, §6.9 y §8.2: la secuencia exacta de hojas que viaja a la cola
/// de Windows: orden de la lista, orden natural o inverso, intercalado, copias y
/// agrupación de trabajos.
/// </summary>
public class PrintJobBuilderTests
{
    private static PrintJobItem At(IReadOnlyList<PrintJobItem> items, int i) => items[i];

    private static string Secuencia(IReadOnlyList<PrintJobItem> items) =>
        string.Join(" ", items.Select(i => $"{i.FileName}[{i.PageNumber}]×{i.CopyIndex}"));

    [Fact]
    public void Orden_EsElOrdenDeLaListaYDentroDeCadaArchivoElNatural()
    {
        var lote = new[]
        {
            TestData.File("a", 3, 3, 1, 2),     // SortedSet ordena: 1, 2, 3
            TestData.File("b", 2, 2, 1)
        };

        var items = PrintJobBuilder.Build(lote, new PrintOptions());

        Assert.Equal("a.pdf[1]×1 a.pdf[2]×1 a.pdf[3]×1 b.pdf[1]×1 b.pdf[2]×1", Secuencia(items));
    }

    [Fact]
    public void ArchivosSinSeleccion_NoAparecenEnLaSecuencia()
    {
        var lote = new[] { TestData.File("a", 3, 1), TestData.File("vacio", 3), TestData.File("b", 2, 2) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions());
        Assert.Equal("a.pdf[1]×1 b.pdf[2]×1", Secuencia(items));
    }

    [Fact]
    public void Copias_IntercaladoPorDefecto_PrimeroJuegosCompletosDelLote()
    {
        // §6.3: A B, A B (juegos completos listos para repartir).
        var lote = new[] { TestData.File("a", 2, 1, 2), TestData.File("b", 1, 1) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { Copies = 2, Collate = true });
        Assert.Equal("a.pdf[1]×1 a.pdf[2]×1 b.pdf[1]×1 a.pdf[1]×2 a.pdf[2]×2 b.pdf[1]×2", Secuencia(items));
    }

    [Fact]
    public void Copias_SinIntercalado_CadaPaginaRepetidaSeguida()
    {
        // §6.3: A A A, B B B (útil para separatas).
        var lote = new[] { TestData.File("a", 2, 1, 2), TestData.File("b", 1, 1) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { Copies = 2, Collate = false });
        Assert.Equal("a.pdf[1]×1 a.pdf[1]×2 a.pdf[2]×1 a.pdf[2]×2 b.pdf[1]×1 b.pdf[1]×2", Secuencia(items));
    }

    [Fact]
    public void OrdenInverso_LasPaginasSalenDeLaUltimaALaPrimera()
    {
        var lote = new[] { TestData.File("a", 3, 1, 3) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { Order = PrintOrder.Reverse });
        Assert.Equal("a.pdf[3]×1 a.pdf[1]×1", Secuencia(items));
    }

    [Fact]
    public void TrabajoCombinado_TodoEnUnSoloTrabajoDeLaCola()
    {
        var lote = new[] { TestData.File("a", 3, 1), TestData.File("b", 3, 1) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { JobMode = JobMode.Combined });
        // Un solo trabajo en la cola: todas las hojas comparten índice de trabajo.
        Assert.Single(items.Select(i => i.JobIndex).Distinct().ToList());
        Assert.Equal(2, items.Count);
    }

    [Fact]
    public void TrabajoPorArchivo_CadaArchivoOriginaSuPropioTrabajo()
    {
        var lote = new[] { TestData.File("a", 3, 1), TestData.File("b", 3, 1, 2), TestData.File("vacio", 3) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { JobMode = JobMode.PerFile });
        // El archivo sin selección no origina trabajo en la cola.
        Assert.Equal(new[] { 0, 1 }, items.Select(i => i.JobIndex).Distinct().OrderBy(j => j));
        Assert.Equal(3, items.Count);   // 1 página de “a” + 2 páginas de “b”; “vacio” no origina trabajo
    }

    [Fact]
    public void TrabajoPorArchivo_SinIntercalado_ElIntercaladoSeRespetaDentroDelArchivo()
    {
        var lote = new[] { TestData.File("a", 2, 1, 2), TestData.File("b", 2, 1, 2) };
        var items = PrintJobBuilder.Build(lote, new PrintOptions { JobMode = JobMode.PerFile, Copies = 2, Collate = true });
        Assert.Equal("a.pdf[1]×1 a.pdf[2]×1 a.pdf[1]×2 a.pdf[2]×2 b.pdf[1]×1 b.pdf[2]×1 b.pdf[1]×2 b.pdf[2]×2", Secuencia(items));
        Assert.Equal(new[] { 0, 1 }, items.Select(i => i.JobIndex).Distinct().OrderBy(j => j));
    }

    [Fact]
    public void CopiasPorArchivo_ElArchivoEspecificoRepiteLoSuyo()
    {
        // §6.2: modo avanzado, copias distintas por archivo.
        var a = TestData.File("a", 2, 1);
        a.Copies = 3;
        var b = TestData.File("b", 2, 1);

        var items = PrintJobBuilder.Build(new[] { a, b }, new PrintOptions { Copies = 1 });

        Assert.Equal(4, items.Count);
        Assert.Equal(3, items.Count(i => i.FileName == "a.pdf"));
        Assert.Single(items, i => i.FileName == "b.pdf");
    }

    [Fact]
    public void CopiasPorArchivoConIntercaladoDeLote_CadaArchivoAportaASusJuegos()
    {
        var a = TestData.File("a", 1, 1);
        a.Copies = 2;
        var b = TestData.File("b", 1, 1);

        var items = PrintJobBuilder.Build(new[] { a, b }, new PrintOptions { Copies = 1, Collate = true });

        // Juego 1: a y b; juego 2: solo a (b solo pidió 1 copia).
        Assert.Equal("a.pdf[1]×1 b.pdf[1]×1 a.pdf[1]×2", Secuencia(items));
    }

    [Fact]
    public void Secuencia_LaCopiaYSinCopias_NuncaProduceCeroItemsConSeleccion()
    {
        var lote = new[] { TestData.File("a", 2, 1) };
        Assert.NotEmpty(PrintJobBuilder.Build(lote, new PrintOptions()));
        Assert.Single(PrintJobBuilder.Build(lote, new PrintOptions { Copies = 1 }));
    }
}
