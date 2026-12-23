using System.Security.Cryptography;
using System.Text;

namespace FarmaRedApp.Seguridad;

/// <summary>
/// Usuarios de la aplicación. Cada uno entra con el usuario de base de datos de su rol
/// (EXECUTE AS USER), así que los permisos los sigue decidiendo SQL Server.
/// Solo se guarda el hash SHA-256 de "FarmaRed|usuario|contraseña", nunca la contraseña.
/// </summary>
public static class Usuarios
{
    private sealed record Cuenta(string UsuarioBD, string Hash);

    private static readonly Dictionary<string, Cuenta> Cuentas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cajero"]     = new("u_cajero",     "E72563849A31DEE87F63FD0A9D4FB54A5D731A9F7B269EF8F35D42C37F510475"),
        ["quimico"]    = new("u_quimico",    "5A79E8509037668C63A007FF1A19A49D21554DF35C5B8FB0B089EA3A71F1B571"),
        ["almacenero"] = new("u_almacenero", "2DCB75087ACFE838BD5711278ADBA0F1F212286D040554C5AD0D375B5ABB9509"),
        ["auditor"]    = new("u_auditor",    "055F956AEB704B931AC4D276D151E62C0B5E51C00392A09911D8FA41E458F480"),
    };

    /// <summary>Devuelve el usuario de BD si el usuario y la contraseña son correctos; si no, null.</summary>
    public static string? Validar(string usuario, string clave)
    {
        usuario = usuario.Trim();
        if (!Cuentas.TryGetValue(usuario, out var c)) return null;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"FarmaRed|{usuario.ToLowerInvariant()}|{clave}"));
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(c.Hash)) ? c.UsuarioBD : null;
    }
}
