using ImpresionLotes.Core.Ranges;
using Xunit;

namespace ImpresionLotes.Core.Tests;

/// <summary>RF-05: sintaxis simple “1-3, 5, 8-” con validación en vivo.</summary>
public class PageRangeParserTests
{
    [Theory]
    [InlineData("1", new[] { 1 })]
    [InlineData("5", new[] { 5 })]
    [InlineData("1-3", new[] { 1, 2, 3 })]
    [InlineData("1-3, 5", new[] { 1, 2, 3, 5 })]
    [InlineData("8-", new[] { 8, 9, 10 })]
    [InlineData("1-3, 5, 8-", new[] { 1, 2, 3, 5, 8, 9, 10 })]
    [InlineData(" 2 , 4 , 6 ", new[] { 2, 4, 6 })]
    [InlineData("3-3", new[] { 3 })]
    [InlineData("1-3,1-3", new[] { 1, 2, 3 })]           // duplicados colapsan
    [InlineData("10-", new[] { 10 })]                     // “hasta la última” con una sola página
    public void Parse_TextosValidos_DevuelveLasPaginas(string texto, int[] esperadas)
    {
        var resultado = PageRangeParser.Parse(texto, totalPages: 10);
        Assert.True(resultado.IsValid);
        Assert.Equal(esperadas, resultado.Pages);
    }

    [Theory]
    [InlineData("", new int[0])]
    [InlineData("   ", new int[0])]
    public void Parse_TextoVacio_SeleccionVaciaValida(string texto, int[] esperadas)
    {
        var resultado = PageRangeParser.Parse(texto, totalPages: 10);
        Assert.True(resultado.IsValid);
        Assert.Equal(esperadas, resultado.Pages);
    }

    [Fact]
    public void Parse_PaginaFueraDeRango_MarcaErrorQueIndicaElTotal()
    {
        var resultado = PageRangeParser.Parse("12", totalPages: 8);
        Assert.False(resultado.IsValid);
        Assert.Contains("La página 12 no existe: el archivo tiene 8 páginas.", resultado.Errors);
    }

    [Fact]
    public void Parse_RangoAbiertoQueExcede_LaUltimaPaginaSeRecortaAlTotal()
    {
        // “8-” significa “hasta la última página”: nunca error, se recorta al total real.
        var resultado = PageRangeParser.Parse("8-", totalPages: 9);
        Assert.True(resultado.IsValid);
        Assert.Equal(new[] { 8, 9 }, resultado.Pages);
    }

    [Fact]
    public void Parse_RangoAlReves_MarcaError()
    {
        var resultado = PageRangeParser.Parse("5-3", totalPages: 10);
        Assert.False(resultado.IsValid);
        Assert.Contains("El rango 5-3 está al revés; escribe primero el número menor.", resultado.Errors);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1-abc")]
    [InlineData("x-3")]
    public void Parse_TextoNoNumerico_MarcaErrorConElTokenCulpable(string texto)
    {
        var resultado = PageRangeParser.Parse(texto, totalPages: 10);
        Assert.False(resultado.IsValid);
        Assert.NotEmpty(resultado.Errors);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1", 1)]        // “-1” se interpreta como token inválido, no como rango
    public void Parse_PaginaMenorQueUno_MarcaError(string texto, int _ = 0)
    {
        var resultado = PageRangeParser.Parse(texto, totalPages: 10);
        Assert.False(resultado.IsValid);
    }

    [Fact]
    public void Parse_VariosErrores_LosReportaTodos()
    {
        var resultado = PageRangeParser.Parse("abc, 12, 5-3", totalPages: 10);
        Assert.False(resultado.IsValid);
        Assert.Equal(3, resultado.Errors.Count);
    }

    [Fact]
    public void Parse_MezclaDeErroresYPaginasValidas_LasPaginasValidasTambienSeDevuelven()
    {
        // El campo se valida en vivo: la parte válida se muestra mientras se corrige la inválida.
        var resultado = PageRangeParser.Parse("2, 99", totalPages: 10);
        Assert.False(resultado.IsValid);
        Assert.Equal(new[] { 2 }, resultado.Pages);
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 5, 8, 9, 10 }, "1-3, 5, 8-10")]
    [InlineData(new[] { 4 }, "4")]
    [InlineData(new[] { 2, 3, 4, 7 }, "2-4, 7")]
    [InlineData(new int[0], "")]
    public void Format_CompactaCorridasYUsaComas(int[] paginas, string esperado)
    {
        Assert.Equal(esperado, PageRangeParser.Format(paginas));
    }

    [Fact]
    public void Format_EsInversaDeParse_EjemploDeLaEspecificacion()
    {
        // RF-05: miniaturas y texto sincronizados; ida y vuelta sin pérdida.
        var texto = "1-3, 5, 8-";
        var paginas = PageRangeParser.Parse(texto, 10).Pages;
        var reTexto = PageRangeParser.Format(paginas);
        var rePaginas = PageRangeParser.Parse(reTexto, 10).Pages;
        Assert.Equal(paginas, rePaginas);
        Assert.Equal("1-3, 5, 8-10", reTexto);
    }
}
