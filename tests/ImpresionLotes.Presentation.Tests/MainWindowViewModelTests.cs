using Xunit;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Rules;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.Tests;

/// <summary>
/// Pruebas de la ventana principal (§7.1) a nivel de view model: carga de
/// archivos (RF-01/RF-02), reglas rápidas (RF-04), resumen e impresión (RF-06/RF-07)
/// y preferencias. Aquí vive el caso estrella CU-01 de extremo a extremo.
/// </summary>
public class MainWindowViewModelTests
{
    // ── CU-01: el caso estrella, de extremo a extremo ────────────────────────

    [Fact]
    public async Task CU01_DosArchivosYImprimir_ResumenConLaPagina2DeCadaUno()
    {
        using var escenario = new EscenarioMainWindow();

        await escenario.AgregarAsync("a.pdf", 5);
        await escenario.AgregarAsync("b.pdf", 3);

        // Preferencia por defecto: regla estrella automática con N = 2 (RF-04).
        Assert.Equal(2, escenario.Vm.Archivos.Count);
        Assert.All(escenario.Vm.Archivos, a => Assert.Equal(new[] { 2 }, a.Modelo.SelectedPages));

        // El resumen de la barra ya refleja lo que saldrá (RF-06).
        Assert.True(escenario.Vm.PuedeImprimir);
        Assert.Equal(Messages.SummaryBar(2, 2), escenario.Vm.ResumenTexto);

        // Un clic en Imprimir abre la confirmación con exactamente esas páginas (RF-07).
        escenario.Vm.ImprimirCommand.Execute(null);

        var abierto = Assert.Single(escenario.Dialogos.ResumenesAbiertos);
        Assert.Equal(2, abierto.Resumen.TotalPrintedPages);
        Assert.Equal(2, abierto.Resumen.TotalSheets);
        Assert.Equal(new[] { (a: "a.pdf", p: 2), (a: "b.pdf", p: 2) },
            abierto.Resumen.JobItems.Select(i => (a: i.FileName, p: i.PageNumber)));
    }

    [Fact]
    public async Task CU01_ArchivoDeUnaSolaPagina_QuedaConAvisoYExcluido()
    {
        using var escenario = new EscenarioMainWindow();

        await escenario.AgregarAsync("solo.pdf", 1);

        var archivo = Assert.Single(escenario.Vm.Archivos);
        Assert.Empty(archivo.Modelo.SelectedPages);
        Assert.Equal(Messages.FileLacksPage(2), archivo.Aviso);   // aviso visible en la fila (RF-04)
        Assert.True(archivo.TieneAviso);
        Assert.False(escenario.Vm.PuedeImprimir);                 // sin páginas: no se imprime (RF-06)
    }

    // ── Carga de archivos (RF-01, RF-02) ────────────────────────────────────

    [Fact]
    public async Task Agregar_UnArchivoDuplicado_SeIgnora()
    {
        using var escenario = new EscenarioMainWindow();

        await escenario.AgregarAsync("a.pdf", 5);
        await escenario.AgregarAsync("a.pdf", 5);

        Assert.Single(escenario.Vm.Archivos);
    }

    [Fact]
    public async Task Agregar_PdfProtegido_MuestraAvisoYNoSeAgrega()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Pdf.Registrar("privado.pdf", 5, protegido: true);

        await escenario.Vm.AgregarArchivosAsync(new[] { "privado.pdf" });

        Assert.Empty(escenario.Vm.Archivos);
        Assert.Equal(Messages.FileProtected("privado.pdf"), Assert.Single(escenario.Dialogos.Avisos));
    }

    [Fact]
    public async Task Agregar_PdfDañado_MuestraAvisoYNoSeAgrega()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Pdf.Registrar("roto.pdf", 5);

        // El motor simulado lanza IOException para rutas no registradas.
        await escenario.Vm.AgregarArchivosAsync(new[] { "no-existe.pdf" });

        Assert.Empty(escenario.Vm.Archivos);
        var aviso = Assert.Single(escenario.Dialogos.Avisos);
        Assert.Contains("no-existe.pdf", aviso);
        Assert.StartsWith("El archivo «no-existe.pdf» está dañado", aviso);
    }

    [Fact]
    public async Task Agregar_PdfDañado_NoImpideAgregarLosSiguientes()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Pdf.Registrar("correcto.pdf", 3);

        await escenario.Vm.AgregarArchivosAsync(new[] { "roto.pdf", "correcto.pdf" });

        Assert.Equal("correcto.pdf", Assert.Single(escenario.Vm.Archivos).Nombre);
        Assert.Single(escenario.Dialogos.Avisos);
    }

    [Fact]
    public async Task Agregar_ReglaAutomaticaDesactivada_LaListaQuedaSinMarcas()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });

        await escenario.AgregarAsync("a.pdf", 5);

        Assert.Empty(Assert.Single(escenario.Vm.Archivos).Modelo.SelectedPages);
        Assert.False(escenario.Vm.PuedeImprimir);
    }

    [Fact]
    public async Task Agregar_NPersonalizado_SeAplicaEseNumeroDePagina()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomaticaN = 5 });

        escenario.Vm.CargarPreferencias();     // como Window_Loaded en la app real
        await escenario.AgregarAsync("a.pdf", 8);

        Assert.Equal(new[] { 5 }, Assert.Single(escenario.Vm.Archivos).Modelo.SelectedPages);
    }

    [Fact]
    public async Task ElegirArchivos_Cancelado_NoAgregaNada()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Dialogos.ArchivosAElegir = null;

        await escenario.Vm.ElegirArchivosCommand.ExecuteAsync(null);

        Assert.Empty(escenario.Vm.Archivos);
    }

    [Fact]
    public async Task ElegirArchivos_ConRutas_LasAgregaALaLista()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Pdf.Registrar("elegido.pdf", 4);
        escenario.Dialogos.ArchivosAElegir = new[] { "elegido.pdf" };

        await escenario.Vm.ElegirArchivosCommand.ExecuteAsync(null);

        Assert.Single(escenario.Vm.Archivos, a => a.Nombre == "elegido.pdf");
    }

    // ── Reglas rápidas (RF-04) ──────────────────────────────────────────────

    [Fact]
    public async Task ReglasRapidas_TodasNingunaParesImpares()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        await escenario.AgregarAsync("a.pdf", 6);
        var modelo = escenario.Vm.Archivos[0].Modelo;

        escenario.Vm.AplicarTodasCommand.Execute(null);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, modelo.SelectedPages);

        escenario.Vm.AplicarNingunaCommand.Execute(null);
        Assert.Empty(modelo.SelectedPages);

        escenario.Vm.AplicarParesCommand.Execute(null);
        Assert.Equal(new[] { 2, 4, 6 }, modelo.SelectedPages);

        escenario.Vm.AplicarImparesCommand.Execute(null);
        Assert.Equal(new[] { 1, 3, 5 }, modelo.SelectedPages);
    }

    [Fact]
    public async Task ReglaEstrella_UsaLaPaginaNDeLaPantalla()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        await escenario.AgregarAsync("a.pdf", 6);

        escenario.Vm.PaginaN = 3;
        escenario.Vm.AplicarReglaEstrellaCommand.Execute(null);

        Assert.Equal(new[] { 3 }, escenario.Vm.Archivos[0].Modelo.SelectedPages);
    }

    [Fact]
    public async Task ReglaRango_SeAplicaATodosLosArchivosConSusTotales()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        await escenario.AgregarAsync("a.pdf", 4);
        await escenario.AgregarAsync("b.pdf", 6);

        escenario.Vm.TextoRango = "2-3";
        escenario.Vm.AplicarRangoCommand.Execute(null);

        Assert.All(escenario.Vm.Archivos, a => Assert.Equal(new[] { 2, 3 }, a.Modelo.SelectedPages));
    }

    [Fact]
    public async Task ReglaRango_Invalida_MuestraAvisoYNoCambiaLaSeleccion()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        var archivo = await escenario.AgregarAsync("a.pdf", 3);
        archivo.Modelo.SelectPage(1, SelectionOrigin.Manual);

        escenario.Vm.TextoRango = "9";   // el archivo solo tiene 3 páginas (RF-05)
        escenario.Vm.AplicarRangoCommand.Execute(null);

        Assert.NotEmpty(escenario.Dialogos.Avisos);
        Assert.Equal(new[] { 1 }, archivo.Modelo.SelectedPages);
    }

    [Fact]
    public async Task Regla_ConMarcasManuales_SiSeRechazaElAvisoNoSeSobrescribe()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        var archivo = await escenario.AgregarAsync("a.pdf", 4);
        archivo.Paginas[0].AlternarMarca();      // marca manual: página 1

        escenario.Dialogos.RespuestasSobrescribir.Enqueue(false);   // “No”
        escenario.Vm.AplicarTodasCommand.Execute(null);

        Assert.Equal(new[] { 1 }, archivo.Modelo.SelectedPages);
        Assert.True(archivo.Modelo.HasManualSelection);
    }

    [Fact]
    public async Task Regla_ConMarcasManuales_SiSeAceptaElAvisoSeSobrescribe()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ReglaAutomatica = false });
        var archivo = await escenario.AgregarAsync("a.pdf", 4);
        archivo.Paginas[0].AlternarMarca();

        escenario.Dialogos.RespuestasSobrescribir.Enqueue(true);    // “Sí”
        escenario.Vm.AplicarTodasCommand.Execute(null);

        Assert.Equal(new[] { 1, 2, 3, 4 }, archivo.Modelo.SelectedPages);
        Assert.False(archivo.Modelo.HasManualSelection);
    }

    // ── Resumen y opciones (RF-06, RF-08) ───────────────────────────────────

    [Fact]
    public async Task Resumen_SeActualizaAlQuitarYAlVaciar()
    {
        using var escenario = new EscenarioMainWindow();
        var a = await escenario.AgregarAsync("a.pdf", 5);
        var b = await escenario.AgregarAsync("b.pdf", 5);
        Assert.Equal(Messages.SummaryBar(2, 2), escenario.Vm.ResumenTexto);

        escenario.Vm.QuitarArchivoCommand.Execute(b);
        Assert.Equal(Messages.SummaryBar(1, 1), escenario.Vm.ResumenTexto);

        escenario.Vm.VaciarCommand.Execute(null);
        Assert.False(escenario.Vm.PuedeImprimir);
        Assert.True(escenario.Vm.ZonaArrastreGrande);   // la zona de arrastre vuelve a crecer (§7.1)
    }

    [Fact]
    public void Opciones_PorDefecto_UsaUnaCara()
    {
        using var escenario = new EscenarioMainWindow();

        Assert.Equal(DuplexMode.None, escenario.Vm.OpcionesActuales().Duplex);
    }

    [Fact]
    public void Opciones_DuplexCambiadoEnLaSesion_SeUsaEnElSiguienteTrabajo()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Preferencias.Guardar(escenario.Preferencias.Valores with
        {
            DuplexPreferido = DuplexMode.LongEdge
        });

        Assert.Equal(DuplexMode.LongEdge, escenario.Vm.OpcionesActuales().Duplex);
    }

    [Fact]
    public void Opciones_ModoSimple_AplicaPreferenciasDePapelYDobleCara()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { DuplexPreferido = DuplexMode.LongEdge, PapelPreferido = PaperSizeKind.A4, Copias = 3 });

        var opciones = escenario.Vm.OpcionesActuales();

        Assert.Equal(DuplexMode.LongEdge, opciones.Duplex);
        Assert.Equal(PaperSizeKind.A4, opciones.Paper);
        Assert.Equal(1, opciones.Copies);
        Assert.True(opciones.Collate);
        Assert.Equal(JobMode.Combined, opciones.JobMode);
    }

    [Fact]
    public void Opciones_ModoAvanzado_RespetaLasPreferencias()
    {
        var preferencias = new Preferencias
        {
            ModoAvanzado = true,
            DuplexPreferido = DuplexMode.LongEdge,
            PapelPreferido = PaperSizeKind.A4,
            Copias = 3,
            Color = ColorMode.Grayscale,
            Calidad = PrintQuality.Draft,
            Orden = PrintOrder.Reverse,
            Envio = JobMode.PerFile
        };
        using var escenario = new EscenarioMainWindow(preferencias);

        escenario.Vm.CargarPreferencias();
        var opciones = escenario.Vm.OpcionesActuales();

        Assert.Equal(DuplexMode.LongEdge, opciones.Duplex);
        Assert.Equal(PaperSizeKind.A4, opciones.Paper);
        Assert.Equal(3, opciones.Copies);
        Assert.Equal(ColorMode.Grayscale, opciones.Color);
        Assert.Equal(PrintQuality.Draft, opciones.Quality);
        Assert.Equal(PrintOrder.Reverse, opciones.Order);
        Assert.Equal(JobMode.PerFile, opciones.JobMode);
    }

    [Fact]
    public void CargarPreferencias_LevantElModoYLaReglaGuardados()
    {
        using var escenario = new EscenarioMainWindow(
            new Preferencias { ModoAvanzado = true, ReglaAutomaticaN = 7 });

        escenario.Vm.CargarPreferencias();

        Assert.True(escenario.Vm.ModoAvanzado);
        Assert.Equal(7, escenario.Vm.PaginaN);
    }

    [Fact]
    public void AbrirPreferencias_RecargaLosValoresGuardados()
    {
        using var escenario = new EscenarioMainWindow();
        escenario.Preferencias.Valores = escenario.Preferencias.Valores with
        {
            ReglaAutomaticaN = 9,
            ModoAvanzado = true
        };

        escenario.Vm.AbrirPreferenciasCommand.Execute(null);

        Assert.Equal(9, escenario.Vm.PaginaN);
        Assert.True(escenario.Vm.ModoAvanzado);
        Assert.Equal(1, escenario.Dialogos.VecesPreferencias);
    }
}
