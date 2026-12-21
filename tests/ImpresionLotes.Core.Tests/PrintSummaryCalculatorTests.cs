using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;
using ImpresionLotes.Core.Summary;
using Xunit;

namespace ImpresionLotes.Core.Tests;

/// <summary>
/// RF-06 y RNF-04: el resumen de impresión. Toda cifra visible antes de imprimir
/// debe coincidir exactamente con lo que sale de la impresora; cualquier
/// discrepancia es un error bloqueante de lanzamiento.
/// </summary>
public class PrintSummaryCalculatorTests
{
    [Fact]
    public void CasoEstrella_CU01_TreintaArchivosTreintaHojas()
    {
        // CU-01: 30 archivos, página 2 de cada uno, una cara, una copia.
        var lote = Enumerable.Range(1, 30)
            .Select(i => TestData.File($"archivo-{i:00}", i == 29 ? 1 : 5))   // el 29 tiene una sola página
            .ToList();
        foreach (var file in lote) file.ClearSelection();

        var engine = new ImpresionLotes.Core.Rules.SelectionEngine();
        engine.ApplyRule(lote, QuickRule.Star(n: 2));

        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions());

        Assert.Equal(29, resumen.TotalSelectedPages);      // 29 con página 2, 1 excluido
        Assert.Equal(29, resumen.TotalPrintedPages);
        Assert.Equal(29, resumen.TotalSheets);             // una cara: 1 página = 1 hoja
        Assert.Equal(29, resumen.FilesInvolved);
        Assert.Equal("Se imprimirán 29 hojas de 29 archivos", resumen.SummaryBarText);
        Assert.Contains(resumen.Warnings, w =>
            w.Kind == SummaryWarningKind.ExcludedByRule &&
            w.Message.Contains("Este archivo no tiene página 2"));
    }

    [Fact]
    public void LineaDeOpciones_EsLegibleYEnEspanol()
    {
        var resumen = PrintSummaryCalculator.Calculate(
            new[] { TestData.File("a", 2, 1) }, new PrintOptions());
        Assert.Equal("Una cara · Carta · 1 copia · Intercalado", resumen.OptionsLine);

        var doble = PrintSummaryCalculator.Calculate(
            new[] { TestData.File("a", 2, 1) },
            new PrintOptions { Duplex = DuplexMode.LongEdge, Copies = 3, Collate = false, Paper = PaperSizeKind.A4 });
        Assert.Equal("Doble cara · A4 · 3 copias · Sin intercalar", doble.OptionsLine);
    }

    [Fact]
    public void DobleCara_DiezPaginasSonCincoHojasFisicas()
    {
        // §6.4: 10 páginas a doble cara son 5 hojas físicas de papel.
        var lote = new[] { TestData.File("a", 10, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10) };
        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions { Duplex = DuplexMode.LongEdge });
        Assert.Equal(10, resumen.TotalPrintedPages);
        Assert.Equal(5, resumen.TotalSheets);
    }

    [Fact]
    public void DobleCara_CantidadImparDePaginasRedondeaHaciaArriba()
    {
        var lote = new[] { TestData.File("a", 5, 1, 2, 3, 4, 5) };
        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions { Duplex = DuplexMode.LongEdge });
        Assert.Equal(5, resumen.TotalPrintedPages);
        Assert.Equal(3, resumen.TotalSheets);   // ceil(5/2)
    }

    [Fact]
    public void UnaCara_CadaPaginaEsUnaHoja()
    {
        var lote = new[] { TestData.File("a", 5, 1, 3) };
        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions());
        Assert.Equal(2, resumen.TotalSheets);
    }

    [Fact]
    public void Copias_ElTotalSeMultiplica()
    {
        // §6.2: un lote de 10 páginas con 3 copias produce 30 páginas.
        var lote = new[] { TestData.File("a", 10, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10) };
        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions { Copies = 3 });
        Assert.Equal(10, resumen.TotalSelectedPages);
        Assert.Equal(30, resumen.TotalPrintedPages);
        Assert.Equal(30, resumen.TotalSheets);
    }

    [Fact]
    public void TrabajoPorArchivo_LaDobleCaraSeCuentaPorTrabajo()
    {
        // §6.4 + §6.9: cada trabajo de la cola empieza en hoja nueva.
        var a = TestData.File("a", 4, 1, 2, 3);
        var b = TestData.File("b", 4, 2);
        var resumen = PrintSummaryCalculator.Calculate(new[] { a, b },
            new PrintOptions { Duplex = DuplexMode.LongEdge, JobMode = JobMode.PerFile });

        Assert.Equal(4, resumen.TotalPrintedPages);
        Assert.Equal(2, resumen.JobCount);
        Assert.Equal(2 + 1, resumen.TotalSheets);   // ceil(3/2) + ceil(1/2)
    }

    [Fact]
    public void ArchivoSinSeleccion_GeneraAvisoExplicito()
    {
        var lote = new[] { TestData.File("a", 3, 1), TestData.File("vacio", 3) };
        var resumen = PrintSummaryCalculator.Calculate(lote, new PrintOptions());
        Assert.Contains(resumen.Warnings, w =>
            w.Kind == SummaryWarningKind.EmptySelection &&
            w.Message.Contains("vacio.pdf") &&
            w.Message.Contains("no tiene páginas marcadas"));
    }

    [Fact]
    public void MezclaDeTamanosDePapel_GeneraAviso()
    {
        var a = TestData.File("a", 2, 1);
        a.PageSizeHint = "A4";
        var b = TestData.File("b", 2, 1);
        b.PageSizeHint = "Carta";

        var resumen = PrintSummaryCalculator.Calculate(new[] { a, b }, new PrintOptions());
        Assert.Contains(resumen.Warnings, w =>
            w.Kind == SummaryWarningKind.MixedPaperSizes &&
            w.Message.Contains("A4") && w.Message.Contains("Carta"));
    }

    [Fact]
    public void RNF04_LaContabilidadDelResumenEsEstructural()
    {
        // RNF-04 se prueba automáticamente en cada entrega con lotes generados al azar:
        // páginas del resumen == páginas de la secuencia que va a la cola de impresión.
        var rng = new Random(20261214);
        for (var caso = 0; caso < 200; caso++)
        {
            var (files, options) = TestData.RandomBatch(rng);
            var resumen = PrintSummaryCalculator.Calculate(files, options);

            Assert.Equal(resumen.JobItems.Count, resumen.TotalPrintedPages);

            var esperadoPaginas = resumen.JobItems.Count;
            var esperadoHojas = resumen.JobItems
                .GroupBy(i => i.JobIndex)
                .Sum(g => options.Duplex == DuplexMode.None ? g.Count() : (g.Count() + 1) / 2);
            Assert.Equal(esperadoPaginas, resumen.TotalPrintedPages);
            Assert.Equal(esperadoHojas, resumen.TotalSheets);

            var implicados = files.Count(f => f.HasSelection);
            Assert.Equal(implicados, resumen.FilesInvolved);
            Assert.Equal(files.Where(f => f.HasSelection).Sum(f => f.SelectedPages.Count), resumen.TotalSelectedPages);
        }
    }

    [Fact]
    public void LoteDeMilPaginas_ResumenCuentaLaSecuenciaCompleta()
    {
        const int cantidadPaginas = 1000;
        var archivo = new BatchFile
        {
            Path = @"C:\Pruebas\mil-paginas.pdf",
            TotalPages = cantidadPaginas
        };
        for (var pagina = 1; pagina <= cantidadPaginas; pagina++)
            archivo.SelectPage(pagina, SelectionOrigin.Rule);

        var resumen = PrintSummaryCalculator.Calculate(new[] { archivo }, new PrintOptions());

        Assert.Equal(cantidadPaginas, resumen.TotalSelectedPages);
        Assert.Equal(cantidadPaginas, resumen.TotalPrintedPages);
        Assert.Equal(cantidadPaginas, resumen.JobItems.Count);
        Assert.Equal(1, resumen.JobCount);
        Assert.Equal(cantidadPaginas, resumen.TotalSheets);
    }

    [Fact]
    public void RNF04_CopiasPorArchivo_LaSecuenciaYElResumenSiguenCoincidiendo()
    {
        var rng = new Random(147);
        for (var caso = 0; caso < 100; caso++)
        {
            var (files, options) = TestData.RandomBatch(rng);
            foreach (var file in files.Where(f => rng.NextDouble() > 0.5))
                file.Copies = rng.Next(1, 5);

            var resumen = PrintSummaryCalculator.Calculate(files, options);
            Assert.Equal(resumen.JobItems.Count, resumen.TotalPrintedPages);
            Assert.All(resumen.JobItems, item =>
                Assert.Contains(item.PageNumber, files.Single(f => f.Path == item.FilePath).SelectedPages));
        }
    }

    [Fact]
    public void ArchivoExcluidoConPaginaAlternativa_CuentaEnLaImpresion()
    {
        var file = TestData.File("chico", 1);
        var engine = new ImpresionLotes.Core.Rules.SelectionEngine();
        engine.ApplyRule(new[] { file }, QuickRule.Star(n: 2));   // queda excluido con aviso
        file.SelectPage(1, SelectionOrigin.Manual);               // excepción manual

        var resumen = PrintSummaryCalculator.Calculate(new[] { file }, new PrintOptions());
        Assert.Equal(1, resumen.TotalPrintedPages);
        Assert.Equal(1, resumen.FilesInvolved);
        Assert.Equal("Se imprimirán 1 hojas de 1 archivos", resumen.SummaryBarText);
    }
}
