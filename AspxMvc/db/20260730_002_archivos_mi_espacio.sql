/*
    Archivos privados de Mi Espacio.

    Los binarios se guardan en App_Data/MiEspacio y nunca se exponen mediante
    una URL pública. La descarga pasa por MiEspacioController, que valida la
    sesión y que el contenido pertenezca a la audiencia del colaborador.
*/

IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NOT NULL
BEGIN
    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'ArchivoNombreOriginal') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD ArchivoNombreOriginal NVARCHAR(260) NULL;

    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'ArchivoRutaInterna') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD ArchivoRutaInterna NVARCHAR(700) NULL;

    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'ArchivoMime') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD ArchivoMime NVARCHAR(120) NULL;

    IF COL_LENGTH('dbo.MiEspacio_Contenido', 'ArchivoTamanoBytes') IS NULL
        ALTER TABLE dbo.MiEspacio_Contenido ADD ArchivoTamanoBytes BIGINT NULL;
END;
GO
