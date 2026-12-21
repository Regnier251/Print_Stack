namespace ImpresionLotes.Core.Models;

/// <summary>Doble cara (§6.4). Solo se ofrece si la impresora la soporta de forma automática.</summary>
public enum DuplexMode
{
    /// <summary>Una cara: cada hoja por un solo lado, compatible con cualquier impresora.</summary>
    None,

    /// <summary>Doble cara por borde largo: la hoja se voltea como página de libro (lo normal).</summary>
    LongEdge,

    /// <summary>Doble cara por borde corto: se voltea de abajo hacia arriba (páginas horizontales).</summary>
    ShortEdge
}

/// <summary>Tamaño de papel (§6.5). Carta es el estándar de oficina en México.</summary>
public enum PaperSizeKind
{
    /// <summary>Carta: 21.6 × 27.9 cm. Predeterminado.</summary>
    Letter,

    /// <summary>A4: 21.0 × 29.7 cm, estándar internacional.</summary>
    A4,

    /// <summary>Oficio, disponible en modo avanzado.</summary>
    Legal
}

/// <summary>Ajuste cuando el tamaño del PDF no coincide con el papel (§6.5).</summary>
public enum ScalingMode
{
    /// <summary>Ajustar a la página: se escala levemente para que quepa completo. Predeterminado.</summary>
    Fit,

    /// <summary>Tamaño real: se respeta la escala original y puede recortarse en los bordes.</summary>
    Actual,

    /// <summary>Escala manual, solo modo avanzado.</summary>
    Custom
}

/// <summary>Color del trabajo (§6.6).</summary>
public enum ColorMode
{
    /// <summary>Según el documento (automático), modo básico.</summary>
    Auto,

    /// <summary>Color, respetando los colores originales.</summary>
    Color,

    /// <summary>Escala de grises: ahorra tinta o tóner.</summary>
    Grayscale,

    /// <summary>Blanco y negro.</summary>
    BlackAndWhite
}

/// <summary>Calidad de impresión (§6.7). Solo aparece en modo avanzado.</summary>
public enum PrintQuality
{
    /// <summary>Borrador: más rápida y económica.</summary>
    Draft,

    /// <summary>Normal: el equilibrio de todos los días. Predeterminado.</summary>
    Normal,

    /// <summary>Alta: para entregas formales.</summary>
    High
}

/// <summary>Orden del lote (§6.8).</summary>
public enum PrintOrder
{
    /// <summary>Orden de la lista de archivos y orden natural de páginas. Predeterminado.</summary>
    ListOrder,

    /// <summary>Orden inverso: de la última página a la primera (impresoras que apilan boca arriba).</summary>
    Reverse
}

/// <summary>Cómo se agrupa el lote en la cola de Windows (§6.9).</summary>
public enum JobMode
{
    /// <summary>Un solo trabajo combinado: más rápido. Predeterminado.</summary>
    Combined,

    /// <summary>Un trabajo por archivo: permite pausar o cancelar un archivo concreto.</summary>
    PerFile
}

/// <summary>
/// Opciones de impresión del lote (capítulo 6). Los valores predeterminados son los
/// de fábrica de la tabla 5, modo básico. La interfaz las recuerda entre sesiones (RF-08).
/// </summary>
public sealed record PrintOptions
{
    public DuplexMode Duplex { get; init; } = DuplexMode.None;
    public PaperSizeKind Paper { get; init; } = PaperSizeKind.Letter;
    public ScalingMode Scaling { get; init; } = ScalingMode.Fit;
    public ColorMode Color { get; init; } = ColorMode.Auto;
    public PrintQuality Quality { get; init; } = PrintQuality.Normal;
    public PrintOrder Order { get; init; } = PrintOrder.ListOrder;
    public JobMode JobMode { get; init; } = JobMode.Combined;

    /// <summary>Copias del lote completo (§6.2). Mínimo 1.</summary>
    public int Copies { get; init; } = 1;

    /// <summary>Intercalado (cotejo): juegos completos listos para repartir (§6.3). Predeterminado: activado.</summary>
    public bool Collate { get; init; } = true;

    /// <summary>Escala manual cuando <see cref="Scaling"/> es <see cref="ScalingMode.Custom"/>. Entre 0.25 y 4.0.</summary>
    public double CustomScale { get; init; } = 1.0;

    /// <summary>Nombre legible del modo de doble cara para la línea de opciones del resumen (§7.2).</summary>
    public string DuplexName => Duplex switch
    {
        DuplexMode.None => "una-cara",
        DuplexMode.LongEdge => "borde-largo",
        DuplexMode.ShortEdge => "borde-corto",
        _ => Duplex.ToString()
    };

    /// <summary>Etiqueta en español del modo de doble cara.</summary>
    public string DuplexLabel => Duplex switch
    {
        DuplexMode.None => "Una cara",
        DuplexMode.LongEdge => "Doble cara (borde largo)",
        DuplexMode.ShortEdge => "Doble cara (borde corto)",
        _ => Duplex.ToString()
    };

    /// <summary>Nombre del tamaño de papel tal como se guarda en el .lote (capítulo 10).</summary>
    public string PaperName => Paper switch
    {
        PaperSizeKind.Letter => "carta",
        PaperSizeKind.A4 => "a4",
        PaperSizeKind.Legal => "oficio",
        _ => Paper.ToString()
    };

    /// <summary>Etiqueta en español del tamaño de papel.</summary>
    public string PaperLabel => Paper switch
    {
        PaperSizeKind.Letter => "Carta",
        PaperSizeKind.A4 => "A4",
        PaperSizeKind.Legal => "Oficio",
        _ => Paper.ToString()
    };
}
