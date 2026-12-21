using ImpresionLotes.Core.Models;

namespace ImpresionLotes.Presentation;

/// <summary>
/// Preferencias de la persona usuaria (§7.3): solo lo que cambia el comportamiento
/// cotidiano. Se recuerdan entre sesiones (RF-08) en JSON legible, excepto el modo
/// dúplex, que inicia en una cara y solo se conserva durante la sesión actual.
/// </summary>
public sealed record Preferencias
{
    /// <summary>“Al agregar archivos, aplicar automáticamente la regla activa” (RF-04).</summary>
    public bool ReglaAutomatica { get; init; } = true;

    /// <summary>N de la regla estrella para la aplicación automática. Fábrica: 2.</summary>
    public int ReglaAutomaticaN { get; init; } = 2;

    /// <summary>Modo dúplex solo para la sesión actual; cada inicio comienza a una cara.</summary>
    public DuplexMode DuplexPreferido { get; init; } = DuplexMode.None;
    public PaperSizeKind PapelPreferido { get; init; } = PaperSizeKind.Letter;
    public ColorMode Color { get; init; } = ColorMode.Auto;
    public PrintQuality Calidad { get; init; } = PrintQuality.Normal;
    public int Copias { get; init; } = 1;
    public PrintOrder Orden { get; init; } = PrintOrder.ListOrder;
    public JobMode Envio { get; init; } = JobMode.Combined;

    /// <summary>“Ver la confirmación final” (§7.3): algunas personas con práctica imprimirán directo.</summary>
    public bool VerConfirmacionFinal { get; init; } = true;

    public bool ModoAvanzado { get; init; }
}

/// <summary>Acceso a las preferencias guardadas (implementado por el proyecto de UI real).</summary>
public interface IAlmacenPreferencias
{
    Preferencias Valores { get; }

    /// <summary>Persiste los valores; de fallar el disco, la implementación real reporta el problema.</summary>
    void Guardar(Preferencias valores);
}
