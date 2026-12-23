using System.Data;
using Microsoft.Data.SqlClient;

namespace FarmaRedApp.Datos;

/// <summary>
/// Acceso a datos. Toda operación abre su propia conexión "como" el usuario de la sesión,
/// así los GRANT / DENY del script se aplican igual que en SSMS con EXECUTE AS.
/// </summary>
public static class Db
{
    /// <summary>Solo se permite suplantar a estos usuarios (evita inyección en EXECUTE AS).</summary>
    public static readonly string[] UsuariosDePrueba = { "u_cajero", "u_quimico", "u_almacenero", "u_auditor" };

    /// <summary>Conexión con la cuenta de la cadena de conexión (sin suplantar). Solo para el login.</summary>
    public static SqlConnection AbrirAdministrador()
    {
        var cn = new SqlConnection(Sesion.CadenaBase);
        cn.Open();
        return cn;
    }

    /// <summary>Abre una conexión con la identidad del usuario de la sesión.</summary>
    public static SqlConnection Abrir()
    {
        var b = new SqlConnectionStringBuilder(Sesion.CadenaBase) { ApplicationName = "FarmaRedApp" };

        if (Sesion.Modo == ModoConexion.LoginSql)
        {
            b.IntegratedSecurity = false;
            b.UserID = Sesion.UsuarioBD;
            b.Password = Sesion.ClaveSql ?? "";
        }
        else
        {
            // Sin pool: al cerrar la conexión la sesión termina y el EXECUTE AS desaparece.
            // Así nunca se reutiliza una conexión con la identidad de otro rol.
            b.Pooling = false;
        }

        var cn = new SqlConnection(b.ConnectionString);
        cn.Open();

        if (Sesion.Modo == ModoConexion.Suplantacion)
        {
            if (!UsuariosDePrueba.Contains(Sesion.UsuarioBD))
                throw new InvalidOperationException($"Usuario no permitido: {Sesion.UsuarioBD}");

            // Se envía como lote simple (sin parámetros) para que el cambio de contexto
            // dure toda la sesión. Si se parametriza, SQL Server lo ejecuta en sp_executesql
            // y el EXECUTE AS se revierte al terminar ese lote.
            using var cmd = new SqlCommand($"EXECUTE AS USER = N'{Sesion.UsuarioBD}';", cn);
            cmd.ExecuteNonQuery();
        }
        return cn;
    }

    public static SqlParameter P(string nombre, object? valor) => new(nombre, valor ?? DBNull.Value);

    /// <summary>Ejecuta un SELECT y devuelve la tabla.</summary>
    public static DataTable Consultar(string sql, params SqlParameter[] parametros)
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddRange(parametros);
        var dt = new DataTable();
        using var rd = cmd.ExecuteReader();
        dt.Load(rd);
        return dt;
    }

    /// <summary>Ejecuta un procedimiento almacenado y devuelve su último resultado (o una tabla vacía).</summary>
    public static DataTable Procedimiento(string nombre, params SqlParameter[] parametros)
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand(nombre, cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddRange(parametros);
        var dt = new DataTable();
        using var rd = cmd.ExecuteReader();
        while (!rd.IsClosed)
        {
            if (rd.FieldCount > 0)
            {
                var t = new DataTable();
                t.Load(rd);          // Load lee el resultado y avanza al siguiente
                dt = t;
            }
            else if (!rd.NextResult()) break;
        }
        return dt;
    }

    /// <summary>Ejecuta una instrucción sin resultado (INSERT, UPDATE...). Devuelve filas afectadas.</summary>
    public static int Ejecutar(string sql, params SqlParameter[] parametros)
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddRange(parametros);
        return cmd.ExecuteNonQuery();
    }

    /// <summary>Ejecuta y devuelve el primer valor del primer registro.</summary>
    public static object? Escalar(string sql, params SqlParameter[] parametros)
    {
        using var cn = Abrir();
        using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddRange(parametros);
        var r = cmd.ExecuteScalar();
        return r == DBNull.Value ? null : r;
    }

    /// <summary>
    /// Ejecuta una instrucción dentro de una transacción que SIEMPRE se deshace.
    /// Se usa en la pestaña de Seguridad para probar permisos sin cambiar datos.
    /// </summary>
    public static void ProbarYDeshacer(string sql)
    {
        using var cn = Abrir();
        try
        {
            using var cmd = new SqlCommand("BEGIN TRANSACTION;\n" + sql + "\nIF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;", cn);
            using var rd = cmd.ExecuteReader();
            while (rd.NextResult()) { }
        }
        finally
        {
            try
            {
                using var fin = new SqlCommand("IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;", cn);
                fin.ExecuteNonQuery();
            }
            catch { /* la conexión se cierra igual */ }
        }
    }
}
