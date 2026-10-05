SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID('dbo.SidebarOrdenPerfil', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.SidebarOrdenPerfil (
        IdPerfil int NOT NULL,
        IdMenu int NOT NULL,
        Posicion int NOT NULL,
        CONSTRAINT PK_SidebarOrdenPerfil PRIMARY KEY (IdPerfil, IdMenu),
        CONSTRAINT CK_SidebarOrdenPerfil_Posicion CHECK (Posicion >= 0)
    );
END;

COMMIT TRANSACTION;
