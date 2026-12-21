namespace ImpresionLotes.Core.Models;

/// <summary>Origen de la selección de una página (RF-04, CU-03).</summary>
public enum SelectionOrigin
{
    /// <summary>La página quedó seleccionada por una regla rápida global.</summary>
    Rule,

    /// <summary>La página fue marcada a mano por la persona usuaria (excepción a la regla).</summary>
    Manual
}

/// <summary>
/// Un archivo PDF dentro del lote, con su selección de páginas.
/// Las páginas son 1-based, como las ve la persona usuaria.
/// </summary>
public sealed class BatchFile
{
    public required string Path { get; init; }

    /// <summary>Número total de páginas del PDF (conteo exacto, pilar del producto §3.3).</summary>
    public int TotalPages { get; init; }

    /// <summary>Selección de páginas, siempre en orden natural ascendente.</summary>
    public SortedSet<int> SelectedPages { get; } = new();

    /// <summary>Origen de la marca de cada página, para proteger las excepciones manuales (CU-03).</summary>
    public Dictionary<int, SelectionOrigin> Origins { get; } = new();

    /// <summary>Copias específicas de este archivo; null usa las copias globales (§6.2, modo avanzado).</summary>
    public int? Copies { get; set; }

    /// <summary>Pista del tamaño de papel de este PDF (por ejemplo “A4”), para avisar de mezcla de tamaños (§6.5).</summary>
    public string? PageSizeHint { get; set; }

    /// <summary>Aviso visible en la fila del archivo (por ejemplo “Este archivo no tiene página 2”).</summary>
    public string? Warning { get; set; }

    /// <summary>Nombre corto para mostrar en la interfaz.</summary>
    public string FileName => PathUtil.GetFileName(Path);

    public bool HasSelection => SelectedPages.Count > 0;

    /// <summary>Verdadero si alguna página quedó marcada a mano (RF-04: las reglas avisan antes de sobrescribir).</summary>
    public bool HasManualSelection => Origins.Values.Any(o => o == SelectionOrigin.Manual);

    /// <summary>Marca una página para impresión. Devuelve falso si la página no existe en el archivo.</summary>
    public bool SelectPage(int page, SelectionOrigin origin)
    {
        if (page < 1 || page > TotalPages)
            return false;

        SelectedPages.Add(page);

        // Una marca manual nunca se degrada a “regla”: la excepción hecha a mano tiene prioridad (CU-03).
        if (origin == SelectionOrigin.Manual || !Origins.ContainsKey(page))
            Origins[page] = origin;

        return true;
    }

    /// <summary>Desmarca una página.</summary>
    public bool DeselectPage(int page)
    {
        Origins.Remove(page);
        return SelectedPages.Remove(page);
    }

    /// <summary>Borra toda la selección del archivo, incluidos los orígenes.</summary>
    public void ClearSelection()
    {
        SelectedPages.Clear();
        Origins.Clear();
    }
}
