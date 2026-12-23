/* =====================================================================
   FARMARED - Logins de prueba (OPCIONAL, solo para el modo "Login SQL")
   ---------------------------------------------------------------------
   El script principal crea los usuarios u_cajero, u_quimico, u_almacenero
   y u_auditor WITHOUT LOGIN (solo sirven con EXECUTE AS). Este script crea
   un login de SQL Server para cada uno, para que la aplicación pueda
   conectarse directamente con usuario y contraseña.

   Requisitos:
     - Autenticación mixta habilitada en el servidor (SSMS > clic derecho en
       el servidor > Propiedades > Seguridad > "Modo de autenticación de
       SQL Server y de Windows") y reiniciar el servicio.
     - Ejecutarlo DESPUÉS del script principal. Si vuelve a correr el script
       principal (que borra la base), ejecute este de nuevo.

   Un usuario WITHOUT LOGIN no se puede volver a mapear a un login
   (error 33016), por eso se borra y se vuelve a crear con el mismo nombre.
   Los permisos están en los roles, así que basta con volver a agregarlo.
   Empleado.UsuarioBD no cambia.

   Contraseñas de prueba (cámbielas si lo desea):
     u_cajero      Cajero#2026
     u_quimico     Quimico#2026
     u_almacenero  Almacen#2026
     u_auditor     Auditor#2026
   ===================================================================== */
USE master;
GO
IF SUSER_ID(N'u_cajero')     IS NULL CREATE LOGIN u_cajero     WITH PASSWORD = N'Cajero#2026',  DEFAULT_DATABASE = FarmaRed, CHECK_POLICY = OFF;
IF SUSER_ID(N'u_quimico')    IS NULL CREATE LOGIN u_quimico    WITH PASSWORD = N'Quimico#2026', DEFAULT_DATABASE = FarmaRed, CHECK_POLICY = OFF;
IF SUSER_ID(N'u_almacenero') IS NULL CREATE LOGIN u_almacenero WITH PASSWORD = N'Almacen#2026', DEFAULT_DATABASE = FarmaRed, CHECK_POLICY = OFF;
IF SUSER_ID(N'u_auditor')    IS NULL CREATE LOGIN u_auditor    WITH PASSWORD = N'Auditor#2026', DEFAULT_DATABASE = FarmaRed, CHECK_POLICY = OFF;
GO

USE FarmaRed;
GO
-- Vuelve a crear cada usuario enlazado a su login y lo agrega a su rol
DECLARE @u SYSNAME, @r SYSNAME, @sql NVARCHAR(MAX);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT u, r FROM (VALUES (N'u_cajero', N'rol_cajero'), (N'u_quimico', N'rol_quimico'),
                             (N'u_almacenero', N'rol_almacenero'), (N'u_auditor', N'rol_auditor')) v(u, r);
OPEN c;
FETCH NEXT FROM c INTO @u, @r;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'';
    IF USER_ID(@u) IS NOT NULL
        SET @sql = N'DROP USER ' + QUOTENAME(@u) + N'; ';
    SET @sql += N'CREATE USER ' + QUOTENAME(@u) + N' FOR LOGIN ' + QUOTENAME(@u) + N'; '
              + N'ALTER ROLE ' + QUOTENAME(@r) + N' ADD MEMBER ' + QUOTENAME(@u) + N';';
    EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM c INTO @u, @r;
END
CLOSE c; DEALLOCATE c;
GO

-- Comprobación
SELECT dp.name AS Usuario, r.name AS Rol, sp.name AS LoginServidor
FROM sys.database_principals dp
JOIN sys.database_role_members rm ON rm.member_principal_id = dp.principal_id
JOIN sys.database_principals r    ON r.principal_id = rm.role_principal_id
LEFT JOIN sys.server_principals sp ON sp.sid = dp.sid
WHERE dp.name LIKE N'u[_]%'
ORDER BY dp.name;
GO
