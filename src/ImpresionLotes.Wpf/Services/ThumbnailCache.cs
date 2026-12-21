using System.IO;
using System.Security.Cryptography;
using System.Text;
using ImpresionLotes.Core.Services;
using ImpresionLotes.Presentation;

namespace ImpresionLotes.Wpf.Services;

/// <summary>
/// Caché de miniaturas en disco (§8.3): vive en la carpeta de datos del usuario,
/// con cuota de tamaño máximo y limpieza automática de las entradas más antiguas
/// al superarla, para que la carpeta no crezca sin límite.
/// </summary>
public sealed class ThumbnailCache : ICacheMiniaturas, IDisposable
{
    private readonly string _carpeta;
    private readonly long _cuotaBytes;
    private readonly SemaphoreSlim _candado = new(1, 1);

    public ThumbnailCache(string carpeta, long cuotaBytes)
    {
        _carpeta = carpeta;
        _cuotaBytes = cuotaBytes;
        Directory.CreateDirectory(carpeta);
    }

    /// <summary>Devuelve el PNG de la miniatura: de la caché si existe, renderizándolo si no.</summary>
    public async Task<byte[]> ObtenerAsync(string rutaPdf, DateTime modificado, int pagina, Func<Task<byte[]>> renderizar)
    {
        var archivo = Path.Combine(_carpeta, Clave(rutaPdf, modificado, pagina) + ".png");

        if (File.Exists(archivo))
            return await File.ReadAllBytesAsync(archivo);

        var bytes = await renderizar();

        await _candado.WaitAsync();
        try
        {
            await File.WriteAllBytesAsync(archivo, bytes);
            LimpiarSiExcede();
        }
        finally
        {
            _candado.Release();
        }

        return bytes;
    }

    /// <summary>Clave estable: ruta + fecha del archivo + página, en hash corto.</summary>
    private static string Clave(string ruta, DateTime modificado, int pagina)
    {
        var materia = $"{ruta}|{modificado.Ticks}|{pagina}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(materia));
        return Convert.ToHexString(hash)[..24].ToLowerInvariant();
    }

    /// <summary>Borra las entradas más antiguas hasta quedar por debajo de la cuota.</summary>
    private void LimpiarSiExcede()
    {
        var entradas = new DirectoryInfo(_carpeta)
            .EnumerateFiles("*.png")
            .OrderBy(f => f.LastAccessTimeUtc)
            .ToList();

        var total = entradas.Sum(f => f.Length);
        foreach (var entrada in entradas)
        {
            if (total <= _cuotaBytes)
                break;
            total -= entrada.Length;
            try { entrada.Delete(); } catch (IOException) { /* en uso: se limpia en la siguiente pasada */ }
        }
    }

    public void Dispose() => _candado.Dispose();
}
