/* =====================================================================
   FARMARED - Ajustes sugeridos al modelo de seguridad (OPCIONAL)
   ---------------------------------------------------------------------
   Al probar la interfaz con cada rol aparecieron dos detalles del script
   principal. Ejecute este script solo si el grupo está de acuerdo.

   1) RN-11 dice que el diagnóstico solo se ve por Ventas.usp_ConsultarDiagnostico
      y que cada acceso queda registrado. Pero rol_quimico tiene
      GRANT SELECT ON SCHEMA::Ventas, así que puede leer la columna
      Diagnostico con un SELECT directo, sin dejar rastro en
      Auditoria.LogAccesoReceta. (En la pestaña "Seguridad" de la app,
      con el químico, la prueba "Leer el diagnóstico" sale PERMITIDO.)
      Solución: DENY de la columna también al químico. El procedimiento
      sigue funcionando porque el encadenamiento de propiedad (ownership
      chaining, ambos objetos son de dbo) no vuelve a revisar permisos.

   2) La documentación dice que el cajero "consulta el stock", pero el script
      solo le da SELECT sobre Inventario.StockSede y Producto; sin acceso a
      Inventario.Lote no puede saber de qué producto es cada lote ni su
      vencimiento. Solución: GRANT SELECT sobre Lote y Sede. El costo sigue
      oculto, PERO hay que repetir el DENY de la columna después del GRANT:
      un GRANT a nivel de tabla borra los permisos por columna que tenía ese
      rol (incluido el DENY de CostoUnitario). Lo comprobamos: sin repetir
      el DENY, el cajero volvía a ver el costo.
      Nota: con este GRANT, la grilla de stock de la pestaña Venta funciona
      para el cajero; sin él, la app muestra el mensaje de permiso denegado.
   ===================================================================== */
USE FarmaRed;
GO
-- 1) RN-11: el químico solo ve el diagnóstico por el procedimiento auditado
DENY SELECT ON Ventas.Receta (Diagnostico) TO rol_quimico;
GO
-- 2) El cajero puede consultar el stock por lote (sin ver el costo)
GRANT SELECT ON Inventario.Lote TO rol_cajero;
GRANT SELECT ON Inventario.Sede TO rol_cajero;
DENY  SELECT ON Inventario.Lote (CostoUnitario) TO rol_cajero;  -- repetir: el GRANT de tabla lo borró
GO

-- Comprobación rápida
EXECUTE AS USER = 'u_cajero';
BEGIN TRY
    SELECT TOP (1) CostoUnitario FROM Inventario.Lote;
    PRINT 'REVISAR: el cajero todavía ve el costo.';
END TRY
BEGIN CATCH
    PRINT CONCAT('OK (DENY se mantiene): ', ERROR_MESSAGE());
END CATCH;
REVERT;
GO
EXECUTE AS USER = 'u_quimico';
BEGIN TRY
    SELECT TOP (1) Diagnostico FROM Ventas.Receta;
    PRINT 'REVISAR: el químico todavía lee el diagnóstico sin el procedimiento.';
END TRY
BEGIN CATCH
    PRINT CONCAT('OK (RN-11 solo por el procedimiento): ', ERROR_MESSAGE());
END CATCH;
REVERT;
GO
