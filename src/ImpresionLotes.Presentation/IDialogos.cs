using ImpresionLotes.Core.Models;
using ImpresionLotes.Core.Summary;

namespace ImpresionLotes.Presentation;

/// <summary>
/// Todas las interacciones de ventana que necesitan los view models: avisos,
/// confirmaciones, preguntas de texto y apertura de pantallas completas. Así la
/// lógica de presentación se puede probar con una implementación que registra
/// las llamadas y contesta lo que la prueba decida.
/// </summary>
public interface IDialogos
{
    /// <summary>
    /// RF-04/CU-03: pregunta si se sobrescriben las marcas manuales antes de
    /// aplicar una regla. Devuelve true solo si la persona acepta.
    /// </summary>
    bool ConfirmarSobrescribirManuales(int archivosConMarcasManuales);

    /// <summary>Aviso de un solo botón (archivo protegido, regla sin aplicar, etc.).</summary>
    void Aviso(string mensaje, string titulo);

    /// <summary>Diálogo del sistema para elegir PDF; null si se cancela (RF-01).</summary>
    IReadOnlyList<string>? ElegirArchivosPdf();

    /// <summary>Pantalla de resumen + impresión (RF-06, RF-07, RF-10, RF-11).</summary>
    void AbrirResumenImpresion(PrintSummary resumen, IReadOnlyList<BatchFile> archivos, PrintOptions opciones);

    /// <summary>Pantalla de preferencias (§7.3).</summary>
    void AbrirPreferencias();

    /// <summary>Vista ampliada de una página (RF-03). La imagen ya está renderizada.</summary>
    void AbrirVistaAmpliada(object imagen, string titulo);
}
