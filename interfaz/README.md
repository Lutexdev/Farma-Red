# FarmaRed — Interfaz de escritorio (C# WinForms, .NET 8)

Interfaz para la base de datos **FarmaRed** (Base de Datos II, Grupo 2). Trabaja directamente sobre
los procedimientos, la vista, los triggers y los roles del script del proyecto. La aplicación no repite
las reglas de negocio: las valida SQL Server y la interfaz muestra el mensaje `RN-xx` que devuelve la base.

## 1. Requisitos

| Qué | Versión |
|---|---|
| Windows | 10 u 11 |
| Visual Studio | 2022 (17.8 o superior) o más reciente, con la carga de trabajo **Desarrollo de escritorio de .NET** |
| SQL Server | 2019 o superior (Express o Developer sirven) |
| SSMS | para ejecutar los scripts |

El paquete NuGet `Microsoft.Data.SqlClient` se descarga solo al compilar.

## 2. Preparar la base de datos

1. En SSMS abra y ejecute (F5) `../base-de-datos/01_FarmaRed_script_completo.sql`. Crea la base desde cero, carga datos y corre las 16 pruebas.
2. **Opcional:** `../base-de-datos/03_ajustes_sugeridos.sql`. Corrige dos detalles de seguridad encontrados al probar la interfaz (ver sección 7).
3. `../base-de-datos/02_logins_de_prueba.sql` ya no lo usa la aplicación; se deja solo como referencia.

> Si vuelve a ejecutar el script 01, la base se borra y se crea otra vez. Ejecute de nuevo el 02 y el 03 si los usaba.

## 3. Configurar la cadena de conexión

Abra `FarmaRedApp.sln` en Visual Studio y edite `FarmaRedApp/conexion.json`:

```json
{
  "CadenaConexion": "Server=localhost;Database=FarmaRed;Integrated Security=True;TrustServerCertificate=True"
}
```

Cambie `Server=` por el nombre que usa al conectarse en SSMS:

| Instalación | Valor de `Server=` |
|---|---|
| SQL Server Developer / instancia predeterminada | `localhost` o `.` |
| SQL Server Express | `localhost\SQLEXPRESS` (en JSON se escribe `localhost\\SQLEXPRESS`) |
| LocalDB | `(localdb)\MSSQLLocalDB` (en JSON: `(localdb)\\MSSQLLocalDB`) |

- `Integrated Security=True` usa su cuenta de Windows (la misma con la que entra a SSMS).
- Si entra a SSMS con `sa`, use `User ID=sa;Password=su_clave;` en lugar de `Integrated Security=True`.
- `TrustServerCertificate=True` evita el error de certificado en un servidor local.

También puede cambiarla desde el engranaje de la pantalla de ingreso; la aplicación la guarda en `conexion.json` junto al `.exe`.

## 4. Usuarios para ingresar

La pantalla de ingreso pide **usuario y contraseña**:

| Usuario | Contraseña | Rol | Empleado |
|---|---|---|---|
| `cajero` | `cajero123` | Cajero | Rosa Quispe Mamani |
| `quimico` | `quimico123` | Químico farmacéutico | Carlos Huamán Ríos |
| `almacenero` | `almacenero123` | Almacenero | Jorge Vela Flores |
| `auditor` | `auditor123` | Auditor | Lucía Torres Pinedo |

El usuario no distingue mayúsculas; la contraseña sí. Las cuentas están en `Seguridad/Usuarios.cs`,
que guarda solo el hash SHA-256 de cada contraseña, no la contraseña.

Cómo funciona por dentro: el script crea `u_cajero`, `u_quimico`, `u_almacenero` y `u_auditor` como
usuarios **WITHOUT LOGIN** (sin contraseña propia en SQL Server). La aplicación se conecta con la cuenta
de la cadena de conexión (la suya, que es administradora) y en cada conexión ejecuta
`EXECUTE AS USER = 'u_cajero'` (o el usuario del rol que ingresó). Es lo mismo que hacen las pruebas
P1–P16 del script en SSMS, así que los permisos (GRANT / DENY) los sigue decidiendo SQL Server.

- Funciona con el script tal como está, sin crear logins ni activar la autenticación mixta.
- En los logs, `UsuarioBD` muestra `u_cajero`, pero `LoginServidor` muestra un código `S-1-9-3-...`
  porque el usuario no tiene login. En un sistema real cada persona tendría su propia cuenta.
- Cada conexión se abre sin *pool* (`Pooling=false`): al cerrarla, la suplantación termina y nunca se
  reutiliza una conexión con la identidad de otro rol. La aplicación solo suplanta a esos cuatro usuarios.

## 5. Ejecutar

1. Abra `FarmaRedApp.sln` en Visual Studio.
2. Presione **F5**.
3. Escriba un usuario y su contraseña de la tabla anterior (por ejemplo `cajero` / `cajero123`) y pulse
   **Ingresar** o Enter.
4. Las secciones del rol aparecen en la barra lateral izquierda; la primera es **Inicio**, con un resumen del día.
5. Para cambiar de rol use **Cerrar sesión** (abajo en la barra lateral).

El punto de abajo a la izquierda indica si hay conexión (verde) o no (rojo). El engranaje de abajo a la
derecha abre la ventana para cambiar el servidor.

## 6. Pantallas

| Sección | Qué hace | Objetos de la BD | Roles |
|---|---|---|---|
| **Inicio** | Indicadores del día (ventas, recetas pendientes, lotes por vencer, transferencias, auditoría). Si el rol no tiene permiso para un dato, la tarjeta muestra un candado | `Ventas.vw_VentaTotal`, `Ventas.Receta`, `Inventario`, `Auditoria` (solo SELECT) | todos |
| **Venta** | Venta con o sin receta. El lote lo elige la base por FEFO | `Ventas.usp_RegistrarVenta`, `Ventas.vw_VentaTotal` | cajero, químico |
| **Recetas** | Lista sin diagnóstico, *Ver diagnóstico* auditado y registro de recetas nuevas | `Ventas.usp_ConsultarDiagnostico`, `Ventas.Receta` | químico (cajero solo ve la lista) |
| **Anulación** | Anula con motivo y devuelve el stock | `Ventas.usp_AnularVenta` | químico |
| **Lotes** | Ingreso de lote por compra y stock por sede | `Inventario.usp_IngresarLote` | almacenero (auditor lee) |
| **Transferencias** | Entre sedes, con historial | `Inventario.usp_TransferirStock` | almacenero (auditor lee) |
| **Reportes** | Consultas 9.1 a 9.4 del script y la vista | CTE, `RANK`, `LAG`, `SUM OVER`, `ROW_NUMBER` | químico, almacenero, auditor |
| **Auditoría** | Los 4 logs | esquema `Auditoria` | auditor |
| **Seguridad** | Intenta 9 acciones con el usuario actual y muestra si SQL Server las permite o las niega. Cada intento se deshace con ROLLBACK | GRANT / DENY / triggers | todos |

Cómo se muestran los errores:

- **Regla de negocio** (errores 50000+ lanzados con `THROW` en los procedimientos y triggers): se muestra el texto `RN-xx` tal cual. La transacción ya se deshizo con ROLLBACK.
- **Permiso denegado** (errores 229 y 230): se muestra el mensaje de SQL Server con el objeto o la columna negada.
- **Restricción** (CHECK, FK, UNIQUE): se muestra el mensaje de la restricción.

Estos errores se muestran en una ventana propia con icono. Las operaciones correctas aparecen como una
notificación verde abajo a la derecha que se cierra sola, y la anulación de una venta pide confirmación.

### Guion corto para la demo

1. **Cajero:** vende Paracetamol (sale bien). Intenta vender *Tramadol* con una receta y recibe `RN-03`. En *Recetas*, *Ver diagnóstico* da permiso denegado.
2. **Químico:** registra una receta nueva de Clonazepam y la vende. Si intenta venderla de nuevo, recibe `RN-04`. Luego anula una venta sin motivo (`RN-06`) y después con motivo.
3. **Almacenero:** ingresa un lote repetido (`RN-07`) o que vence hoy (`RN-08`). Transfiere a la misma sede (`RN-09`) y luego a otra sede.
4. **Auditor:** en *Auditoría* ve el kardex, las ventas anuladas y los accesos al diagnóstico con el usuario que los hizo.
5. Con cada rol, abra **Seguridad** y compare la matriz.

## 7. Hallazgos al probar con cada rol (script 03, opcional)

1. **RN-11:** `rol_quimico` tiene `SELECT` sobre todo el esquema Ventas, así que puede leer `Diagnostico`
   con un SELECT directo, sin pasar por el procedimiento y **sin dejar registro**. La sección Seguridad
   lo muestra como PERMITIDO. El script 03 agrega `DENY SELECT ON Ventas.Receta(Diagnostico) TO rol_quimico`.
   El procedimiento sigue funcionando gracias al encadenamiento de propiedad.
2. **Stock para el cajero:** la documentación dice que el cajero consulta el stock, pero sin permiso sobre
   `Inventario.Lote` no puede ver de qué producto es cada lote. La grilla de stock de la sección Venta
   muestra el aviso de permiso denegado. El script 03 da `GRANT SELECT` sobre `Lote` y `Sede` y **repite**
   el `DENY` de `CostoUnitario`, porque un GRANT a nivel de tabla borra los permisos por columna de ese
   rol (lo comprobamos: sin repetirlo, el cajero volvía a ver el costo).

## 8. Estructura del proyecto

```
FarmaRedApp.sln
FarmaRedApp/
  Program.cs                 ciclo ingreso -> ventana principal -> cerrar sesión
  conexion.json              cadena de conexión
  Datos/
    Db.cs                    conexión, EXECUTE AS, ejecución de SP y consultas
    Consultas.cs             todo el SQL de la aplicación en un solo lugar
    Errores.cs               clasifica errores de SQL Server (RN-xx, permiso, restricción)
    Sesion.cs                usuario, rol, empleado y sede de la sesión
    Configuracion.cs         lee y guarda conexion.json
  Seguridad/
    Usuarios.cs              usuarios y hash de contraseñas de la aplicación
  Formularios/
    LoginForm.cs (ingreso y conexión), Escala.cs, MainForm.cs (barra lateral), Dialogos.cs (diálogos y notificaciones), Ui.cs (estilos y ayudantes)
  Paneles/
    InicioPanel, VentaPanel, RecetasPanel, AnulacionPanel, LotesPanel,
    TransferenciasPanel, ReportesPanel, AuditoriaPanel, SeguridadPanel
```

Los scripts SQL están en la carpeta [`../base-de-datos/`](../base-de-datos/) del repositorio:

```
01_FarmaRed_script_completo.sql   script del proyecto (sin cambios)
02_logins_de_prueba.sql           referencia (la app no lo usa)
03_ajustes_sugeridos.sql          opcional, hallazgos de la sección 7
```

Las pantallas están hechas por código (sin archivos `.Designer.cs`), así que al abrirlas en Visual
Studio se ve el código y no el diseñador visual. Esto facilita leer y explicar cada pantalla.

## 9. Problemas comunes

| Mensaje | Solución |
|---|---|
| *A network-related or instance-specific error* | El nombre del servidor en `Server=` no es correcto, o el servicio de SQL Server está detenido. |
| *Cannot open database "FarmaRed"* | Falta ejecutar `../base-de-datos/01_FarmaRed_script_completo.sql`. |
| *The certificate chain was issued by an authority that is not trusted* | Agregue `TrustServerCertificate=True` a la cadena. |
| *Cannot execute as the database principal* | La cuenta de la cadena no es administradora de la base. Use su cuenta de Windows o `sa`. |
| *Usuario o contraseña incorrectos* | Revise la tabla de la sección 4. La contraseña distingue mayúsculas. |
