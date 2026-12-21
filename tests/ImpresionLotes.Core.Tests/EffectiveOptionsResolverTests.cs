using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Printing;
using Xunit;

namespace ImpresionLotes.Core.Tests;

/// <summary>RF-08: las opciones se ajustan a las capacidades reales de la impresora.</summary>
public class EffectiveOptionsResolverTests
{
    private static readonly PrinterCapabilities DuplexColorCarta = new()
    {
        Name = "HP Oficina",
        AutoDuplex = true,
        ManualDuplex = false,
        Color = true,
        Papers = new[] { PaperSizeKind.Letter, PaperSizeKind.A4, PaperSizeKind.Legal }
    };

    [Fact]
    public void ImpresoraCapaz_LasOpcionesPasanIntactas()
    {
        var pedidas = new PrintOptions { Duplex = DuplexMode.LongEdge, Paper = PaperSizeKind.A4, Color = ColorMode.Color };
        var resueltas = EffectiveOptionsResolver.Resolve(pedidas, DuplexColorCarta);
        Assert.Empty(resueltas.Adjustments);
        Assert.Equal(pedidas, resueltas.Effective);
    }

    [Fact]
    public void SinDobleCaraAutomatico_CaeAUnaCaraConAviso()
    {
        var pedidas = new PrintOptions { Duplex = DuplexMode.LongEdge };
        var resueltas = EffectiveOptionsResolver.Resolve(pedidas, PrinterCapabilities.BasicOneSide("HP Oficina"));
        Assert.Equal(DuplexMode.None, resueltas.Effective.Duplex);
        Assert.Contains(resueltas.Adjustments, a =>
            a.Contains("HP Oficina") && a.Contains("no imprime a doble cara"));
    }

    [Fact]
    public void SinColor_CaeAEscalaDeGrisesConAviso()
    {
        var pedidas = new PrintOptions { Color = ColorMode.Color };
        var resueltas = EffectiveOptionsResolver.Resolve(pedidas, PrinterCapabilities.BasicOneSide("HP Oficina"));
        Assert.Equal(ColorMode.Grayscale, resueltas.Effective.Color);
        Assert.Contains(resueltas.Adjustments, a => a.Contains("escala de grises"));
    }

    [Fact]
    public void PapelNoSoportado_UsaCartaComoRespaldoyAvisa()
    {
        var pedidas = new PrintOptions { Paper = PaperSizeKind.A4 };
        var soloCarta = new PrinterCapabilities
        {
            Name = "Brother Sencilla", AutoDuplex = false, Color = true,
            Papers = new[] { PaperSizeKind.Letter }
        };
        var resueltas = EffectiveOptionsResolver.Resolve(pedidas, soloCarta);
        Assert.Equal(PaperSizeKind.Letter, resueltas.Effective.Paper);
        Assert.Contains(resueltas.Adjustments, a => a.Contains("A4") && a.Contains("Carta"));
    }

    [Fact]
    public void CopiasInvalidas_SeCorrigenAlMinimo()
    {
        var resueltas = EffectiveOptionsResolver.Resolve(new PrintOptions { Copies = 0 }, DuplexColorCarta);
        Assert.Equal(1, resueltas.Effective.Copies);
    }

    [Fact]
    public void SinDobleCaraPeroConDobleCaraManual_ElAvisoSigueExplicandoLaCausa()
    {
        var manualDuplex = new PrinterCapabilities
        {
            Name = "Epson Manual", AutoDuplex = false, ManualDuplex = true, Color = true,
            Papers = new[] { PaperSizeKind.Letter }
        };
        var resueltas = EffectiveOptionsResolver.Resolve(new PrintOptions { Duplex = DuplexMode.LongEdge }, manualDuplex);
        Assert.Equal(DuplexMode.None, resueltas.Effective.Duplex);
        Assert.Contains(resueltas.Adjustments, a => a.Contains("de forma automática"));
    }

    [Fact]
    public void OpcionesEfectivas_SeCalculanAntesDelResumen_MitigacionTabla9()
    {
        // Tabla 9: “el resumen muestra las opciones efectivas que reporta la impresora,
        // no solo las pedidas”. Integración de resolver + resumen.
        var pedidas = new PrintOptions { Duplex = DuplexMode.LongEdge, Paper = PaperSizeKind.A4 };
        var resueltas = EffectiveOptionsResolver.Resolve(pedidas, PrinterCapabilities.BasicOneSide("HP Oficina"));

        var resumen = ImpresionLotes.Core.Summary.PrintSummaryCalculator.Calculate(
            new[] { TestData.File("a", 2, 1, 2) }, resueltas.Effective);

        Assert.Equal("Una cara · Carta · 1 copia · Intercalado", resumen.OptionsLine);
    }
}
