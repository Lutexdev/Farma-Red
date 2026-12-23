namespace FarmaRedApp.Datos;

/// <summary>Cómo se identifica el usuario ante SQL Server.</summary>
public enum ModoConexion
{
    /// <summary>
    /// La aplicación se conecta con una cuenta administradora (Windows o sa) y, en cada
    /// conexión, ejecuta EXECUTE AS USER = 'u_xxx'. Funciona con los usuarios
    /// WITHOUT LOGIN del script tal como están.
    /// </summary>
    Suplantacion,

    /// <summary>
    /// Cada rol tiene su propio login SQL (script Sql/02_logins_de_prueba.sql).
    /// La aplicación se conecta directamente con ese usuario y contraseña.
    /// </summary>
    LoginSql
}

/// <summary>Datos del usuario que inició sesión. Se llenan en el formulario de ingreso.</summary>
public static class Sesion
{
    public static string CadenaBase { get; set; } = "";
    public static ModoConexion Modo { get; set; } = ModoConexion.Suplantacion;

    /// <summary>Usuario de base de datos: u_cajero, u_quimico, u_almacenero o u_auditor.</summary>
    public static string UsuarioBD { get; set; } = "";
    public static string? ClaveSql { get; set; }

    /// <summary>Rol detectado en la base con IS_ROLEMEMBER (rol_cajero, rol_quimico, ...).</summary>
    public static string Rol { get; set; } = "";
    public static string LoginServidor { get; set; } = "";

    public static int? IdEmpleado { get; set; }
    public static int? IdSede { get; set; }
    public static string NombreEmpleado { get; set; } = "";
    public static string NombreSede { get; set; } = "";

    /// <summary>Si es true se muestran todas las pestañas, para demostrar los DENY.</summary>
    public static bool MostrarTodo { get; set; }

    public static void Limpiar()
    {
        UsuarioBD = ""; ClaveSql = null; Rol = ""; LoginServidor = "";
        IdEmpleado = null; IdSede = null; NombreEmpleado = ""; NombreSede = "";
        MostrarTodo = false;
    }
}
