using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImpresionLotes.Core;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Rules;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Core.Summary;
using ImpresionLotes.Presentation.ViewModels;

namespace ImpresionLotes.Presentation.ViewModels;

/// <summary>
/// Estado y comandos de la ventana principal: lista de archivos, reglas rápidas y
/// barra de resumen. Usa el motor de reglas y el calculador de resumen de Core,
/// así la lógica es exactamente la que prueban los tests (RNF-04).
/// No conoce ninguna ventana concreta: los diálogos entran por <see cref="IDialogos"/>,
/// de modo que este view model se puede probar con xUnit en cualquier plataforma.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly ContextoVistas _ui;
    private readonly SelectionEngine _engine = new();

    [ObservableProperty] private bool _modoAvanzado;
    [ObservableProperty] private int _paginaN = 2;
    [ObservableProperty] private string _textoRango = "1-3, 5, 8-";
    [ObservableProperty] private string _resumenTexto = Messages.SummaryBar(0, 0);
    [ObservableProperty] private bool _puedeImprimir;
    [ObservableProperty] private string _estadoCarga = "";

    public ObservableCollection<ArchivoItemViewModel> Archivos { get; } = new();

    public bool NoHaySeleccion => !PuedeImprimir;

    public bool ZonaArrastreGrande => Archivos.Count == 0;

    /// <summary>Regla activa para la preferencia “aplicar automáticamente al agregar” (RF-04).</summary>
    private Preferencias PreferenciasGuardadas => _ui.Servicios.Preferencias.Valores;

    public MainWindowViewModel(ContextoVistas ui)
    {
        _ui = ui;
    }

    partial void OnModoAvanzadoChanged(bool value)
    {
        foreach (var archivo in Archivos)
            archivo.NotificarVistaAvanzada(value);
    }

    public void CargarPreferencias()
    {
        ModoAvanzado = PreferenciasGuardadas.ModoAvanzado;
        PaginaN = PreferenciasGuardadas.ReglaAutomaticaN;
    }

    // ── Carga de archivos (RF-01, RF-02) ───────────────────────────────────

    [RelayCommand]
    private async Task ElegirArchivos()
    {
        var rutas = _ui.Dialogos.ElegirArchivosPdf();
        if (rutas is null || rutas.Count == 0)
            return;

        await AgregarArchivosAsync(rutas);
    }

    public void AgregarArchivos(IReadOnlyList<string> rutas) =>
        _ = AgregarArchivosAsync(rutas);

    /// <summary>Agrega los PDF a la lista (público y esperable para poder probarlo de extremo a extremo).</summary>
    public async Task AgregarArchivosAsync(IReadOnlyList<string> rutas)
    {
        foreach (var ruta in rutas)
        {
            if (Archivos.Any(a => string.Equals(a.Ruta, ruta, StringComparison.OrdinalIgnoreCase)))
                continue;   // duplicados: se ignoran con aviso discreto (RF-01)

            try
            {
                var info = await _ui.Servicios.Pdf.OpenAsync(ruta);
                var archivo = new ArchivoItemViewModel(
                    new BatchFile { Path = ruta, TotalPages = info.TotalPages },
                    _ui, NotificarCambioSeleccion);
                archivo.RegistrarQuitar(QuitarArchivo);
                archivo.NotificarVistaAvanzada(ModoAvanzado);

                // Preferencia: al agregar archivos, aplicar automáticamente la regla
                // activa (regla estrella por defecto) — así el caso CU-01 se resuelve
                // soltando los archivos y pulsando Imprimir.
                if (PreferenciasGuardadas.ReglaAutomatica)
                    AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.PageN, PageNumber = PaginaN }, avisarManual: false, soloNuevos: archivo);

                Archivos.Add(archivo);
            }
            catch (PdfProtectedException ex)
            {
                _ui.Dialogos.Aviso(ex.Message, "Archivo protegido");
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                _ui.Dialogos.Aviso(Messages.FileDamaged(PathUtil.GetFileName(ruta)), "No se pudo abrir");
            }
        }

        ActualizarResumen();
    }

    [RelayCommand]
    private void QuitarArchivo(ArchivoItemViewModel archivo)
    {
        Archivos.Remove(archivo);
        ActualizarResumen();
    }

    [RelayCommand]
    private void Vaciar()
    {
        Archivos.Clear();
        ActualizarResumen();
    }

    // ── Reglas rápidas (RF-04) ─────────────────────────────────────────────

    [RelayCommand]
    private void AplicarReglaEstrella() =>
        AplicarReglaInterna(QuickRule.Star(PaginaN), avisarManual: true, soloNuevos: null);

    [RelayCommand]
    private void AplicarTodas() => AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.All }, true, null);

    [RelayCommand]
    private void AplicarNinguna() => AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.None }, true, null);

    [RelayCommand]
    private void AplicarPares() => AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.Even }, true, null);

    [RelayCommand]
    private void AplicarImpares() => AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.Odd }, true, null);

    [RelayCommand]
    private void AplicarRango() =>
        AplicarReglaInterna(new QuickRule { Kind = QuickRuleKind.Range, RangeText = TextoRango }, true, null);

    private void AplicarReglaInterna(QuickRule regla, bool avisarManual, ArchivoItemViewModel? soloNuevos)
    {
        var objetivo = soloNuevos is null
            ? Archivos.Select(a => a.Modelo).ToList()
            : new List<BatchFile> { soloNuevos.Modelo };

        // RF-04/CU-03: si hay marcas manuales, se avisa antes de sobrescribir.
        if (avisarManual && SelectionEngine.GetFilesWithManualSelection(objetivo) is { Count: > 0 } conManual)
        {
            if (!_ui.Dialogos.ConfirmarSobrescribirManuales(conManual.Count))
                return;
        }

        var resultado = _engine.ApplyRule(objetivo, regla);
        IEnumerable<ArchivoItemViewModel> afectados =
            soloNuevos is null ? Archivos : new[] { soloNuevos };
        foreach (var archivo in afectados)
            archivo.SincronizarDesdeModelo();

        if (resultado.HasErrors)
            _ui.Dialogos.Aviso(string.Join("\n", resultado.Errors), "La regla no se pudo aplicar");

        ActualizarResumen();
    }

    // ── Resumen e impresión (RF-06, RF-07) ─────────────────────────────────

    public PrintOptions OpcionesActuales()
    {
        var p = PreferenciasGuardadas;
        return new PrintOptions
        {
            Duplex = p.DuplexPreferido,
            Paper = p.PapelPreferido,
            Copies = ModoAvanzado ? p.Copias : 1,
            Collate = true,
            Color = ModoAvanzado ? p.Color : ColorMode.Auto,
            Quality = ModoAvanzado ? p.Calidad : PrintQuality.Normal,
            Order = ModoAvanzado ? p.Orden : PrintOrder.ListOrder,
            JobMode = ModoAvanzado ? p.Envio : JobMode.Combined
        };
    }

    public PrintSummary CalcularResumen() =>
        PrintSummaryCalculator.Calculate(Archivos.Select(a => a.Modelo).ToList(), OpcionesActuales());

    private void ActualizarResumen()
    {
        var resumen = CalcularResumen();
        ResumenTexto = resumen.SummaryBarText;
        PuedeImprimir = resumen.TotalPrintedPages > 0;
        OnPropertyChanged(nameof(NoHaySeleccion));
        OnPropertyChanged(nameof(ZonaArrastreGrande));
    }

    /// <summary>Llamado por los ArchivoItemViewModel cuando cambia la selección.</summary>
    internal void NotificarCambioSeleccion() => ActualizarResumen();

    [RelayCommand]
    private void Imprimir()
    {
        var opciones = OpcionesActuales();
        var resumen = CalcularResumen();
        _ui.Dialogos.AbrirResumenImpresion(resumen, Archivos.Select(a => a.Modelo).ToList(), opciones);
        ActualizarResumen();
    }

    [RelayCommand]
    private void AbrirPreferencias()
    {
        _ui.Dialogos.AbrirPreferencias();
        CargarPreferencias();
    }
}
