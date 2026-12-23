/* =====================================================================
   FARMARED - Script completo de base de datos
   Curso: Base de Datos II - Grupo 2
   Motor: Microsoft SQL Server 2019 o superior (probado para SSMS)
   Ejecutar completo con F5. El script es re-ejecutable: borra y crea
   la base FarmaRed desde cero.

   Contenido:
     0. Creación de la base de datos
     1. Esquemas (Inventario, Ventas, Auditoria)
     2. Tablas con PK, FK, UNIQUE y CHECK
     3. Vista de totales
     4. Triggers de auditoría (AFTER / INSTEAD OF)
     5. Procedimientos transaccionales (TRY...CATCH + ROLLBACK)
     6. Roles, usuarios de prueba, GRANT y DENY
     7. Datos de prueba
     8. Pruebas de reglas de negocio (ROLLBACK y DENY)
     9. Consultas analíticas (CTE y Funciones de Ventana)
   ===================================================================== */

-- =====================================================================
-- 0. CREACIÓN DE LA BASE DE DATOS
-- =====================================================================
USE master;
GO
IF DB_ID(N'FarmaRed') IS NOT NULL
BEGIN
    ALTER DATABASE FarmaRed SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE FarmaRed;
END;
GO
CREATE DATABASE FarmaRed;
GO
USE FarmaRed;
GO

-- =====================================================================
-- 1. ESQUEMAS
-- =====================================================================
CREATE SCHEMA Inventario;
GO
CREATE SCHEMA Ventas;
GO
CREATE SCHEMA Auditoria;
GO

-- =====================================================================
-- 2. TABLAS
-- =====================================================================

-- ---------- Esquema Inventario ----------
CREATE TABLE Inventario.Laboratorio (
    IdLaboratorio   INT IDENTITY(1,1) CONSTRAINT PK_Laboratorio PRIMARY KEY,
    Nombre          NVARCHAR(100) NOT NULL CONSTRAINT UQ_Laboratorio_Nombre UNIQUE,
    Pais            NVARCHAR(50)  NOT NULL
);

CREATE TABLE Inventario.Producto (
    IdProducto      INT IDENTITY(1,1) CONSTRAINT PK_Producto PRIMARY KEY,
    Nombre          NVARCHAR(120) NOT NULL,
    PrincipioActivo NVARCHAR(120) NOT NULL,
    IdLaboratorio   INT NOT NULL CONSTRAINT FK_Producto_Laboratorio
                        REFERENCES Inventario.Laboratorio(IdLaboratorio),
    EsControlado    BIT NOT NULL CONSTRAINT DF_Producto_EsControlado DEFAULT (0),
    PrecioVenta     DECIMAL(10,2) NOT NULL CONSTRAINT CK_Producto_Precio CHECK (PrecioVenta > 0)
);

CREATE TABLE Inventario.Sede (
    IdSede          INT IDENTITY(1,1) CONSTRAINT PK_Sede PRIMARY KEY,
    Nombre          NVARCHAR(80) NOT NULL CONSTRAINT UQ_Sede_Nombre UNIQUE,
    Distrito        NVARCHAR(80) NOT NULL,
    Activa          BIT NOT NULL CONSTRAINT DF_Sede_Activa DEFAULT (1)
);

CREATE TABLE Inventario.Lote (
    IdLote           INT IDENTITY(1,1) CONSTRAINT PK_Lote PRIMARY KEY,
    IdProducto       INT NOT NULL CONSTRAINT FK_Lote_Producto
                         REFERENCES Inventario.Producto(IdProducto),
    NumeroLote       NVARCHAR(30) NOT NULL,
    FechaIngreso     DATE NOT NULL CONSTRAINT DF_Lote_FechaIngreso DEFAULT (CAST(GETDATE() AS DATE)),
    FechaVencimiento DATE NOT NULL,
    CostoUnitario    DECIMAL(10,2) NOT NULL CONSTRAINT CK_Lote_Costo CHECK (CostoUnitario > 0),
    CONSTRAINT UQ_Lote_Producto_Numero UNIQUE (IdProducto, NumeroLote),               -- RN-07
    CONSTRAINT CK_Lote_Fechas CHECK (FechaVencimiento > FechaIngreso)                 -- RN-08
);

CREATE TABLE Inventario.StockSede (
    IdSede          INT NOT NULL CONSTRAINT FK_StockSede_Sede REFERENCES Inventario.Sede(IdSede),
    IdLote          INT NOT NULL CONSTRAINT FK_StockSede_Lote REFERENCES Inventario.Lote(IdLote),
    Cantidad        INT NOT NULL CONSTRAINT CK_StockSede_Cantidad CHECK (Cantidad >= 0), -- RN-02
    CONSTRAINT PK_StockSede PRIMARY KEY (IdSede, IdLote)
);

CREATE TABLE Inventario.Transferencia (
    IdTransferencia INT IDENTITY(1,1) CONSTRAINT PK_Transferencia PRIMARY KEY,
    IdSedeOrigen    INT NOT NULL CONSTRAINT FK_Transferencia_Origen  REFERENCES Inventario.Sede(IdSede),
    IdSedeDestino   INT NOT NULL CONSTRAINT FK_Transferencia_Destino REFERENCES Inventario.Sede(IdSede),
    FechaHora       DATETIME2(0) NOT NULL CONSTRAINT DF_Transferencia_Fecha DEFAULT (SYSDATETIME()),
    UsuarioBD       SYSNAME NOT NULL CONSTRAINT DF_Transferencia_Usuario DEFAULT (USER_NAME()),
    CONSTRAINT CK_Transferencia_Sedes CHECK (IdSedeOrigen <> IdSedeDestino)          -- RN-09
);

CREATE TABLE Inventario.DetalleTransferencia (
    IdTransferencia INT NOT NULL CONSTRAINT FK_DetTransf_Transferencia
                        REFERENCES Inventario.Transferencia(IdTransferencia),
    IdLote          INT NOT NULL CONSTRAINT FK_DetTransf_Lote REFERENCES Inventario.Lote(IdLote),
    Cantidad        INT NOT NULL CONSTRAINT CK_DetTransf_Cantidad CHECK (Cantidad > 0),
    CONSTRAINT PK_DetalleTransferencia PRIMARY KEY (IdTransferencia, IdLote)
);
GO

-- ---------- Esquema Ventas ----------
CREATE TABLE Ventas.Cliente (
    IdCliente       INT IDENTITY(1,1) CONSTRAINT PK_Cliente PRIMARY KEY,
    DNI             CHAR(8) NOT NULL CONSTRAINT UQ_Cliente_DNI UNIQUE,
    Nombres         NVARCHAR(80) NOT NULL,
    Apellidos       NVARCHAR(80) NOT NULL,
    Telefono        VARCHAR(15) NULL,
    CONSTRAINT CK_Cliente_DNI CHECK (DNI NOT LIKE '%[^0-9]%')
);

CREATE TABLE Ventas.Medico (
    IdMedico        INT IDENTITY(1,1) CONSTRAINT PK_Medico PRIMARY KEY,
    CMP             VARCHAR(10) NOT NULL CONSTRAINT UQ_Medico_CMP UNIQUE,  -- Colegio Médico del Perú
    Nombres         NVARCHAR(80) NOT NULL,
    Apellidos       NVARCHAR(80) NOT NULL,
    Especialidad    NVARCHAR(80) NULL
);

CREATE TABLE Ventas.Empleado (
    IdEmpleado      INT IDENTITY(1,1) CONSTRAINT PK_Empleado PRIMARY KEY,
    IdSede          INT NOT NULL CONSTRAINT FK_Empleado_Sede REFERENCES Inventario.Sede(IdSede),  -- cross-schema
    Nombres         NVARCHAR(80) NOT NULL,
    Apellidos       NVARCHAR(80) NOT NULL,
    Cargo           NVARCHAR(30) NOT NULL
        CONSTRAINT CK_Empleado_Cargo CHECK (Cargo IN (N'Cajero', N'Químico', N'Almacenero', N'Auditor')),
    UsuarioBD       SYSNAME NULL CONSTRAINT UQ_Empleado_UsuarioBD UNIQUE
);

CREATE TABLE Ventas.Receta (
    IdReceta        INT IDENTITY(1,1) CONSTRAINT PK_Receta PRIMARY KEY,
    IdCliente       INT NOT NULL CONSTRAINT FK_Receta_Cliente REFERENCES Ventas.Cliente(IdCliente),
    IdMedico        INT NOT NULL CONSTRAINT FK_Receta_Medico  REFERENCES Ventas.Medico(IdMedico),
    FechaEmision    DATE NOT NULL,
    FechaVigencia   DATE NOT NULL,
    Diagnostico     NVARCHAR(300) NOT NULL,                                   -- dato sensible
    Estado          VARCHAR(12) NOT NULL CONSTRAINT DF_Receta_Estado DEFAULT ('Pendiente')
        CONSTRAINT CK_Receta_Estado CHECK (Estado IN ('Pendiente', 'Dispensada')),  -- RN-04
    CONSTRAINT CK_Receta_Fechas CHECK (FechaVigencia >= FechaEmision)
);

CREATE TABLE Ventas.DetalleReceta (
    IdReceta        INT NOT NULL CONSTRAINT FK_DetReceta_Receta REFERENCES Ventas.Receta(IdReceta),
    IdProducto      INT NOT NULL CONSTRAINT FK_DetReceta_Producto REFERENCES Inventario.Producto(IdProducto),
    Cantidad        INT NOT NULL CONSTRAINT CK_DetReceta_Cantidad CHECK (Cantidad > 0),
    CONSTRAINT PK_DetalleReceta PRIMARY KEY (IdReceta, IdProducto)
);

CREATE TABLE Ventas.Venta (
    IdVenta         INT IDENTITY(1,1) CONSTRAINT PK_Venta PRIMARY KEY,
    IdSede          INT NOT NULL CONSTRAINT FK_Venta_Sede REFERENCES Inventario.Sede(IdSede),       -- cross-schema
    IdEmpleado      INT NOT NULL CONSTRAINT FK_Venta_Empleado REFERENCES Ventas.Empleado(IdEmpleado),
    IdCliente       INT NULL CONSTRAINT FK_Venta_Cliente REFERENCES Ventas.Cliente(IdCliente),
    IdReceta        INT NULL CONSTRAINT FK_Venta_Receta REFERENCES Ventas.Receta(IdReceta),
    FechaHora       DATETIME2(0) NOT NULL CONSTRAINT DF_Venta_Fecha DEFAULT (SYSDATETIME()),
    Estado          VARCHAR(10) NOT NULL CONSTRAINT DF_Venta_Estado DEFAULT ('Emitida')
        CONSTRAINT CK_Venta_Estado CHECK (Estado IN ('Emitida', 'Anulada')),
    MotivoAnulacion NVARCHAR(200) NULL,
    CONSTRAINT CK_Venta_Motivo CHECK (Estado = 'Emitida' OR MotivoAnulacion IS NOT NULL)          -- RN-06
);
-- Una receta se dispensa en una sola venta (RN-04)
CREATE UNIQUE INDEX UX_Venta_Receta ON Ventas.Venta(IdReceta) WHERE IdReceta IS NOT NULL;

CREATE TABLE Ventas.DetalleVenta (
    IdVenta         INT NOT NULL CONSTRAINT FK_DetVenta_Venta REFERENCES Ventas.Venta(IdVenta),
    IdLote          INT NOT NULL CONSTRAINT FK_DetVenta_Lote REFERENCES Inventario.Lote(IdLote),   -- cross-schema
    Cantidad        INT NOT NULL CONSTRAINT CK_DetVenta_Cantidad CHECK (Cantidad > 0),
    PrecioUnitario  DECIMAL(10,2) NOT NULL CONSTRAINT CK_DetVenta_Precio CHECK (PrecioUnitario > 0),
    CONSTRAINT PK_DetalleVenta PRIMARY KEY (IdVenta, IdLote)
);
GO

-- ---------- Esquema Auditoria ----------
CREATE TABLE Auditoria.LogStock (
    IdLog            BIGINT IDENTITY(1,1) CONSTRAINT PK_LogStock PRIMARY KEY,
    IdSede           INT NOT NULL,
    IdLote           INT NOT NULL,
    CantidadAnterior INT NULL,
    CantidadNueva    INT NOT NULL,
    Operacion        VARCHAR(10) NOT NULL,
    LoginServidor    NVARCHAR(128) NOT NULL CONSTRAINT DF_LogStock_Login DEFAULT (SUSER_SNAME()),
    UsuarioBD        NVARCHAR(128) NOT NULL CONSTRAINT DF_LogStock_Usuario DEFAULT (USER_NAME()),
    FechaHora        DATETIME2(3) NOT NULL CONSTRAINT DF_LogStock_Fecha DEFAULT (SYSDATETIME())
);

CREATE TABLE Auditoria.LogVenta (
    IdLog            BIGINT IDENTITY(1,1) CONSTRAINT PK_LogVenta PRIMARY KEY,
    IdVenta          INT NOT NULL,
    EstadoAnterior   VARCHAR(10) NULL,
    EstadoNuevo      VARCHAR(10) NOT NULL,
    Motivo           NVARCHAR(200) NULL,
    LoginServidor    NVARCHAR(128) NOT NULL CONSTRAINT DF_LogVenta_Login DEFAULT (SUSER_SNAME()),
    UsuarioBD        NVARCHAR(128) NOT NULL CONSTRAINT DF_LogVenta_Usuario DEFAULT (USER_NAME()),
    FechaHora        DATETIME2(3) NOT NULL CONSTRAINT DF_LogVenta_Fecha DEFAULT (SYSDATETIME())
);

CREATE TABLE Auditoria.LogPrecio (
    IdLog            BIGINT IDENTITY(1,1) CONSTRAINT PK_LogPrecio PRIMARY KEY,
    IdProducto       INT NOT NULL,
    PrecioAnterior   DECIMAL(10,2) NOT NULL,
    PrecioNuevo      DECIMAL(10,2) NOT NULL,
    LoginServidor    NVARCHAR(128) NOT NULL CONSTRAINT DF_LogPrecio_Login DEFAULT (SUSER_SNAME()),
    UsuarioBD        NVARCHAR(128) NOT NULL CONSTRAINT DF_LogPrecio_Usuario DEFAULT (USER_NAME()),
    FechaHora        DATETIME2(3) NOT NULL CONSTRAINT DF_LogPrecio_Fecha DEFAULT (SYSDATETIME())
);

CREATE TABLE Auditoria.LogAccesoReceta (
    IdLog            BIGINT IDENTITY(1,1) CONSTRAINT PK_LogAccesoReceta PRIMARY KEY,
    IdReceta         INT NOT NULL,
    LoginServidor    NVARCHAR(128) NOT NULL CONSTRAINT DF_LogAcceso_Login DEFAULT (SUSER_SNAME()),
    UsuarioBD        NVARCHAR(128) NOT NULL CONSTRAINT DF_LogAcceso_Usuario DEFAULT (USER_NAME()),
    FechaHora        DATETIME2(3) NOT NULL CONSTRAINT DF_LogAcceso_Fecha DEFAULT (SYSDATETIME())
);
GO

-- Índices para las consultas analíticas
CREATE INDEX IX_Venta_Sede_Fecha       ON Ventas.Venta(IdSede, FechaHora);
CREATE INDEX IX_DetalleVenta_Lote      ON Ventas.DetalleVenta(IdLote);
CREATE INDEX IX_Lote_FechaVencimiento  ON Inventario.Lote(FechaVencimiento);
GO

-- =====================================================================
-- 3. VISTA: total de cada venta (no se almacena, para respetar 3FN)
-- =====================================================================
CREATE VIEW Ventas.vw_VentaTotal
AS
SELECT v.IdVenta, v.IdSede, v.FechaHora, v.Estado,
       SUM(d.Cantidad * d.PrecioUnitario) AS Total
FROM Ventas.Venta v
JOIN Ventas.DetalleVenta d ON d.IdVenta = v.IdVenta
GROUP BY v.IdVenta, v.IdSede, v.FechaHora, v.Estado;
GO

-- =====================================================================
-- 4. TRIGGERS DE AUDITORÍA
-- =====================================================================

-- 4.1 Logs inmutables (RN-12): INSTEAD OF UPDATE, DELETE en cada tabla de Auditoria
CREATE TRIGGER Auditoria.trg_LogStock_Inmutable ON Auditoria.LogStock
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50100, 'RN-12: los registros de auditoría son inmutables.', 1;
END;
GO
CREATE TRIGGER Auditoria.trg_LogVenta_Inmutable ON Auditoria.LogVenta
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50100, 'RN-12: los registros de auditoría son inmutables.', 1;
END;
GO
CREATE TRIGGER Auditoria.trg_LogPrecio_Inmutable ON Auditoria.LogPrecio
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50100, 'RN-12: los registros de auditoría son inmutables.', 1;
END;
GO
CREATE TRIGGER Auditoria.trg_LogAccesoReceta_Inmutable ON Auditoria.LogAccesoReceta
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50100, 'RN-12: los registros de auditoría son inmutables.', 1;
END;
GO

-- 4.2 Kardex: todo cambio de stock queda registrado (RN-10)
CREATE TRIGGER Inventario.trg_StockSede_Auditoria ON Inventario.StockSede
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Auditoria.LogStock (IdSede, IdLote, CantidadAnterior, CantidadNueva, Operacion)
    SELECT i.IdSede, i.IdLote, d.Cantidad, i.Cantidad,
           CASE WHEN d.IdLote IS NULL THEN 'INSERT' ELSE 'UPDATE' END
    FROM inserted i
    LEFT JOIN deleted d ON d.IdSede = i.IdSede AND d.IdLote = i.IdLote;
END;
GO

-- 4.3 Historial de precios (RN-10)
CREATE TRIGGER Inventario.trg_Producto_Precio ON Inventario.Producto
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(PrecioVenta)
        INSERT INTO Auditoria.LogPrecio (IdProducto, PrecioAnterior, PrecioNuevo)
        SELECT i.IdProducto, d.PrecioVenta, i.PrecioVenta
        FROM inserted i
        JOIN deleted d ON d.IdProducto = i.IdProducto
        WHERE i.PrecioVenta <> d.PrecioVenta;
END;
GO

-- 4.4 Las ventas no se borran, se anulan (RN-06)
CREATE TRIGGER Ventas.trg_Venta_NoBorrar ON Ventas.Venta
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50101, 'RN-06: una venta no se elimina; use Ventas.usp_AnularVenta.', 1;
END;
GO

-- 4.5 Registro de emisión y cambios de estado de la venta (RN-10)
CREATE TRIGGER Ventas.trg_Venta_Auditoria ON Ventas.Venta
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Auditoria.LogVenta (IdVenta, EstadoAnterior, EstadoNuevo, Motivo)
    SELECT i.IdVenta, d.Estado, i.Estado, i.MotivoAnulacion
    FROM inserted i
    LEFT JOIN deleted d ON d.IdVenta = i.IdVenta
    WHERE d.IdVenta IS NULL OR d.Estado <> i.Estado;
END;
GO

-- 4.6 Una receta es un documento sanitario y no se elimina
CREATE TRIGGER Ventas.trg_Receta_NoBorrar ON Ventas.Receta
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 50102, 'Una receta no se puede eliminar.', 1;
END;
GO

-- =====================================================================
-- 5. PROCEDIMIENTOS TRANSACCIONALES
-- =====================================================================

-- 5.1 Operación 2: Ingreso de lote por compra
CREATE PROCEDURE Inventario.usp_IngresarLote
    @IdProducto       INT,
    @NumeroLote       NVARCHAR(30),
    @FechaVencimiento DATE,
    @CostoUnitario    DECIMAL(10,2),
    @IdSede           INT,
    @Cantidad         INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Cantidad IS NULL OR @Cantidad <= 0
            THROW 50201, 'La cantidad ingresada debe ser mayor que cero.', 1;

        IF NOT EXISTS (SELECT 1 FROM Inventario.Sede WHERE IdSede = @IdSede AND Activa = 1)
            THROW 50202, 'La sede no existe o está inactiva.', 1;

        IF EXISTS (SELECT 1 FROM Inventario.Lote WHERE IdProducto = @IdProducto AND NumeroLote = @NumeroLote)
            THROW 50203, 'RN-07: el número de lote ya existe para este producto.', 1;

        IF @FechaVencimiento <= CAST(GETDATE() AS DATE)
            THROW 50204, 'RN-08: la fecha de vencimiento debe ser posterior a la fecha de ingreso.', 1;

        DECLARE @IdLote INT;

        INSERT INTO Inventario.Lote (IdProducto, NumeroLote, FechaVencimiento, CostoUnitario)
        VALUES (@IdProducto, @NumeroLote, @FechaVencimiento, @CostoUnitario);
        SET @IdLote = SCOPE_IDENTITY();

        INSERT INTO Inventario.StockSede (IdSede, IdLote, Cantidad)
        VALUES (@IdSede, @IdLote, @Cantidad);

        COMMIT TRANSACTION;
        SELECT @IdLote AS IdLoteCreado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5.2 Operación 1: Venta (con o sin receta). Elige el lote por FEFO (RN-05)
CREATE PROCEDURE Ventas.usp_RegistrarVenta
    @IdSede     INT,
    @IdEmpleado INT,
    @IdProducto INT,
    @Cantidad   INT,
    @IdCliente  INT = NULL,
    @IdReceta   INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);
        DECLARE @EsControlado BIT, @Precio DECIMAL(10,2), @IdLote INT, @IdVenta INT;

        IF @Cantidad IS NULL OR @Cantidad <= 0
            THROW 50301, 'La cantidad vendida debe ser mayor que cero.', 1;

        SELECT @EsControlado = EsControlado, @Precio = PrecioVenta
        FROM Inventario.Producto WHERE IdProducto = @IdProducto;

        IF @Precio IS NULL
            THROW 50302, 'El producto no existe.', 1;

        IF NOT EXISTS (SELECT 1 FROM Ventas.Empleado WHERE IdEmpleado = @IdEmpleado AND IdSede = @IdSede)
            THROW 50303, 'El empleado no pertenece a la sede de la venta.', 1;

        -- RN-03 y RN-04: producto controlado exige receta vigente, pendiente y químico
        IF @EsControlado = 1
        BEGIN
            IF ISNULL(IS_ROLEMEMBER('rol_quimico'), 0) = 0 AND ISNULL(IS_ROLEMEMBER('db_owner'), 0) = 0
                THROW 50304, 'RN-03: solo un químico farmacéutico puede dispensar productos controlados.', 1;

            IF @IdReceta IS NULL
                THROW 50305, 'RN-03: el producto es controlado y requiere receta.', 1;

            IF NOT EXISTS (SELECT 1
                           FROM Ventas.Receta r WITH (UPDLOCK)
                           JOIN Ventas.DetalleReceta dr ON dr.IdReceta = r.IdReceta
                           WHERE r.IdReceta = @IdReceta
                             AND dr.IdProducto = @IdProducto
                             AND dr.Cantidad >= @Cantidad
                             AND r.FechaVigencia >= @Hoy)
                THROW 50306, 'RN-03: la receta no existe, venció o no incluye este producto y cantidad.', 1;

            IF EXISTS (SELECT 1 FROM Ventas.Receta WHERE IdReceta = @IdReceta AND Estado = 'Dispensada')
                THROW 50307, 'RN-04: la receta ya fue dispensada.', 1;

            SELECT @IdCliente = IdCliente FROM Ventas.Receta WHERE IdReceta = @IdReceta;
        END;

        -- RN-05 (FEFO) + RN-01: lote no vencido con stock suficiente que vence primero
        SELECT TOP (1) @IdLote = s.IdLote
        FROM Inventario.StockSede s WITH (UPDLOCK, ROWLOCK)
        JOIN Inventario.Lote l ON l.IdLote = s.IdLote
        WHERE s.IdSede = @IdSede
          AND l.IdProducto = @IdProducto
          AND l.FechaVencimiento >= @Hoy
          AND s.Cantidad >= @Cantidad
        ORDER BY l.FechaVencimiento, l.IdLote;

        IF @IdLote IS NULL
            THROW 50308, 'RN-01/RN-02: no hay un lote vigente con stock suficiente en la sede.', 1;

        -- RN-02: descuento de stock (el CHECK impide negativos)
        UPDATE Inventario.StockSede
           SET Cantidad = Cantidad - @Cantidad
         WHERE IdSede = @IdSede AND IdLote = @IdLote AND Cantidad >= @Cantidad;

        IF @@ROWCOUNT = 0
            THROW 50309, 'RN-02: stock insuficiente en la sede.', 1;

        INSERT INTO Ventas.Venta (IdSede, IdEmpleado, IdCliente, IdReceta)
        VALUES (@IdSede, @IdEmpleado, @IdCliente, CASE WHEN @EsControlado = 1 THEN @IdReceta ELSE NULL END);
        SET @IdVenta = SCOPE_IDENTITY();

        INSERT INTO Ventas.DetalleVenta (IdVenta, IdLote, Cantidad, PrecioUnitario)
        VALUES (@IdVenta, @IdLote, @Cantidad, @Precio);

        IF @EsControlado = 1
            UPDATE Ventas.Receta SET Estado = 'Dispensada' WHERE IdReceta = @IdReceta;

        COMMIT TRANSACTION;
        SELECT @IdVenta AS IdVentaCreada, @IdLote AS IdLoteVendido;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5.3 Operación 3: Transferencia entre sedes, con reintento ante interbloqueo (1205)
CREATE PROCEDURE Inventario.usp_TransferirStock
    @IdSedeOrigen  INT,
    @IdSedeDestino INT,
    @IdLote        INT,
    @Cantidad      INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Intento INT = 1, @IdTransferencia INT;

    WHILE @Intento <= 3
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            IF @Cantidad IS NULL OR @Cantidad <= 0
                THROW 50401, 'La cantidad a transferir debe ser mayor que cero.', 1;

            IF @IdSedeOrigen = @IdSedeDestino
                THROW 50402, 'RN-09: la sede de origen y destino deben ser distintas.', 1;

            IF NOT EXISTS (SELECT 1 FROM Inventario.Sede WHERE IdSede = @IdSedeDestino AND Activa = 1)
                THROW 50403, 'La sede de destino no existe o está inactiva.', 1;

            IF EXISTS (SELECT 1 FROM Inventario.Lote WHERE IdLote = @IdLote
                         AND FechaVencimiento < CAST(GETDATE() AS DATE))
                THROW 50404, 'RN-01: no se transfiere un lote vencido.', 1;

            -- Resta en origen (RN-02)
            UPDATE Inventario.StockSede
               SET Cantidad = Cantidad - @Cantidad
             WHERE IdSede = @IdSedeOrigen AND IdLote = @IdLote AND Cantidad >= @Cantidad;

            IF @@ROWCOUNT = 0
                THROW 50405, 'RN-02: la sede de origen no tiene stock suficiente del lote.', 1;

            -- Suma en destino
            UPDATE Inventario.StockSede
               SET Cantidad = Cantidad + @Cantidad
             WHERE IdSede = @IdSedeDestino AND IdLote = @IdLote;

            IF @@ROWCOUNT = 0
                INSERT INTO Inventario.StockSede (IdSede, IdLote, Cantidad)
                VALUES (@IdSedeDestino, @IdLote, @Cantidad);

            INSERT INTO Inventario.Transferencia (IdSedeOrigen, IdSedeDestino)
            VALUES (@IdSedeOrigen, @IdSedeDestino);
            SET @IdTransferencia = SCOPE_IDENTITY();

            INSERT INTO Inventario.DetalleTransferencia (IdTransferencia, IdLote, Cantidad)
            VALUES (@IdTransferencia, @IdLote, @Cantidad);

            COMMIT TRANSACTION;
            SELECT @IdTransferencia AS IdTransferenciaCreada;
            RETURN;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF ERROR_NUMBER() = 1205 AND @Intento < 3
            BEGIN
                SET @Intento = @Intento + 1;
                WAITFOR DELAY '00:00:00.200';
            END
            ELSE
            BEGIN
                THROW;
            END
        END CATCH
    END
END;
GO

-- 5.4 Anulación de venta (RN-06): devuelve el stock y deja el motivo
CREATE PROCEDURE Ventas.usp_AnularVenta
    @IdVenta INT,
    @Motivo  NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF @Motivo IS NULL OR LEN(LTRIM(RTRIM(@Motivo))) = 0
            THROW 50501, 'RN-06: la anulación requiere un motivo.', 1;

        IF NOT EXISTS (SELECT 1 FROM Ventas.Venta WITH (UPDLOCK) WHERE IdVenta = @IdVenta AND Estado = 'Emitida')
            THROW 50502, 'La venta no existe o ya está anulada.', 1;

        UPDATE s
           SET s.Cantidad = s.Cantidad + d.Cantidad
        FROM Inventario.StockSede s
        JOIN Ventas.DetalleVenta d ON d.IdLote = s.IdLote
        JOIN Ventas.Venta v ON v.IdVenta = d.IdVenta AND v.IdSede = s.IdSede
        WHERE v.IdVenta = @IdVenta;

        UPDATE Ventas.Venta
           SET Estado = 'Anulada', MotivoAnulacion = @Motivo
         WHERE IdVenta = @IdVenta;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

-- 5.5 Consulta del diagnóstico: único camino, deja rastro (RN-11)
CREATE PROCEDURE Ventas.usp_ConsultarDiagnostico
    @IdReceta INT
AS
BEGIN
    SET NOCOUNT ON;
    IF ISNULL(IS_ROLEMEMBER('rol_quimico'), 0) = 0 AND ISNULL(IS_ROLEMEMBER('db_owner'), 0) = 0
        THROW 50601, 'RN-11: solo el químico farmacéutico puede ver el diagnóstico.', 1;

    INSERT INTO Auditoria.LogAccesoReceta (IdReceta) VALUES (@IdReceta);

    SELECT IdReceta, Diagnostico, FechaEmision, FechaVigencia, Estado
    FROM Ventas.Receta
    WHERE IdReceta = @IdReceta;
END;
GO

-- =====================================================================
-- 6. ROLES, USUARIOS DE PRUEBA, GRANT Y DENY
-- =====================================================================
CREATE ROLE rol_cajero;
CREATE ROLE rol_quimico;
CREATE ROLE rol_almacenero;
CREATE ROLE rol_auditor;
GO

-- Usuarios de base de datos sin login, solo para probar con EXECUTE AS
CREATE USER u_cajero     WITHOUT LOGIN;
CREATE USER u_quimico    WITHOUT LOGIN;
CREATE USER u_almacenero WITHOUT LOGIN;
CREATE USER u_auditor    WITHOUT LOGIN;
ALTER ROLE rol_cajero     ADD MEMBER u_cajero;
ALTER ROLE rol_quimico    ADD MEMBER u_quimico;
ALTER ROLE rol_almacenero ADD MEMBER u_almacenero;
ALTER ROLE rol_auditor    ADD MEMBER u_auditor;
GO

-- ---------- rol_cajero ----------
GRANT SELECT ON SCHEMA::Ventas TO rol_cajero;
GRANT SELECT ON Inventario.StockSede TO rol_cajero;
GRANT SELECT ON Inventario.Producto  TO rol_cajero;
GRANT EXECUTE ON Ventas.usp_RegistrarVenta TO rol_cajero;
DENY SELECT ON Ventas.Receta (Diagnostico) TO rol_cajero;
DENY SELECT ON Inventario.Lote (CostoUnitario) TO rol_cajero;
DENY UPDATE, DELETE ON Ventas.Venta TO rol_cajero;
DENY SELECT ON SCHEMA::Auditoria TO rol_cajero;
GO

-- ---------- rol_quimico ----------
GRANT SELECT, INSERT, UPDATE ON SCHEMA::Ventas TO rol_quimico;
GRANT SELECT ON SCHEMA::Inventario TO rol_quimico;
GRANT EXECUTE ON Ventas.usp_RegistrarVenta TO rol_quimico;
GRANT EXECUTE ON Ventas.usp_AnularVenta TO rol_quimico;
GRANT EXECUTE ON Ventas.usp_ConsultarDiagnostico TO rol_quimico;
DENY SELECT ON Inventario.Lote (CostoUnitario) TO rol_quimico;
DENY DELETE ON Ventas.Receta TO rol_quimico;
DENY INSERT, UPDATE, DELETE ON SCHEMA::Auditoria TO rol_quimico;
GO

-- ---------- rol_almacenero ----------
GRANT SELECT, INSERT, UPDATE ON SCHEMA::Inventario TO rol_almacenero;
GRANT EXECUTE ON Inventario.usp_IngresarLote TO rol_almacenero;
GRANT EXECUTE ON Inventario.usp_TransferirStock TO rol_almacenero;
DENY SELECT ON SCHEMA::Ventas TO rol_almacenero;
DENY UPDATE ON Inventario.Producto (PrecioVenta) TO rol_almacenero;
DENY SELECT ON SCHEMA::Auditoria TO rol_almacenero;
GO

-- ---------- rol_auditor ----------
GRANT SELECT ON SCHEMA::Inventario TO rol_auditor;
GRANT SELECT ON SCHEMA::Ventas     TO rol_auditor;
GRANT SELECT ON SCHEMA::Auditoria  TO rol_auditor;
DENY INSERT, UPDATE, DELETE ON SCHEMA::Inventario TO rol_auditor;
DENY INSERT, UPDATE, DELETE ON SCHEMA::Ventas     TO rol_auditor;
DENY INSERT, UPDATE, DELETE ON SCHEMA::Auditoria  TO rol_auditor;
DENY SELECT ON Ventas.Receta (Diagnostico) TO rol_auditor;
GO

-- =====================================================================
-- 7. DATOS DE PRUEBA
-- =====================================================================
INSERT INTO Inventario.Laboratorio (Nombre, Pais) VALUES
 (N'Laboratorios Portugal', N'Perú'),
 (N'Medifarma', N'Perú'),
 (N'Bayer', N'Alemania');

INSERT INTO Inventario.Producto (Nombre, PrincipioActivo, IdLaboratorio, EsControlado, PrecioVenta) VALUES
 (N'Paracetamol 500 mg x 100 tab', N'Paracetamol', 1, 0, 12.50),
 (N'Ibuprofeno 400 mg x 100 tab',  N'Ibuprofeno', 2, 0, 18.00),
 (N'Amoxicilina 500 mg x 21 cap',  N'Amoxicilina', 2, 0, 15.90),
 (N'Clonazepam 2 mg x 30 tab',     N'Clonazepam', 3, 1, 45.00),
 (N'Tramadol 50 mg x 10 cap',      N'Tramadol', 1, 1, 22.00);

INSERT INTO Inventario.Sede (Nombre, Distrito) VALUES
 (N'FarmaRed Centro',      N'Tambopata'),
 (N'FarmaRed Mercado',     N'Tambopata'),
 (N'FarmaRed Las Piedras', N'Las Piedras');

INSERT INTO Ventas.Empleado (IdSede, Nombres, Apellidos, Cargo, UsuarioBD) VALUES
 (1, N'Rosa',   N'Quispe Mamani', N'Cajero',     N'u_cajero'),
 (1, N'Carlos', N'Huamán Ríos',   N'Químico',    N'u_quimico'),
 (1, N'Jorge',  N'Vela Flores',   N'Almacenero', N'u_almacenero'),
 (1, N'Lucía',  N'Torres Pinedo', N'Auditor',    N'u_auditor'),
 (2, N'Ana',    N'Ccori Soto',    N'Cajero',     NULL);

INSERT INTO Ventas.Cliente (DNI, Nombres, Apellidos, Telefono) VALUES
 ('45879632', N'María',  N'Pérez Gómez',  '987654321'),
 ('70125896', N'Luis',   N'Ramírez Díaz', '912345678'),
 ('41236985', N'Carmen', N'Salas Rojas',  NULL);

INSERT INTO Ventas.Medico (CMP, Nombres, Apellidos, Especialidad) VALUES
 ('045123', N'Pedro', N'Gutiérrez León', N'Psiquiatría'),
 ('052369', N'Elena', N'Mendoza Arce',  N'Medicina General');
GO

-- Lotes mediante el procedimiento (dispara auditoría de stock)
DECLARE @v1 DATE = DATEADD(MONTH, 3,  CAST(GETDATE() AS DATE));
DECLARE @v2 DATE = DATEADD(MONTH, 12, CAST(GETDATE() AS DATE));
DECLARE @v3 DATE = DATEADD(MONTH, 18, CAST(GETDATE() AS DATE));
EXEC Inventario.usp_IngresarLote 1, N'PAR-2401', @v1, 6.00,  1, 200;
EXEC Inventario.usp_IngresarLote 1, N'PAR-2402', @v2, 6.20,  1, 150;
EXEC Inventario.usp_IngresarLote 2, N'IBU-2401', @v2, 9.00,  1, 120;
EXEC Inventario.usp_IngresarLote 3, N'AMX-2401', @v3, 7.50,  2, 80;
EXEC Inventario.usp_IngresarLote 4, N'CLZ-2401', @v2, 25.00, 1, 40;
EXEC Inventario.usp_IngresarLote 5, N'TRM-2401', @v1, 11.00, 1, 30;
GO

-- Lote vencido cargado directamente (para probar RN-01)
DECLARE @IdLoteVencido INT;
INSERT INTO Inventario.Lote (IdProducto, NumeroLote, FechaIngreso, FechaVencimiento, CostoUnitario)
VALUES (2, N'IBU-2301', DATEADD(YEAR, -2, CAST(GETDATE() AS DATE)), DATEADD(DAY, -10, CAST(GETDATE() AS DATE)), 8.50);
SET @IdLoteVencido = SCOPE_IDENTITY();
INSERT INTO Inventario.StockSede (IdSede, IdLote, Cantidad) VALUES (2, @IdLoteVencido, 25);
GO

-- Recetas
INSERT INTO Ventas.Receta (IdCliente, IdMedico, FechaEmision, FechaVigencia, Diagnostico) VALUES
 (1, 1, CAST(GETDATE() AS DATE), DATEADD(DAY, 30, CAST(GETDATE() AS DATE)), N'Trastorno de ansiedad generalizada'),
 (2, 2, DATEADD(DAY, -60, CAST(GETDATE() AS DATE)), DATEADD(DAY, -30, CAST(GETDATE() AS DATE)), N'Dolor lumbar agudo');
INSERT INTO Ventas.DetalleReceta (IdReceta, IdProducto, Cantidad) VALUES
 (1, 4, 1),
 (2, 5, 1);
GO

-- Ventas de ejemplo (sin receta)
EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 1, @IdProducto = 1, @Cantidad = 3, @IdCliente = 3;
EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 1, @IdProducto = 2, @Cantidad = 2;
EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 1, @IdProducto = 1, @Cantidad = 5;
GO

-- Transferencia de ejemplo: 20 unidades del lote PAR-2402 de Centro a Mercado
DECLARE @IdLotePar INT = (SELECT IdLote FROM Inventario.Lote WHERE NumeroLote = N'PAR-2402');
EXEC Inventario.usp_TransferirStock @IdSedeOrigen = 1, @IdSedeDestino = 2, @IdLote = @IdLotePar, @Cantidad = 20;
GO

-- Cambio de precio (queda en Auditoria.LogPrecio)
UPDATE Inventario.Producto SET PrecioVenta = 13.00 WHERE IdProducto = 1;
GO

-- =====================================================================
-- 8. PRUEBAS DE REGLAS DE NEGOCIO
--    Cada prueba captura su error y lo muestra en la pestaña Mensajes,
--    así el script completo termina sin detenerse.
-- =====================================================================
PRINT '===== PRUEBAS DE REGLAS DE NEGOCIO =====';
GO

-- P1. Venta exitosa de producto controlado por el químico con receta vigente (RN-03, RN-04)
BEGIN TRY
    EXECUTE AS USER = 'u_quimico';
    EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 2, @IdProducto = 4, @Cantidad = 1, @IdReceta = 1;
    REVERT;
    PRINT 'P1 OK: venta controlada registrada y receta marcada como Dispensada.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P1 ERROR inesperado: ', ERROR_MESSAGE());
END CATCH;
GO

-- P2. La misma receta no se puede dispensar dos veces (RN-04) -> ROLLBACK
BEGIN TRY
    EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 2, @IdProducto = 4, @Cantidad = 1, @IdReceta = 1;
    PRINT 'P2 FALLÓ: se permitió dispensar dos veces.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P2 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P3. El cajero no puede vender un controlado (RN-03) -> ROLLBACK
BEGIN TRY
    EXECUTE AS USER = 'u_cajero';
    EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 1, @IdProducto = 5, @Cantidad = 1, @IdReceta = 2;
    REVERT;
    PRINT 'P3 FALLÓ: el cajero vendió un producto controlado.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P3 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P4. Receta vencida (RN-03) -> ROLLBACK
BEGIN TRY
    EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 2, @IdProducto = 5, @Cantidad = 1, @IdReceta = 2;
    PRINT 'P4 FALLÓ: se vendió con receta vencida.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P4 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P5. Solo hay lote vencido en la sede 2 para Ibuprofeno (RN-01) -> ROLLBACK
BEGIN TRY
    EXEC Ventas.usp_RegistrarVenta @IdSede = 2, @IdEmpleado = 5, @IdProducto = 2, @Cantidad = 1;
    PRINT 'P5 FALLÓ: se vendió un lote vencido.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P5 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P6. Stock insuficiente (RN-02) -> ROLLBACK
BEGIN TRY
    EXEC Ventas.usp_RegistrarVenta @IdSede = 1, @IdEmpleado = 1, @IdProducto = 2, @Cantidad = 5000;
    PRINT 'P6 FALLÓ: se vendió más de lo que hay en stock.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P6 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P7. Lote duplicado (RN-07) -> ROLLBACK
BEGIN TRY
    DECLARE @f DATE = DATEADD(MONTH, 6, CAST(GETDATE() AS DATE));
    EXEC Inventario.usp_IngresarLote 1, N'PAR-2401', @f, 6.00, 1, 10;
    PRINT 'P7 FALLÓ: se aceptó un lote duplicado.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P7 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P8. Transferencia a la misma sede (RN-09) -> ROLLBACK
BEGIN TRY
    EXEC Inventario.usp_TransferirStock @IdSedeOrigen = 1, @IdSedeDestino = 1, @IdLote = 1, @Cantidad = 5;
    PRINT 'P8 FALLÓ: se transfirió a la misma sede.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P8 OK (ROLLBACK esperado): ', ERROR_MESSAGE());
END CATCH;
GO

-- P9. Una venta no se borra (RN-06)
BEGIN TRY
    DELETE FROM Ventas.Venta WHERE IdVenta = 1;
    PRINT 'P9 FALLÓ: se borró una venta.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P9 OK (bloqueado por trigger INSTEAD OF): ', ERROR_MESSAGE());
END CATCH;
GO

-- P10. Los logs no se modifican (RN-12)
BEGIN TRY
    UPDATE Auditoria.LogStock SET CantidadNueva = 0;
    PRINT 'P10 FALLÓ: se modificó un log.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P10 OK (bloqueado por trigger INSTEAD OF): ', ERROR_MESSAGE());
END CATCH;
GO

-- P11. El cajero no ve el diagnóstico (DENY por columna, RN-11)
BEGIN TRY
    EXECUTE AS USER = 'u_cajero';
    SELECT Diagnostico FROM Ventas.Receta;
    REVERT;
    PRINT 'P11 FALLÓ: el cajero vio el diagnóstico.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P11 OK (DENY): ', ERROR_MESSAGE());
END CATCH;
GO

-- P12. El cajero no ve el costo de compra (DENY por columna)
BEGIN TRY
    EXECUTE AS USER = 'u_cajero';
    SELECT CostoUnitario FROM Inventario.Lote;
    REVERT;
    PRINT 'P12 FALLÓ: el cajero vio el costo.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P12 OK (DENY): ', ERROR_MESSAGE());
END CATCH;
GO

-- P13. El almacenero no accede al esquema Ventas (DENY de esquema)
BEGIN TRY
    EXECUTE AS USER = 'u_almacenero';
    SELECT TOP (1) * FROM Ventas.Cliente;
    REVERT;
    PRINT 'P13 FALLÓ: el almacenero vio clientes.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P13 OK (DENY): ', ERROR_MESSAGE());
END CATCH;
GO

-- P14. El auditor lee los logs pero no puede escribir (DENY de escritura)
BEGIN TRY
    EXECUTE AS USER = 'u_auditor';
    DECLARE @n INT = (SELECT COUNT(*) FROM Auditoria.LogStock);
    PRINT CONCAT('P14a OK: el auditor lee ', @n, ' registros de LogStock.');
    UPDATE Inventario.Producto SET PrecioVenta = 1 WHERE IdProducto = 1;
    REVERT;
    PRINT 'P14b FALLÓ: el auditor modificó un precio.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P14b OK (DENY): ', ERROR_MESSAGE());
END CATCH;
GO

-- P15. El químico consulta el diagnóstico y queda registrado (RN-11)
BEGIN TRY
    EXECUTE AS USER = 'u_quimico';
    EXEC Ventas.usp_ConsultarDiagnostico @IdReceta = 1;
    REVERT;
    PRINT 'P15 OK: diagnóstico consultado y acceso registrado en Auditoria.LogAccesoReceta.';
END TRY
BEGIN CATCH
    IF USER_NAME() <> 'dbo' REVERT;
    PRINT CONCAT('P15 ERROR inesperado: ', ERROR_MESSAGE());
END CATCH;
GO

-- P16. Anulación correcta de una venta (RN-06): devuelve stock y registra el motivo
BEGIN TRY
    EXEC Ventas.usp_AnularVenta @IdVenta = 2, @Motivo = N'Cliente devolvió el producto sellado';
    PRINT 'P16 OK: venta 2 anulada, stock devuelto y cambio registrado en LogVenta.';
END TRY
BEGIN CATCH
    PRINT CONCAT('P16 ERROR inesperado: ', ERROR_MESSAGE());
END CATCH;
GO

-- Resultado de la auditoría
SELECT 'LogStock' AS Tabla, COUNT(*) AS Registros FROM Auditoria.LogStock
UNION ALL SELECT 'LogVenta', COUNT(*) FROM Auditoria.LogVenta
UNION ALL SELECT 'LogPrecio', COUNT(*) FROM Auditoria.LogPrecio
UNION ALL SELECT 'LogAccesoReceta', COUNT(*) FROM Auditoria.LogAccesoReceta;
GO

-- =====================================================================
-- 9. CONSULTAS ANALÍTICAS (CTE y Funciones de Ventana)
-- =====================================================================

-- 9.1 Top 5 productos por sede y mes (CTE + RANK)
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
ORDER BY IdSede, Mes, Puesto;
GO

-- 9.2 Venta acumulada y variación mensual por sede (SUM OVER + LAG)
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
ORDER BY IdSede, Mes;
GO

-- 9.3 Lotes con stock que vencen en los próximos 90 días (CTE + ROW_NUMBER)
WITH PorVencer AS (
    SELECT s.IdSede, se.Nombre AS Sede, p.Nombre AS Producto, l.NumeroLote,
           l.FechaVencimiento, s.Cantidad,
           DATEDIFF(DAY, CAST(GETDATE() AS DATE), l.FechaVencimiento) AS DiasParaVencer
    FROM Inventario.StockSede s
    JOIN Inventario.Lote l     ON l.IdLote = s.IdLote
    JOIN Inventario.Producto p ON p.IdProducto = l.IdProducto
    JOIN Inventario.Sede se    ON se.IdSede = s.IdSede
    WHERE s.Cantidad > 0
      AND l.FechaVencimiento BETWEEN CAST(GETDATE() AS DATE) AND DATEADD(DAY, 90, CAST(GETDATE() AS DATE))
)
SELECT *, ROW_NUMBER() OVER (PARTITION BY IdSede ORDER BY DiasParaVencer) AS Prioridad
FROM PorVencer
ORDER BY IdSede, Prioridad;
GO

-- 9.4 Kardex de un lote desde la auditoría (ROW_NUMBER + SUM OVER)
SELECT IdSede, IdLote, FechaHora, Operacion, CantidadAnterior, CantidadNueva,
       CantidadNueva - ISNULL(CantidadAnterior, 0) AS Movimiento,
       ROW_NUMBER() OVER (PARTITION BY IdSede, IdLote ORDER BY IdLog) AS NroMovimiento,
       SUM(CantidadNueva - ISNULL(CantidadAnterior, 0))
           OVER (PARTITION BY IdSede, IdLote ORDER BY IdLog ROWS UNBOUNDED PRECEDING) AS SaldoCalculado
FROM Auditoria.LogStock
WHERE IdLote = (SELECT IdLote FROM Inventario.Lote WHERE NumeroLote = N'PAR-2402')
ORDER BY IdSede, IdLog;
GO

PRINT '===== FarmaRed creado correctamente =====';
GO
