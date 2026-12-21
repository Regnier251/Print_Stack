using System.IO;
using System.Text.Json;
using ImpresionLotes.Core.Models;
using ImpresionLotes.Presentation;

namespace ImpresionLotes.Wpf.Services;

/// <summary>Carga y guarda las preferencias en la carpeta de datos del usuario.</summary>
public sealed class PreferencesStore : IAlmacenPreferencias
{
    private readonly string _ruta;

    public Preferencias Valores { get; private set; } = new();

    public PreferencesStore(string ruta)
    {
        _ruta = ruta;
        if (File.Exists(ruta))
        {
            try
            {
                Valores = (JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(ruta)) ?? new Preferencias())
                    with { DuplexPreferido = DuplexMode.None };
            }
            catch (JsonException)
            {
                Valores = new Preferencias();   // preferencias ilegibles → valores de fábrica
            }
        }
    }

    public void Guardar(Preferencias valores)
    {
        Valores = valores;
        Directory.CreateDirectory(Path.GetDirectoryName(_ruta)!);
        var valoresPersistidos = valores with { DuplexPreferido = DuplexMode.None };
        File.WriteAllText(_ruta, JsonSerializer.Serialize(valoresPersistidos, new JsonSerializerOptions { WriteIndented = true }));
    }
}
