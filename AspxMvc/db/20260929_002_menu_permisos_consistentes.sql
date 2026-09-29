SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @SiguienteId INT;
DECLARE @PadreCotizaciones INT;
DECLARE @PadreServicios INT;
DECLARE @PadreAnalisis INT;
DECLARE @PadreExperticia INT;

SELECT TOP (1) @PadreCotizaciones=id
FROM dbo.MENU
WHERE UPPER(LTRIM(RTRIM(descripcion)))='COTIZACIONES';

SELECT TOP (1) @PadreAnalisis=id
FROM dbo.MENU
WHERE tipo='ANALISIS' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('ANALISIS','ANÁLISIS');

SELECT TOP (1) @PadreExperticia=id
FROM dbo.MENU
WHERE tipo='EXPERTICIA' AND UPPER(LTRIM(RTRIM(descripcion)))='EXPERTICIA AL CLIENTE';

IF @PadreCotizaciones IS NULL OR @PadreAnalisis IS NULL OR @PadreExperticia IS NULL
    THROW 50010, 'No se encontraron los menús base requeridos.', 1;

-- Accesos de cotizaciones que antes se agregaban directamente desde el código.
IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/gtventas.aspx?modo=cotizacion')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreCotizaciones,'NUEVA COTIZACIÓN','GestionTributaria/GTVENTAS.aspx?modo=COTIZACION',@PadreCotizaciones,'COMERCIAL');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/repositoriocotizaciones.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreCotizaciones,'REPOSITORIO DE COTIZACIONES','GestionTributaria/RepositorioCotizaciones.aspx',@PadreCotizaciones,'COMERCIAL');
END;

-- Servicios pasa a ser un menú real y configurable.
SELECT TOP (1) @PadreServicios=id
FROM dbo.MENU
WHERE tipo='COMERCIAL' AND UPPER(LTRIM(RTRIM(descripcion)))='SERVICIOS' AND ISNULL(LTRIM(RTRIM(padre)),'')='';

IF @PadreServicios IS NULL
BEGIN
    SELECT @PadreServicios=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@PadreServicios,NULL,'SERVICIOS','',0,'COMERCIAL');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='mantenimientos/servicioscliente.aspx?op=nuevo')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreServicios,'NUEVO','Mantenimientos/ServiciosCliente.aspx?op=nuevo',@PadreServicios,'COMERCIAL');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='mantenimientos/servicioscliente.aspx?op=consultas')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreServicios,'CONSULTAS','Mantenimientos/ServiciosCliente.aspx?op=consultas',@PadreServicios,'COMERCIAL');
END;

-- Accesos transversales que antes aparecían sin permiso almacenado.
IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/xperticia360.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,NULL,'CLIENTE 360','GestionTributaria/Xperticia360.aspx',0,'COMERCIAL');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/servicioclientecrm.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,NULL,'ATENCIÓN CLIENTE','GestionTributaria/ServicioClienteCRM.aspx',0,'COMERCIAL');
END;

-- Opciones del flujo de trámites de Análisis.
UPDATE dbo.MENU
SET url='GestionTributaria/Seguimiento.aspx'
WHERE id=29 OR (tipo='ANALISIS' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('SEGUIMIENTO TRAMITES','SEGUIMIENTO TRÁMITES'));

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/oportunidadtramite.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreAnalisis,'REPOSITORIO DE TRÁMITES','GestionTributaria/OportunidadTramite.aspx',@PadreAnalisis,'ANALISIS');
END;

IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/tramitesanalisis.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreAnalisis,'TRÁMITES EN ANÁLISIS','GestionTributaria/TramitesAnalisis.aspx',@PadreAnalisis,'ANALISIS');
END;

-- La portada de Servicio al Cliente también queda asignable.
IF NOT EXISTS (SELECT 1 FROM dbo.MENU WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/inicioserviciocliente.aspx')
BEGIN
    SELECT @SiguienteId=ISNULL(MAX(id),0)+1 FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
    INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
    VALUES (@SiguienteId,@PadreExperticia,'DASHBOARD','GestionTributaria/InicioServicioCliente.aspx',@PadreExperticia,'EXPERTICIA');
END;

COMMIT TRANSACTION;

SELECT id,padre,descripcion,url,padreArbol,tipo
FROM dbo.MENU
WHERE LOWER(REPLACE(LTRIM(RTRIM(url)),'~/','')) IN
(
    'gestiontributaria/gtventas.aspx?modo=cotizacion',
    'gestiontributaria/repositoriocotizaciones.aspx',
    'mantenimientos/servicioscliente.aspx?op=nuevo',
    'mantenimientos/servicioscliente.aspx?op=consultas',
    'gestiontributaria/xperticia360.aspx',
    'gestiontributaria/servicioclientecrm.aspx',
    'gestiontributaria/seguimiento.aspx',
    'gestiontributaria/oportunidadtramite.aspx',
    'gestiontributaria/tramitesanalisis.aspx',
    'gestiontributaria/inicioserviciocliente.aspx'
)
ORDER BY id;
