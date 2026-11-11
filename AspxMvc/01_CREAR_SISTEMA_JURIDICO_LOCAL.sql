-- ==============================================================================
-- SCRIPT DE INICIALIZACIÓN: SISTEMA JURÍDICO NÚMEROS (MODO LOCAL AISLADO)
-- Base de Datos: SistemaJuridicoLocal
-- ==============================================================================

USE master;
GO

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'SistemaJuridicoLocal')
BEGIN
    CREATE DATABASE SistemaJuridicoLocal;
END
GO

USE SistemaJuridicoLocal;
GO

-- 1. CATÁLOGO DE PAÍSES (Ecuador + Países Nipponflex)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalPaises')
BEGIN
    CREATE TABLE LegalPaises (
        PaisId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        CodigoISO VARCHAR(5) NOT NULL,
        EsLocal BIT NOT NULL DEFAULT 0, -- 1 = Ecuador, 0 = Internacional
        ZonaHoraria VARCHAR(50) NULL,
        Activo BIT NOT NULL DEFAULT 1
    );

    INSERT INTO LegalPaises (Nombre, CodigoISO, EsLocal, ZonaHoraria) VALUES 
    ('Ecuador', 'EC', 1, 'America/Guayaquil'),
    ('Colombia', 'CO', 0, 'America/Bogota'),
    ('Perú', 'PE', 0, 'America/Lima'),
    ('Chile', 'CL', 0, 'America/Santiago'),
    ('México', 'MX', 0, 'America/Mexico_City'),
    ('Argentina', 'AR', 0, 'America/Argentina/Buenos_Aires'),
    ('Costa Rica', 'CR', 0, 'America/Costa_Rica'),
    ('Paraguay', 'PY', 0, 'America/Asuncion'),
    ('Portugal', 'PT', 0, 'Europe/Lisbon');
END
GO

-- 2. CLIENTES
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalClientes')
BEGIN
    CREATE TABLE LegalClientes (
        ClienteId INT IDENTITY(1,1) PRIMARY KEY,
        NombreRazonSocial NVARCHAR(250) NOT NULL,
        Identificacion VARCHAR(30) NULL, -- RUC, Cédula o Tax ID
        TipoCliente VARCHAR(20) NOT NULL DEFAULT 'EMPRESA', -- EMPRESA / PERSONA
        PaisId INT FOREIGN KEY REFERENCES LegalPaises(PaisId),
        Email NVARCHAR(150) NULL,
        Telefono VARCHAR(50) NULL,
        Direccion NVARCHAR(300) NULL,
        FechaRegistro DATETIME NOT NULL DEFAULT GETDATE(),
        Activo BIT NOT NULL DEFAULT 1
    );
END
GO

-- 3. CONTRAPARTES Y SUS ABOGADOS
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalContrapartes')
BEGIN
    CREATE TABLE LegalContrapartes (
        ContraparteId INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(250) NOT NULL,
        Identificacion VARCHAR(30) NULL,
        AbogadoPatrocinador NVARCHAR(200) NULL,
        ContactoAbogado NVARCHAR(150) NULL,
        Notas NVARCHAR(500) NULL,
        Activo BIT NOT NULL DEFAULT 1
    );
END
GO

-- 4. EXPEDIENTES / ASUNTOS (Local e Internacional)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalExpedientes')
BEGIN
    CREATE TABLE LegalExpedientes (
        ExpedienteId INT IDENTITY(1,1) PRIMARY KEY,
        CodigoIdentificador VARCHAR(50) NOT NULL, -- Ej: EXP-2026-001
        Titulo NVARCHAR(300) NOT NULL,
        ClienteId INT NOT NULL FOREIGN KEY REFERENCES LegalClientes(ClienteId),
        ContraparteId INT NULL FOREIGN KEY REFERENCES LegalContrapartes(ContraparteId),
        PaisId INT NOT NULL FOREIGN KEY REFERENCES LegalPaises(PaisId),
        Ambito VARCHAR(20) NOT NULL DEFAULT 'LOCAL', -- LOCAL / INTERNACIONAL
        Materia NVARCHAR(100) NOT NULL, -- Juicio Civil, Alimentos, SRI, SuperCías, Contratos, etc.
        EntidadJudicatura NVARCHAR(200) NULL, -- Ej: Unidad Judicial Civil Quito, SRI, SuperCias
        NumeroProceso VARCHAR(100) NULL, -- Número de juicio o trámite oficial
        Estado VARCHAR(50) NOT NULL DEFAULT 'ACTIVO', -- ACTIVO, EN_TRAMITE, SUSPENDIDO, FINALIZADO
        AbogadaResponsable NVARCHAR(150) NOT NULL,
        ExpedientePadreId INT NULL FOREIGN KEY REFERENCES LegalExpedientes(ExpedienteId), -- Para incidentes o filiales vinculadas
        FechaApertura DATETIME NOT NULL DEFAULT GETDATE(),
        FechaCierre DATETIME NULL
    );
END
GO

-- 5. BITÁCORA CRONOLÓGICA (Notas Internas vs. Resumen Cliente)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'LegalBitacora')
BEGIN
    CREATE TABLE LegalBitacora (
        BitacoraId INT IDENTITY(1,1) PRIMARY KEY,
        ExpedienteId INT NOT NULL FOREIGN KEY REFERENCES LegalExpedientes(ExpedienteId),
        TipoActuacion VARCHAR(50) NOT NULL, -- LLAMADA, REUNION, ESCRITO, NOTIFICACION, GESTION
        Descripcion NVARCHAR(MAX) NOT NULL,
        EsNotaInterna BIT NOT NULL DEFAULT 1, -- 1 = Privado de la firma, 0 = Visible para el cliente
        UsuarioResponsable NVARCHAR(150) NOT NULL,
        FechaActuacion DATETIME NOT NULL DEFAULT GETDATE(),
        FechaRegistro DATETIME NOT NULL DEFAULT GETDATE()
    );
END
GO
