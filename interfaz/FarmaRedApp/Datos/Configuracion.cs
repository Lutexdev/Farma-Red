using System.Text.Json;

namespace FarmaRedApp.Datos;

/// <summary>Lee y guarda la cadena de conexión en conexion.json (junto al .exe).</summary>
public static class Configuracion
{
    private const string PorDefecto =
        "Server=localhost;Database=FarmaRed;Integrated Security=True;TrustServerCertificate=True";

    private static string Ruta => Path.Combine(AppContext.BaseDirectory, "conexion.json");

    private sealed class Archivo { public string CadenaConexion { get; set; } = PorDefecto; }

    public static string LeerCadena()
    {
        try
        {
            if (File.Exists(Ruta))
            {
                var a = JsonSerializer.Deserialize<Archivo>(File.ReadAllText(Ruta));
                if (!string.IsNullOrWhiteSpace(a?.CadenaConexion)) return a.CadenaConexion;
            }
        }
        catch { /* si el archivo está mal escrito se usa el valor por defecto */ }
        return PorDefecto;
    }

    public static void GuardarCadena(string cadena)
    {
        try
        {
            var json = JsonSerializer.Serialize(new Archivo { CadenaConexion = cadena },
                                                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(Ruta, json);
        }
        catch { /* sin permisos de escritura: no es grave */ }
    }
}
