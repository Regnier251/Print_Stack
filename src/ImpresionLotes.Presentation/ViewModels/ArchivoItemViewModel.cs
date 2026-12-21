using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Ranges;
using ImpresionLotes.Presentation;

namespace ImpresionLotes.Presentation.ViewModels;

/// <summary>
/// Una fila de la lista de archivos (RF-02): nombre, total de páginas, páginas
/// seleccionadas, aviso, campo de rangos sincronizado (RF-05) y rejilla de
/// miniaturas al expandir (RF-03).
/// </summary>
public partial class ArchivoItemViewModel : ObservableObject
{
    private readonly ContextoVistas _ui;
    private readonly Action _avisarCambioVista;
    private bool _sincronizando;

    public BatchFile Modelo { get; }

    public string Ruta => Modelo.Path;
    public string Nombre => Modelo.FileName;
    public int TotalPaginas => Modelo.TotalPages;

    [ObservableProperty] private bool _expandido;
    [ObservableProperty] private string _textoRango = "";
    [ObservableProperty] private string? _aviso;
    [ObservableProperty] private int _paginasSeleccionadas;
    [ObservableProperty] private bool _modoAvanzado;

    public bool TieneAviso => Aviso is not null;

    public ObservableCollection<PaginaViewModel> Paginas { get; }

    public ArchivoItemViewModel(BatchFile modelo, ContextoVistas ui, Action avisarCambioVista)
    {
        Modelo = modelo;
        _ui = ui;
        _avisarCambioVista = avisarCambioVista;

        Paginas = new ObservableCollection<PaginaViewModel>(
            Enumerable.Range(1, modelo.TotalPages)
                      .Select(n => new PaginaViewModel(this, n, ui)));

        SincronizarDesdeModelo();
    }

    /// <summary>Refresca textos, avisos y conteos desde el modelo tras aplicar una regla.</summary>
    public void SincronizarDesdeModelo()
    {
        _sincronizando = true;
        TextoRango = PageRangeParser.Format(Modelo.SelectedPages);
        _sincronizando = false;

        Aviso = Modelo.Warning;
        PaginasSeleccionadas = Modelo.SelectedPages.Count;
        OnPropertyChanged(nameof(TieneAviso));
        OnPropertyChanged(nameof(Nombre));
        OnPropertyChanged(nameof(TotalPaginas));

        foreach (var pagina in Paginas)
            pagina.RefrescarMarca();
    }

    /// <summary>Llamado por las miniaturas cuando la persona marca o desmarca.</summary>
    internal void PaginaCambio()
    {
        TextoRango = PageRangeParser.Format(Modelo.SelectedPages);
        PaginasSeleccionadas = Modelo.SelectedPages.Count;
        _avisarCambioVista();
    }

    /// <summary>
    /// Edición del campo de rangos: se valida en vivo; el texto inválido no se envía
    /// a impresión (RF-05). El texto y las miniaturas están sincronizados.
    /// </summary>
    partial void OnTextoRangoChanged(string value)
    {
        if (_sincronizando)
            return;

        var resultado = PageRangeParser.Parse(value, Modelo.TotalPages);
        if (!resultado.IsValid)
            return;   // se muestra el error en vivo en el tooltip; no se aplica

        Modelo.ClearSelection();
        foreach (var pagina in resultado.Pages)
            Modelo.SelectPage(pagina, SelectionOrigin.Manual);

        foreach (var pagina in Paginas)
            pagina.RefrescarMarca();

        PaginasSeleccionadas = Modelo.SelectedPages.Count;
        _avisarCambioVista();
    }

    /// <summary>Mensaje de error en vivo del campo de rangos, para el tooltip.</summary>
    public string? ErrorRango
    {
        get
        {
            var resultado = PageRangeParser.Parse(TextoRango, Modelo.TotalPages);
            return resultado.IsValid ? null : string.Join("\n", resultado.Errors);
        }
    }

    [RelayCommand]
    private void AlternarExpansion()
    {
        Expandido = !Expandido;
        if (Expandido)
            foreach (var pagina in Paginas)
                pagina.CargarMiniatura();
    }

    [RelayCommand]
    private void Quitar() => _quitarHandler?.Invoke(this);

    private Action<ArchivoItemViewModel>? _quitarHandler;

    /// <summary>Registra quién quita archivos (la ventana principal, que posee la lista).</summary>
    public void RegistrarQuitar(Action<ArchivoItemViewModel> handler) => _quitarHandler = handler;

    internal void NotificarVistaAvanzada(bool modo) => ModoAvanzado = modo;
}
