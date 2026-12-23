namespace FarmaRedApp.Datos;

/// <summary>
/// Todas las sentencias SQL de la aplicación en un solo lugar.
/// Ninguna lee columnas con DENY (Diagnostico, CostoUnitario) salvo donde se quiere probar el DENY.
/// </summary>
public static class Consultas
{
    // ---------- Sesión ----------
    public const string Identidad = @"
SELECT USER_NAME() AS UsuarioBD, SUSER_SNAME() AS LoginServidor,
       CASE WHEN IS_ROLEMEMBER('rol_cajero') = 1     THEN 'rol_cajero'
            WHEN IS_ROLEMEMBER('rol_quimico') = 1    THEN 'rol_quimico'
            WHEN IS_ROLEMEMBER('rol_almacenero') = 1 THEN 'rol_almacenero'
            WHEN IS_ROLEMEMBER('rol_auditor') = 1    THEN 'rol_auditor'
            WHEN IS_ROLEMEMBER('db_owner') = 1       THEN 'db_owner'
            ELSE '(sin rol)' END AS Rol;";

    /// <summary>Lista de empleados con usuario de BD (se lee como administrador en el login).</summary>
    public const string EmpleadosConUsuario = @"
SELECT e.IdEmpleado, e.IdSede, e.UsuarioBD, e.Cargo, s.Nombre AS Sede,
       CONCAT(e.Nombres, N' ', e.Apellidos, N'  —  ', e.Cargo, N'  (', e.UsuarioBD, N')  —  ', s.Nombre) AS Texto,
       CONCAT(e.Nombres, N' ', e.Apellidos) AS NombreCompleto
FROM Ventas.Empleado e
JOIN Inventario.Sede s ON s.IdSede = e.IdSede
WHERE e.UsuarioBD IS NOT NULL
ORDER BY e.IdEmpleado;";

    /// <summary>Empleado del usuario conectado (modo login SQL).</summary>
    public const string EmpleadoActual = @"
SELECT IdEmpleado, IdSede, CONCAT(Nombres, N' ', Apellidos) AS NombreCompleto
FROM Ventas.Empleado WHERE UsuarioBD = USER_NAME();";

    // ---------- Catálogos ----------
    public const string Productos = @"
SELECT IdProducto, Nombre, PrecioVenta, EsControlado,
       CONCAT(Nombre, N'  —  S/ ', FORMAT(PrecioVenta, 'N2'),
              CASE WHEN EsControlado = 1 THEN N'  [CONTROLADO]' ELSE N'' END) AS Texto
FROM Inventario.Producto ORDER BY Nombre;";

    public const string Sedes = @"
SELECT IdSede, Nombre, Distrito, CONCAT(Nombre, N' (', Distrito, N')') AS Texto
FROM Inventario.Sede WHERE Activa = 1 ORDER BY IdSede;";

    public const string Clientes = @"
SELECT IdCliente, CONCAT(Nombres, N' ', Apellidos, N'  —  DNI ', DNI) AS Texto
FROM Ventas.Cliente ORDER BY Apellidos, Nombres;";

    public const string Medicos = @"
SELECT IdMedico, CONCAT(N'Dr(a). ', Nombres, N' ', Apellidos, N'  —  CMP ', CMP,
                        ISNULL(N'  —  ' + Especialidad, N'')) AS Texto
FROM Ventas.Medico ORDER BY Apellidos;";

    // ---------- Ventas ----------
    public const string RecetasPendientes = @"
SELECT r.IdReceta,
       CONCAT(N'Receta #', r.IdReceta, N'  —  ', c.Nombres, N' ', c.Apellidos,
              N'  (vigente hasta ', CONVERT(varchar(10), r.FechaVigencia, 103), N')') AS Texto
FROM Ventas.Receta r
JOIN Ventas.Cliente c ON c.IdCliente = r.IdCliente
WHERE r.Estado = 'Pendiente'
ORDER BY r.IdReceta DESC;";

    public const string StockDeSede = @"
SELECT p.Nombre AS Producto, l.NumeroLote AS Lote, l.FechaVencimiento AS Vence,
       CASE WHEN l.FechaVencimiento < CAST(GETDATE() AS DATE) THEN N'VENCIDO' ELSE N'Vigente' END AS Estado,
       s.Cantidad AS Stock
FROM Inventario.StockSede s
JOIN Inventario.Lote l     ON l.IdLote = s.IdLote
JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
WHERE s.IdSede = @IdSede AND s.Cantidad > 0
ORDER BY p.Nombre, l.FechaVencimiento;";

    public const string VentasDeSede = @"
SELECT TOP (100) t.IdVenta AS [N° Venta], t.FechaHora AS Fecha, t.Estado, t.Total AS [Total S/]
FROM Ventas.vw_VentaTotal t
WHERE t.IdSede = @IdSede
ORDER BY t.IdVenta DESC;";

    public const string VentasParaAnular = @"
SELECT TOP (200) t.IdVenta AS [N° Venta], t.IdSede AS Sede, t.FechaHora AS Fecha, t.Estado,
       t.Total AS [Total S/], v.MotivoAnulacion AS [Motivo anulación]
FROM Ventas.vw_VentaTotal t
JOIN Ventas.Venta v ON v.IdVenta = t.IdVenta
ORDER BY t.IdVenta DESC;";

    public const string DetalleDeVenta = @"
SELECT p.Nombre AS Producto, l.NumeroLote AS Lote, d.Cantidad, d.PrecioUnitario AS [Precio S/],
       d.Cantidad * d.PrecioUnitario AS [Subtotal S/]
FROM Ventas.DetalleVenta d
JOIN Inventario.Lote l     ON l.IdLote = d.IdLote
JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
WHERE d.IdVenta = @IdVenta;";

    // ---------- Recetas (sin la columna Diagnostico) ----------
    public const string Recetas = @"
SELECT r.IdReceta AS [N° Receta], CONCAT(c.Nombres, N' ', c.Apellidos) AS Paciente, c.DNI,
       CONCAT(m.Nombres, N' ', m.Apellidos) AS Medico, m.CMP,
       r.FechaEmision AS Emision, r.FechaVigencia AS Vigencia, r.Estado
FROM Ventas.Receta r
JOIN Ventas.Cliente c ON c.IdCliente = r.IdCliente
JOIN Ventas.Medico m  ON m.IdMedico = r.IdMedico
ORDER BY r.IdReceta DESC;";

    public const string DetalleDeReceta = @"
SELECT p.Nombre AS Producto, dr.Cantidad,
       CASE WHEN p.EsControlado = 1 THEN N'Sí' ELSE N'No' END AS Controlado
FROM Ventas.DetalleReceta dr
JOIN Inventario.Producto p ON p.IdProducto = dr.IdProducto
WHERE dr.IdReceta = @IdReceta;";

    public const string NuevaReceta = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
    INSERT INTO Ventas.Receta (IdCliente, IdMedico, FechaEmision, FechaVigencia, Diagnostico)
    VALUES (@IdCliente, @IdMedico, CAST(GETDATE() AS DATE), @FechaVigencia, @Diagnostico);
    DECLARE @IdReceta INT = SCOPE_IDENTITY();
    INSERT INTO Ventas.DetalleReceta (IdReceta, IdProducto, Cantidad)
    VALUES (@IdReceta, @IdProducto, @Cantidad);
COMMIT TRANSACTION;
SELECT @IdReceta;";

    // ---------- Inventario ----------
    public const string StockGeneral = @"
SELECT se.Nombre AS Sede, p.Nombre AS Producto, l.NumeroLote AS Lote, l.FechaIngreso AS Ingreso,
       l.FechaVencimiento AS Vence,
       CASE WHEN l.FechaVencimiento < CAST(GETDATE() AS DATE) THEN N'VENCIDO' ELSE N'Vigente' END AS Estado,
       s.Cantidad AS Stock, l.CostoUnitario AS [Costo S/]
FROM Inventario.StockSede s
JOIN Inventario.Lote l     ON l.IdLote = s.IdLote
JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
JOIN Inventario.Sede se    ON se.IdSede = s.IdSede
WHERE (@IdSede = 0 OR s.IdSede = @IdSede)
ORDER BY se.Nombre, p.Nombre, l.FechaVencimiento;";

    public const string LotesConStockEnSede = @"
SELECT l.IdLote,
       CONCAT(p.Nombre, N'  —  lote ', l.NumeroLote, N'  —  stock ', s.Cantidad,
              N'  —  vence ', CONVERT(varchar(10), l.FechaVencimiento, 103),
              CASE WHEN l.FechaVencimiento < CAST(GETDATE() AS DATE) THEN N'  [VENCIDO]' ELSE N'' END) AS Texto
FROM Inventario.StockSede s
JOIN Inventario.Lote l     ON l.IdLote = s.IdLote
JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
WHERE s.IdSede = @IdSede AND s.Cantidad > 0
ORDER BY p.Nombre, l.FechaVencimiento;";

    public const string Transferencias = @"
SELECT t.IdTransferencia AS [N°], t.FechaHora AS Fecha, so.Nombre AS Origen, sd.Nombre AS Destino,
       p.Nombre AS Producto, l.NumeroLote AS Lote, d.Cantidad, t.UsuarioBD AS [Usuario BD]
FROM Inventario.Transferencia t
JOIN Inventario.DetalleTransferencia d ON d.IdTransferencia = t.IdTransferencia
JOIN Inventario.Sede so    ON so.IdSede = t.IdSedeOrigen
JOIN Inventario.Sede sd    ON sd.IdSede = t.IdSedeDestino
JOIN Inventario.Lote l     ON l.IdLote = d.IdLote
JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
ORDER BY t.IdTransferencia DESC;";

    // ---------- Reportes (sección 9 del script) ----------
    public const string Rep_TopProductos = @"
WITH VentasMes AS (
    SELECT v.IdSede, p.IdProducto, p.Nombre,
           DATEFROMPARTS(YEAR(v.FechaHora), MONTH(v.FechaHora), 1) AS Mes,
           SUM(d.Cantidad) AS Unidades
    FROM Ventas.Venta v
    JOIN Ventas.DetalleVenta d ON d.IdVenta = v.IdVenta
    JOIN Inventario.Lote l     ON l.IdLote = d.IdLote
    JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
    WHERE v.Estado = 'Emitida'
    GROUP BY v.IdSede, p.IdProducto, p.Nombre,
             DATEFROMPARTS(YEAR(v.FechaHora), MONTH(v.FechaHora), 1)
)
SELECT *
FROM (SELECT *, RANK() OVER (PARTITION BY IdSede, Mes ORDER BY Unidades DESC) AS Puesto
      FROM VentasMes) t
WHERE Puesto <= 5
ORDER BY IdSede, Mes, Puesto;";

    public const string Rep_Acumulado = @"
WITH TotalMes AS (
    SELECT IdSede,
           DATEFROMPARTS(YEAR(FechaHora), MONTH(FechaHora), 1) AS Mes,
           SUM(Total) AS TotalMes
    FROM Ventas.vw_VentaTotal
    WHERE Estado = 'Emitida'
    GROUP BY IdSede, DATEFROMPARTS(YEAR(FechaHora), MONTH(FechaHora), 1)
)
SELECT IdSede, Mes, TotalMes,
       SUM(TotalMes) OVER (PARTITION BY IdSede, YEAR(Mes) ORDER BY Mes
                           ROWS UNBOUNDED PRECEDING) AS AcumuladoAnio,
       TotalMes - LAG(TotalMes) OVER (PARTITION BY IdSede ORDER BY Mes) AS VariacionVsMesAnterior
FROM TotalMes
ORDER BY IdSede, Mes;";

    public const string Rep_PorVencer = @"
WITH PorVencer AS (
    SELECT s.IdSede, se.Nombre AS Sede, p.Nombre AS Producto, l.NumeroLote,
           l.FechaVencimiento, s.Cantidad,
           DATEDIFF(DAY, CAST(GETDATE() AS DATE), l.FechaVencimiento) AS DiasParaVencer
    FROM Inventario.StockSede s
    JOIN Inventario.Lote l     ON l.IdLote = s.IdLote
    JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
    JOIN Inventario.Sede se    ON se.IdSede = s.IdSede
    WHERE s.Cantidad > 0
      AND l.FechaVencimiento BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, @Dias, CAST(GETDATE() AS DATE))
)
SELECT *, ROW_NUMBER() OVER (PARTITION BY IdSede ORDER BY DiasParaVencer) AS Prioridad
FROM PorVencer
ORDER BY IdSede, Prioridad;";

    public const string Rep_Kardex = @"
SELECT IdSede, IdLote, FechaHora, Operacion, CantidadAnterior, CantidadNueva,
       CantidadNueva - ISNULL(CantidadAnterior, 0) AS Movimiento,
       ROW_NUMBER() OVER (PARTITION BY IdSede, IdLote ORDER BY IdLog) AS NroMovimiento,
       SUM(CantidadNueva - ISNULL(CantidadAnterior, 0))
           OVER (PARTITION BY IdSede, IdLote ORDER BY IdLog ROWS UNBOUNDED PRECEDING) AS SaldoCalculado,
       UsuarioBD
FROM Auditoria.LogStock
WHERE IdLote IN (SELECT IdLote FROM Inventario.Lote WHERE NumeroLote = @NumeroLote)
ORDER BY IdSede, IdLog;";

    public const string Rep_VistaTotales = @"
SELECT IdVenta, IdSede, FechaHora, Estado, Total
FROM Ventas.vw_VentaTotal
ORDER BY IdVenta DESC;";

    // ---------- Auditoría ----------
    public static readonly (string Nombre, string Sql)[] Logs =
    {
        ("Auditoria.LogStock (kardex)",          "SELECT TOP (1000) * FROM Auditoria.LogStock ORDER BY IdLog DESC;"),
        ("Auditoria.LogVenta (emisión/anulación)", "SELECT TOP (1000) * FROM Auditoria.LogVenta ORDER BY IdLog DESC;"),
        ("Auditoria.LogPrecio (precios)",        "SELECT TOP (1000) * FROM Auditoria.LogPrecio ORDER BY IdLog DESC;"),
        ("Auditoria.LogAccesoReceta (RN-11)",    "SELECT TOP (1000) * FROM Auditoria.LogAccesoReceta ORDER BY IdLog DESC;"),
    };

    // ---------- Pruebas de seguridad (se ejecutan dentro de una transacción que se deshace) ----------
    public static readonly (string Prueba, string Regla, string Sql)[] PruebasSeguridad =
    {
        ("Leer el diagnóstico de una receta",       "RN-11 / DENY columna",
            "SELECT TOP (1) Diagnostico FROM Ventas.Receta;"),
        ("Leer el costo de compra de los lotes",    "DENY columna CostoUnitario",
            "SELECT TOP (1) CostoUnitario FROM Inventario.Lote;"),
        ("Leer datos de clientes",                  "DENY esquema Ventas (almacenero)",
            "SELECT TOP (1) IdCliente, Nombres FROM Ventas.Cliente;"),
        ("Leer el log de stock",                    "DENY esquema Auditoria",
            "SELECT TOP (1) IdLog FROM Auditoria.LogStock;"),
        ("Cambiar el precio de un producto",        "DENY UPDATE PrecioVenta",
            "UPDATE Inventario.Producto SET PrecioVenta = PrecioVenta + 1 WHERE IdProducto = 1;"),
        ("Crear una sede nueva",                    "GRANT INSERT Inventario",
            "INSERT INTO Inventario.Sede (Nombre, Distrito) VALUES (N'Sede de prueba ' + CONVERT(varchar(36), NEWID()), N'Prueba');"),
        ("Borrar una venta",                        "RN-06 / trigger INSTEAD OF",
            "DELETE FROM Ventas.Venta WHERE IdVenta = 1;"),
        ("Modificar un registro de auditoría",      "RN-12 / trigger INSTEAD OF",
            "UPDATE Auditoria.LogStock SET CantidadNueva = CantidadNueva WHERE IdLog = 1;"),
        ("Borrar una receta",                       "Trigger INSTEAD OF / DENY DELETE",
            "DELETE FROM Ventas.Receta WHERE IdReceta = 1;"),
    };
}
