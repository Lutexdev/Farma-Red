# FarmaRed: base de datos para una cadena de boticas

Proyecto del curso **Base de Datos II**, Grupo 2. Puerto Maldonado, Perú.

FarmaRed es la base de datos de una cadena de boticas con varias sedes, con una interfaz de escritorio en C# (WinForms, .NET 8). Controla el inventario por lote y fecha de vencimiento, las ventas (incluida la dispensación de medicamentos controlados con receta), las transferencias de stock entre sedes y una auditoría que no se puede modificar.

**Motor:** Microsoft SQL Server 2019 o superior (probado en SQL Server 2022 con SSMS).

## Contenido del repositorio

| Ruta | Qué es |
|---|---|
| `base-de-datos/01_FarmaRed_script_completo.sql` | Script completo: crea la base, esquemas, tablas, triggers, procedimientos, roles, datos de prueba, pruebas y consultas analíticas |
| `base-de-datos/02_logins_de_prueba.sql` | Referencia: logins SQL por rol (la interfaz ya no lo usa) |
| `base-de-datos/03_ajustes_sugeridos.sql` | Opcional: dos ajustes de permisos encontrados al probar la interfaz |
| `interfaz/` | Aplicación de escritorio en C# WinForms (.NET 8). Ver [`interfaz/README.md`](interfaz/README.md) |
| `docs/FarmaRed_Documentacion_Grupo2.pdf` | Documentación del proyecto (arquitectura, reglas de negocio, modelo ER) |
| `docs/FarmaRed_Documentacion_Grupo2.docx` | La misma documentación en Word, editable |

## Cómo ejecutarlo en SSMS

1. Abre SQL Server Management Studio y conéctate a tu instancia con un usuario que pueda crear bases de datos (por ejemplo `sa` o tu usuario de Windows con rol `sysadmin`).
2. Abre `base-de-datos/01_FarmaRed_script_completo.sql` (Archivo > Abrir > Archivo).
3. Pulsa **F5** para ejecutar el script completo.
4. Revisa la pestaña **Mensajes**: cada prueba imprime `P1 OK`, `P2 OK (ROLLBACK esperado)`, etc. Si alguna dice `FALLÓ`, una regla no se cumplió.
5. Revisa la pestaña **Resultados** para ver los conteos de auditoría y las consultas analíticas.

> El script es **re-ejecutable**: si la base `FarmaRed` ya existe, la borra y la crea de nuevo desde cero.
>
> Si lo ejecutas con `sqlcmd` en lugar de SSMS, agrega la opción `-I` (activa `QUOTED_IDENTIFIER`, que SSMS ya activa por defecto):
> `sqlcmd -S localhost -U sa -P <tu_clave> -I -i base-de-datos/01_FarmaRed_script_completo.sql`

## Estructura de la base de datos

**Esquemas**

- `Inventario`: Laboratorio, Producto, Sede, Lote, StockSede, Transferencia, DetalleTransferencia.
- `Ventas`: Cliente, Medico, Empleado, Receta, DetalleReceta, Venta, DetalleVenta y la vista `vw_VentaTotal`.
- `Auditoria`: LogStock, LogVenta, LogPrecio, LogAccesoReceta.

**Procedimientos almacenados** (transaccionales, con `TRY...CATCH` y `ROLLBACK`)

- `Inventario.usp_IngresarLote`
- `Inventario.usp_TransferirStock`
- `Ventas.usp_RegistrarVenta`
- `Ventas.usp_AnularVenta`
- `Ventas.usp_ConsultarDiagnostico`

**Triggers**

- Auditoría automática de cambios de stock, precios y ventas.
- Las ventas y recetas no se pueden borrar, y los registros de auditoría no se pueden modificar (`INSTEAD OF`).

**Roles y seguridad**

| Rol | Puede | No puede |
|---|---|---|
| `rol_cajero` | Registrar ventas, consultar productos y stock | Vender controlados, ver diagnósticos, ver costos, ver auditoría |
| `rol_quimico` | Dispensar controlados con receta, anular ventas, consultar diagnóstico | Ver costos, borrar recetas, modificar auditoría |
| `rol_almacenero` | Ingresar lotes, transferir stock | Ver ventas, cambiar precios, ver auditoría |
| `rol_auditor` | Leer todos los esquemas | Modificar datos, ver diagnósticos |

Para las pruebas se crean usuarios sin login (`u_cajero`, `u_quimico`, `u_almacenero`, `u_auditor`) y se usa `EXECUTE AS USER`.

## Reglas de negocio probadas

El script incluye pruebas automáticas (sección 8) que verifican, entre otras:

- No se vende un lote vencido ni más de lo que hay en stock.
- Solo el químico vende productos controlados, con receta vigente y una sola vez por receta.
- No se aceptan lotes duplicados ni transferencias a la misma sede.
- Las ventas no se borran y los logs de auditoría no se modifican.
- El cajero no ve el diagnóstico ni el costo de compra; el almacenero no accede a Ventas.

## Consultas analíticas

La sección 9 del script usa CTE y funciones de ventana:

1. Top 5 productos por sede y mes (`RANK`).
2. Venta acumulada y variación mensual por sede (`SUM OVER`, `LAG`).
3. Lotes con stock que vencen en los próximos 90 días (`ROW_NUMBER`).
4. Kardex de un lote a partir de la auditoría.

## Interfaz de escritorio

La carpeta `interfaz/` tiene la aplicación en C# WinForms que trabaja sobre los procedimientos, la vista y los roles de la base. Cada usuario entra con su rol (cajero, químico, almacenero o auditor) y SQL Server decide qué puede hacer.

1. Ejecuta primero el script `base-de-datos/01_FarmaRed_script_completo.sql` en SSMS.
2. Abre `interfaz/FarmaRedApp.sln` en Visual Studio 2022 (carga de trabajo *Desarrollo de escritorio de .NET*).
3. Ajusta `Server=` en `interfaz/FarmaRedApp/conexion.json` al servidor que usas en SSMS.
4. Pulsa **F5** e ingresa, por ejemplo, con `cajero` / `cajero123`.

Los usuarios de prueba, las pantallas y los problemas comunes están en [`interfaz/README.md`](interfaz/README.md).

## Integrantes (Grupo 2)

- Icurima Rios, Luigi Tevez
- Vasquez Aquise, Gia Genesis
- Guevara Aviana, Leonardo Baruc
