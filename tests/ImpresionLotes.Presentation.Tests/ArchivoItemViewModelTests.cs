using Xunit;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Rules;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.Tests;

/// <summary>
/// Pruebas de una fila de la lista de archivos (RF-02): sincronización del campo
/// de rangos con las miniaturas y con el modelo (RF-05), y avisos en la fila.
/// </summary>
public class ArchivoItemViewModelTests
{
    private static async Task<(EscenarioMainWindow Escenario, ArchivoItemViewModel Archivo)> Archivo(
        int paginas = 5, Preferencias? preferencias = null)
    {
        var escenario = new EscenarioMainWindow(preferencias ?? new Preferencias { ReglaAutomatica = false });
        var archivo = await escenario.AgregarAsync("a.pdf", paginas);
        return (escenario, archivo);
    }

    [Fact]
    public async Task Paginas_UnaMiniaturaPorPaginaNumeradasDesdeUno()
    {
        var (_, archivo) = await Archivo(paginas: 5);

        Assert.Equal(5, archivo.Paginas.Count);
        Assert.Equal(1, archivo.Paginas[0].Numero);
        Assert.Equal(5, archivo.Paginas[4].Numero);
        Assert.Equal("Página 3", archivo.Paginas[2].Etiqueta);
    }

    [Fact]
    public async Task TextoRangoValido_ActualizaModeloMiniaturasYResumen()
    {
        var (escenario, archivo) = await Archivo(paginas: 5);
        Assert.False(escenario.Vm.PuedeImprimir);   // parte sin marcas

        archivo.TextoRango = "1-2, 4";

        Assert.Equal(new[] { 1, 2, 4 }, archivo.Modelo.SelectedPages);
        Assert.True(archivo.Modelo.HasManualSelection);        // lo tecleado es manual (RF-05)
        Assert.Equal(3, archivo.PaginasSeleccionadas);
        Assert.True(archivo.Paginas[0].Marcada);
        Assert.False(archivo.Paginas[2].Marcada);
        Assert.True(archivo.Paginas[3].Marcada);
        Assert.True(escenario.Vm.PuedeImprimir);               // el resumen reaccionó (RF-06)
    }

    [Fact]
    public async Task TextoRangoInvalido_NoCambiaElModeloPeroReportaElError()
    {
        var (_, archivo) = await Archivo(paginas: 3);
        archivo.TextoRango = "1";
        var antes = archivo.Modelo.SelectedPages.ToList();

        archivo.TextoRango = "9";   // el archivo solo tiene 3 páginas (RF-05, error en vivo)

        Assert.Equal(antes, archivo.Modelo.SelectedPages);     // no se envía a impresión
        Assert.Equal(Messages.RangePageDoesNotExist(9, 3), archivo.ErrorRango);
    }

    [Fact]
    public async Task TextoRango_ConGuionFinalLlegaHastaLaUltimaPagina()
    {
        var (_, archivo) = await Archivo(paginas: 5);

        archivo.TextoRango = "3-";

        Assert.Equal(new[] { 3, 4, 5 }, archivo.Modelo.SelectedPages);
        Assert.Null(archivo.ErrorRango);
    }

    [Fact]
    public async Task MarcaDesdeMiniatura_ActualizaElTextoDeRangosYElConteo()
    {
        var (_, archivo) = await Archivo(paginas: 5);

        archivo.Paginas[1].AlternarMarca();

        Assert.Equal("2", archivo.TextoRango);
        Assert.Equal(1, archivo.PaginasSeleccionadas);

        archivo.Paginas[1].AlternarMarca();   // desmarcar

        Assert.Equal("", archivo.TextoRango);
        Assert.Equal(0, archivo.PaginasSeleccionadas);
    }

    [Fact]
    public async Task SincronizarDesdeModelo_TrasUnaReglaElTextoYLasMarcasSeRefrescan()
    {
        var (escenario, archivo) = await Archivo(paginas: 4);

        escenario.Vm.AplicarParesCommand.Execute(null);
        archivo.SincronizarDesdeModelo();

        Assert.Equal("2, 4", archivo.TextoRango);
        Assert.Equal(2, archivo.PaginasSeleccionadas);
        Assert.False(archivo.Paginas[0].Marcada);
        Assert.True(archivo.Paginas[1].Marcada);
    }

    [Fact]
    public async Task Aviso_TrasReglaQueNoPuedeCumplirse_SeVeEnLaFila()
    {
        using var escenario = new EscenarioMainWindow();   // regla estrella automática, N = 2
        var archivo = await escenario.AgregarAsync("corto.pdf", 1);

        Assert.Equal(Messages.FileLacksPage(2), archivo.Aviso);
        Assert.True(archivo.TieneAviso);
    }

    [Fact]
    public async Task Quitar_CommandDelegaEnLaVentanaPrincipal()
    {
        var (escenario, archivo) = await Archivo(paginas: 5);

        archivo.QuitarCommand.Execute(null);

        Assert.Empty(escenario.Vm.Archivos);
        Assert.False(escenario.Vm.PuedeImprimir);
    }

    [Fact]
    public async Task NombreYTotales_VienenDelModelo()
    {
        var (_, archivo) = await Archivo(paginas: 7);

        Assert.Equal("a.pdf", archivo.Nombre);
        Assert.Equal(7, archivo.TotalPaginas);
        Assert.Equal("a.pdf", archivo.Ruta);
    }
}
