using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Rules;
using Xunit;

namespace ImpresionLotes.Core.Tests;

/// <summary>RF-04: reglas rápidas globales y la regla estrella “Página N de cada archivo”.</summary>
public class SelectionEngineTests
{
    private readonly SelectionEngine _engine = new();

    [Fact]
    public void Regla_Todas_SeleccionaTodasLasPaginasDeTodosLosArchivos()
    {
        var lote = new[] { TestData.File("a", 3), TestData.File("b", 1) };
        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.All });
        Assert.Equal(new[] { 1, 2, 3 }, lote[0].SelectedPages);
        Assert.Equal(new[] { 1 }, lote[1].SelectedPages);
    }

    [Fact]
    public void Regla_Ninguna_BorraTodaLaSeleccion()
    {
        var lote = new[] { TestData.File("a", 3, 1, 2), TestData.File("b", 2, 2) };
        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.None });
        Assert.All(lote, f => Assert.Empty(f.SelectedPages));
    }

    [Fact]
    public void Regla_Pares_SeleccionaSoloPaginasPares()
    {
        var lote = new[] { TestData.File("a", 6) };
        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.Even });
        Assert.Equal(new[] { 2, 4, 6 }, lote[0].SelectedPages);
    }

    [Fact]
    public void Regla_Impares_SeleccionaSoloPaginasImpares()
    {
        var lote = new[] { TestData.File("a", 6) };
        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.Odd });
        Assert.Equal(new[] { 1, 3, 5 }, lote[0].SelectedPages);
    }

    [Fact]
    public void Regla_Estrella_CadaArchivoQuedaConExactamenteSuPaginaN()
    {
        var lote = new[] { TestData.File("a", 5), TestData.File("b", 30), TestData.File("c", 2) };
        var resultado = _engine.ApplyRule(lote, QuickRule.Star(n: 2));
        Assert.Empty(resultado.Errors);
        Assert.All(lote, f => Assert.Equal(new[] { 2 }, f.SelectedPages));
    }

    [Fact]
    public void Regla_Estrella_PorDefectoN_EsDos()
    {
        Assert.Equal(2, QuickRule.Star().PageNumber);
        Assert.Equal("Página 2 de cada archivo", QuickRule.Star().DisplayName);
    }

    [Fact]
    public void Regla_Estrella_ArchivoSinPaginaN_QuedaExcluidoConAvisoVisible()
    {
        var lote = new[] { TestData.File("grande", 10), TestData.File("chico", 1) };
        var resultado = _engine.ApplyRule(lote, QuickRule.Star(n: 2));

        Assert.Equal(new[] { 2 }, lote[0].SelectedPages);
        Assert.Empty(lote[1].SelectedPages);
        Assert.Equal("Este archivo no tiene página 2", lote[1].Warning);
        Assert.Single(resultado.ExcludedFiles, lote[1]);
        Assert.False(lote[1].HasSelection);
    }

    [Fact]
    public void Regla_Estrella_ConOtraN_LaExclusionMencionaLaNuevaN()
    {
        var lote = new[] { TestData.File("chico", 3) };
        _engine.ApplyRule(lote, QuickRule.Star(n: 5));
        Assert.Equal("Este archivo no tiene página 5", lote[0].Warning);
    }

    [Fact]
    public void Regla_Estrella_ArchivoExcluidoPuedeElegirPaginaAlternativaManualmente()
    {
        var lote = new[] { TestData.File("chico", 1) };
        _engine.ApplyRule(lote, QuickRule.Star(n: 2));

        // La persona elige la página 1 de forma manual: el archivo vuelve a la impresión.
        lote[0].SelectPage(1, SelectionOrigin.Manual);

        Assert.Equal(new[] { 1 }, lote[0].SelectedPages);
        Assert.True(lote[0].HasSelection);
    }

    [Fact]
    public void Regla_Estrella_LaSiguienteReglaLimpiaAvisosAnteriores()
    {
        var lote = new[] { TestData.File("chico", 1) };
        _engine.ApplyRule(lote, QuickRule.Star(n: 2));
        Assert.NotNull(lote[0].Warning);

        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.All });
        Assert.Null(lote[0].Warning);
        Assert.Equal(new[] { 1 }, lote[0].SelectedPages);
    }

    [Fact]
    public void Regla_Rango_AplicaElMismoRangoATodosLosArchivos()
    {
        var lote = new[] { TestData.File("a", 10), TestData.File("b", 10) };
        var resultado = _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.Range, RangeText = "2, 4-5" });
        Assert.Empty(resultado.Errors);
        Assert.All(lote, f => Assert.Equal(new[] { 2, 4, 5 }, f.SelectedPages));
    }

    [Fact]
    public void Regla_RangoConGuionFinal_SeRecortaAlTotalDeCadaArchivo()
    {
        var lote = new[] { TestData.File("a", 4), TestData.File("b", 2) };
        _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.Range, RangeText = "2-" });
        Assert.Equal(new[] { 2, 3, 4 }, lote[0].SelectedPages);
        Assert.Equal(new[] { 2 }, lote[1].SelectedPages);
    }

    [Fact]
    public void Regla_RangoInvalido_NoSeAplicaYReportaElErrorConElArchivoCulpable()
    {
        var lote = new[] { TestData.File("a", 8, 1), TestData.File("b", 8, 1) };
        var resultado = _engine.ApplyRule(lote, new QuickRule { Kind = QuickRuleKind.Range, RangeText = "99" });

        Assert.True(resultado.HasErrors);
        Assert.Contains(resultado.Errors, e => e.Contains("a.pdf"));
        // Nunca se envía a impresión una selección inválida: las selecciones no cambian.
        Assert.Equal(new[] { 1 }, lote[0].SelectedPages);
        Assert.Equal(new[] { 1 }, lote[1].SelectedPages);
    }

    [Fact]
    public void Reglas_AplicadasDeNuevo_SobrescribenLasMarcasManualesConAvisoPrevio()
    {
        // RF-04: “si la persona ajustó un archivo y luego aplica otra regla, la
        // aplicación avisa que se sobrescribirán las selecciones manuales antes de hacerlo”.
        var a = TestData.File("a", 10);
        _engine.ApplyRule(new[] { a }, QuickRule.Star(n: 2));

        // CU-03: la persona marca la 4 además de la 2 que dejó la regla.
        a.SelectPage(4, SelectionOrigin.Manual);
        Assert.Equal(new[] { 2, 4 }, a.SelectedPages);
        Assert.Equal(SelectionOrigin.Manual, a.Origins[4]);

        // El motor detecta los archivos con ajustes para poder avisar antes.
        Assert.Single(SelectionEngine.GetFilesWithManualSelection(new[] { a }), a);

        // Confirmado el aviso, la regla reemplaza la selección completa.
        _engine.ApplyRule(new[] { a }, QuickRule.Star(n: 2));
        Assert.Equal(new[] { 2 }, a.SelectedPages);
        Assert.Equal(SelectionOrigin.Rule, a.Origins[2]);
        Assert.False(a.HasManualSelection);
    }

    [Fact]
    public void Reglas_SinSobrescribir_LosArchivosConAjustesManualesQuedanIntactos()
    {
        // CU-03: opción “aplicar la regla solo a los archivos sin ajustes”.
        var a = TestData.File("a", 10);
        _engine.ApplyRule(new[] { a }, QuickRule.Star(n: 2));
        a.SelectPage(4, SelectionOrigin.Manual);
        var b = TestData.File("b", 10);

        _engine.ApplyRule(new[] { a, b }, QuickRule.Star(n: 1), overwriteManualEdits: false);

        Assert.Equal(new[] { 2, 4 }, a.SelectedPages);
        Assert.Equal(new[] { 1 }, b.SelectedPages);
    }

    [Fact]
    public void GetFilesWithManualSelection_DetectaLosArchivosConAjustes()
    {
        var a = TestData.File("a", 5, 1);                       // origen regla
        var b = TestData.ManualFile("b", 5, 3);                 // origen manual
        var conManual = SelectionEngine.GetFilesWithManualSelection(new[] { a, b });
        Assert.Single(conManual, b);
    }

    [Fact]
    public void AplicarReglaSinSobrescribir_SaltaLosArchivosConMarcasManuales()
    {
        // RF-04/CU-03: “aplicar la regla solo a los archivos sin ajustes”.
        var a = TestData.ManualFile("manual", 5, 3);
        var b = TestData.File("regla", 5, 2);

        var resultado = _engine.ApplyRule(new[] { a, b }, new QuickRule { Kind = QuickRuleKind.All }, overwriteManualEdits: false);

        Assert.Single(resultado.SkippedManualFiles, a);
        Assert.Equal(new[] { 3 }, a.SelectedPages);             // intacto
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, b.SelectedPages);
    }

    [Fact]
    public void AplicarReglaSobrescribiendo_PisaLasMarcasManuales()
    {
        var a = TestData.ManualFile("manual", 5, 3);
        _engine.ApplyRule(new[] { a }, QuickRule.Star(n: 1));
        Assert.Equal(new[] { 1 }, a.SelectedPages);
        Assert.Equal(SelectionOrigin.Rule, a.Origins[1]);
    }

    [Fact]
    public void Regla_EstrellaConNInvalido_RechazaConMensaje()
    {
        var lote = new[] { TestData.File("a", 5) };
        var resultado = _engine.ApplyRule(lote, QuickRule.Star(n: 0));
        Assert.Contains("El número de página debe ser 1 o mayor; escribiste 0.", resultado.Errors);
        Assert.Empty(lote[0].SelectedPages);
    }

    [Fact]
    public void SelectPage_PaginaInexistente_DevuelveFalsoYNoMarca()
    {
        var file = TestData.File("a", 3);
        Assert.False(file.SelectPage(0, SelectionOrigin.Manual));
        Assert.False(file.SelectPage(4, SelectionOrigin.Manual));
        Assert.Empty(file.SelectedPages);
    }
}
