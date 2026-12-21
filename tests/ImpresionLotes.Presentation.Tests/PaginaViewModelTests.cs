using Xunit;
using System.IO;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.Tests;

/// <summary>
/// Pruebas de una miniatura numerada (RF-03): marcar y desmarcar, sincronía con
/// el modelo y carga de la miniatura en segundo plano con caché (RNF-02).
/// </summary>
public class PaginaViewModelTests
{
    private static async Task<(EscenarioMainWindow Escenario, ArchivoItemViewModel Archivo)> Archivo(
        int paginas = 5, Preferencias? preferencias = null)
    {
        var escenario = new EscenarioMainWindow(preferencias ?? new Preferencias { ReglaAutomatica = false });
        var archivo = await escenario.AgregarAsync("a.pdf", paginas);
        return (escenario, archivo);
    }

    /// <summary>PDF con respaldo real en disco: la miniatura consulta su fecha de modificación.</summary>
    private static async Task<(EscenarioMainWindow Escenario, ArchivoItemViewModel Archivo)> ArchivoEnDiscoAsync(int paginas)
    {
        var escenario = new EscenarioMainWindow(new Preferencias { ReglaAutomatica = false });
        var carpeta = Path.Combine(Path.GetTempPath(), "pruebas-impresionlotes-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(carpeta);
        var ruta = Path.Combine(carpeta, "con-miniatura.pdf");
        await File.WriteAllTextAsync(ruta, "pdf simulado");
        escenario.Pdf.Registrar(ruta, paginas);
        await escenario.Vm.AgregarArchivosAsync(new[] { ruta });
        return (escenario, escenario.Vm.Archivos[0]);
    }

    [Fact]
    public async Task AlternarMarca_MarcaLaPaginaComoManual()
    {
        var (_, archivo) = await Archivo(paginas: 5);
        var pagina = archivo.Paginas[1];

        Assert.False(pagina.Marcada);

        pagina.AlternarMarca();

        Assert.True(pagina.Marcada);
        Assert.Contains(2, archivo.Modelo.SelectedPages);
        Assert.True(archivo.Modelo.HasManualSelection);   // clic = edición manual (RF-03)
    }

    [Fact]
    public async Task AlternarMarca_DosVecesDesmarca()
    {
        var (_, archivo) = await Archivo(paginas: 5);
        var pagina = archivo.Paginas[2];

        pagina.AlternarMarca();
        pagina.AlternarMarca();

        Assert.False(pagina.Marcada);
        Assert.DoesNotContain(3, archivo.Modelo.SelectedPages);
    }

    [Fact]
    public async Task RefrescarMarca_SigueAlModeloAunqueCambiePorFuera()
    {
        var (_, archivo) = await Archivo(paginas: 5);
        var pagina = archivo.Paginas[4];

        archivo.Modelo.SelectPage(5, SelectionOrigin.Rule);   // p. ej. una regla aplicada directo al modelo
        pagina.RefrescarMarca();

        Assert.True(pagina.Marcada);
    }

    [Fact]
    public async Task AlternarMarca_NotificaALaVentanaPrincipalParaActualizarElResumen()
    {
        var (escenario, archivo) = await Archivo(paginas: 5);
        Assert.False(escenario.Vm.PuedeImprimir);

        archivo.Paginas[0].AlternarMarca();

        Assert.True(escenario.Vm.PuedeImprimir);
        Assert.Equal(Messages.SummaryBar(1, 1), escenario.Vm.ResumenTexto);
    }

    [Fact]
    public async Task CargarMiniatura_SeGeneraEnSegundoPlanoYSePublicaUnaSolaVez()
    {
        var (escenario, archivo) = await ArchivoEnDiscoAsync(paginas: 3);
        var pagina = archivo.Paginas[1];

        pagina.CargarMiniatura();
        await EsperarAsync(() => pagina.Miniatura is not null);

        Assert.NotNull(pagina.Miniatura);
        Assert.IsType<byte[]>(pagina.Miniatura);              // el creador simulado conserva los bytes
        Assert.Equal(1, escenario.Cache.Peticiones);          // pasó por la caché (§8.3)
        Assert.Single(escenario.Creador.Creadas);

        // Ya cargada: no se vuelve a pedir (RNF-02, sin trabajo repetido).
        pagina.CargarMiniatura();
        Assert.Equal(1, escenario.Cache.Peticiones);
    }

    [Fact]
    public async Task CargarMiniatura_SePidePorCadaPaginaExpandida()
    {
        var (escenario, archivo) = await ArchivoEnDiscoAsync(paginas: 3);

        archivo.AlternarExpansionCommand.Execute(null);       // expandir la fila carga sus miniaturas

        await EsperarAsync(() => archivo.Paginas.All(p => p.Miniatura is not null));
        Assert.Equal(3, escenario.Cache.Peticiones);
    }

    [Fact]
    public async Task AbrirVistaAmpliada_AbreLaVentanaConArchivoYPagina()
    {
        var (escenario, archivo) = await ArchivoEnDiscoAsync(paginas: 3);
        var pagina = archivo.Paginas[1];

        pagina.AbrirVistaAmpliada();
        await EsperarAsync(() => escenario.Dialogos.VistasAmpliadas.Count == 1);

        var (imagen, titulo) = escenario.Dialogos.VistasAmpliadas[0];
        Assert.NotNull(imagen);
        Assert.Equal("con-miniatura.pdf · Página 2", titulo);
    }

    /// <summary>Espera activa corta: la miniatura se dibuja en un hilo de fondo.</summary>
    private static async Task EsperarAsync(Func<bool> condicion)
    {
        for (var intento = 0; intento < 200 && !condicion(); intento++)
            await Task.Delay(10);

        Assert.True(condicion(), "La condición no se cumplió a tiempo (miniatura o ventana asíncrona).");
    }
}
