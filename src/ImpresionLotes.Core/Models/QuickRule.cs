namespace ImpresionLotes.Core.Models;

/// <summary>Tipos de regla rápida global (RF-04).</summary>
public enum QuickRuleKind
{
    /// <summary>“Todas”: selecciona todas las páginas de todos los archivos.</summary>
    All,

    /// <summary>“Ninguna”: desmarca todo el lote.</summary>
    None,

    /// <summary>“Pares”: páginas pares de cada archivo.</summary>
    Even,

    /// <summary>“Impares”: páginas impares de cada archivo.</summary>
    Odd,

    /// <summary>“Rango”: aplica un rango escrito (misma sintaxis que RF-05) a todos los archivos.</summary>
    Range,

    /// <summary>Regla estrella: “Página N de cada archivo”, con N = 2 por defecto.</summary>
    PageN
}

/// <summary>
/// Una regla rápida global aplicable al lote completo en un solo clic (RF-04).
/// La regla estrella <see cref="QuickRuleKind.PageN"/> es el motivo del producto.
/// </summary>
public sealed record QuickRule
{
    public required QuickRuleKind Kind { get; init; }

    /// <summary>Valor N de la regla estrella. Valor de fábrica: 2.</summary>
    public int PageNumber { get; init; } = 2;

    /// <summary>Texto de rangos para la regla “Rango” (sintaxis “1-3, 5, 8-”).</summary>
    public string? RangeText { get; init; }

    /// <summary>Nombre visible en la interfaz, en español de México.</summary>
    public string DisplayName => Kind switch
    {
        QuickRuleKind.All => "Todas",
        QuickRuleKind.None => "Ninguna",
        QuickRuleKind.Even => "Pares",
        QuickRuleKind.Odd => "Impares",
        QuickRuleKind.Range => "Rango",
        QuickRuleKind.PageN => StarName,
        _ => Kind.ToString()
    };

    /// <summary>Nombre de la regla estrella con su N: “Página 2 de cada archivo”.</summary>
    public string StarName => $"Página {PageNumber} de cada archivo";

    /// <summary>La regla estrella de fábrica: Página 2 de cada archivo.</summary>
    public static QuickRule Star(int n = 2) => new() { Kind = QuickRuleKind.PageN, PageNumber = n };
}
