namespace ImpresionLotes.Core;

/// <summary>
/// Utilidades de ruta multiplataforma. Los lotes guardan rutas estilo Windows
/// («C:\Documentos\archivo.pdf»), y <c>System.IO.Path</c> solo reconoce el separador
/// del sistema operativo donde corre: en pruebas sobre Linux hay que cortar nombres
/// de archivo de forma independiente del separador.
/// </summary>
public static class PathUtil
{
    /// <summary>Nombre del archivo (último componente) sin importar si la ruta usa «\» o «/».</summary>
    public static string GetFileName(string path)
    {
        var idx = path.LastIndexOfAny(new[] { '\\', '/' });
        return idx < 0 ? path : path[(idx + 1)..];
    }
}
