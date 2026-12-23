using Microsoft.Data.SqlClient;

namespace FarmaRedApp.Datos;

public enum TipoError { ReglaNegocio, PermisoDenegado, Restriccion, Conexion, Otro }

/// <summary>Traduce las excepciones de SQL Server a mensajes para el usuario.</summary>
public static class Errores
{
    public static TipoError Clasificar(Exception ex)
    {
        if (ex is not SqlException sql) return TipoError.Otro;
        return sql.Number switch
        {
            >= 50000 => TipoError.ReglaNegocio,                         // THROW 50xxx de los SP y triggers (RN-xx)
            229 or 230 or 262 or 297 or 300 or 15247 or 916 => TipoError.PermisoDenegado,
            547 or 2627 or 2601 or 515 or 8114 => TipoError.Restriccion, // CHECK, FK, UNIQUE, NOT NULL
            -2 or 2 or 53 or 18456 or 4060 or 10054 or 10060 or -1 => TipoError.Conexion,
            _ => TipoError.Otro
        };
    }

    public static string Titulo(TipoError t) => t switch
    {
        TipoError.ReglaNegocio => "Regla de negocio (la transacción se deshizo con ROLLBACK)",
        TipoError.PermisoDenegado => "Permiso denegado por SQL Server (GRANT / DENY)",
        TipoError.Restriccion => "Restricción de la base de datos (CHECK / FK / UNIQUE)",
        TipoError.Conexion => "No se pudo conectar a SQL Server",
        _ => "Error"
    };

    /// <summary>Mensaje corto de una línea, para etiquetas y para la pestaña de Seguridad.</summary>
    public static string Corto(Exception ex)
    {
        var tipo = Clasificar(ex);
        var msg = ex is SqlException s ? s.Errors.Count > 0 ? s.Errors[0].Message : s.Message : ex.Message;
        var prefijo = tipo switch
        {
            TipoError.ReglaNegocio => "Regla de negocio: ",
            TipoError.PermisoDenegado => "DENEGADO: ",
            TipoError.Restriccion => "Restricción: ",
            TipoError.Conexion => "Conexión: ",
            _ => ""
        };
        var num = ex is SqlException s2 ? $" [Error {s2.Number}]" : "";
        return prefijo + msg + num;
    }
}
