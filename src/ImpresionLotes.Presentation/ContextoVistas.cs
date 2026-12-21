namespace ImpresionLotes.Presentation;

/// <summary>
/// Ejecuta una acción en el hilo de la interfaz. En WPF es el despachador de la
/// aplicación; en las pruebas, se ejecuta al instante (o se encola para revisarlo).
/// </summary>
public interface IProgramadorUi
{
    void EnHiloUi(Action accion);
}

/// <summary>
/// Convierte los bytes PNG del render en la imagen que muestra la UI. En WPF es
/// un BitmapImage congelado; los view models solo lo trasladan, así que en las
/// pruebas basta con conservar los bytes.
/// </summary>
public interface ICreadorMiniaturas
{
    object Crear(byte[] png);
}

/// <summary>
/// Todo lo que los view models necesitan del mundo exterior (§8.1): servicios de
/// dominio, diálogos y utilidades de hilo/imagen. Se construye una sola vez al
/// iniciar la aplicación y se pasa de ventana en ventana.
/// </summary>
public sealed class ContextoVistas
{
    public required IServiciosApp Servicios { get; init; }

    public required IDialogos Dialogos { get; init; }

    public required IProgramadorUi Programador { get; init; }

    public required ICreadorMiniaturas CreadorMiniaturas { get; init; }
}
