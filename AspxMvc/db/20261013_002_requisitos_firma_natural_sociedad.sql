SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Servicio int = (SELECT TOP(1) idServicio FROM dbo.GTSERVICIOS
    WHERE descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA' ORDER BY idServicio);
IF @Servicio IS NULL THROW 50001, 'No existe el servicio Firma Electrónica.', 1;

DECLARE @Lista TABLE (Orden int PRIMARY KEY, Tipo varchar(50), Texto nvarchar(350),
    Anterior nvarchar(350), RequisitoId int NULL, AnteriorId int NULL);
INSERT @Lista(Orden,Tipo,Texto,Anterior) VALUES
    (1,'NATURAL',N'Cédula de la persona con todos sus datos visibles (Reverso y Anverso)',N'Foto de la cedula parte delantera y posterior%'),
    (2,'NATURAL',N'RUC de la persona natural',N'RUC (En caso de que la firma sea sin ruc%'),
    (3,'NATURAL',N'Selfie con el anverso de la cédula',N'Foto de la persona junto con su cedula%'),
    (4,'NATURAL',N'En caso de ser de 3ra edad, un video con algunos datos que tiene Kathy',N'PARA MAYORES DE 64 AÑOS:%'),
    (5,'EMPRESA',N'Cédula de la persona con todos sus datos visibles de la persona que va a firmar (Reverso y Anverso)',NULL),
    (6,'EMPRESA',N'RUC de la empresa',NULL),
    (7,'EMPRESA',N'Selfie con el anverso de la cédula',NULL),
    (8,'EMPRESA',N'En caso de ser de 3ra edad, un video con algunos datos que tiene Kathy',NULL),
    (9,'EMPRESA',N'En caso de que la persona que va a firmar no es el representante legal, se debe adjuntar un documento donde se confirme esto y que la persona tiene la autorización',NULL);

UPDATE L SET AnteriorId = (SELECT TOP(1) R.sec FROM dbo.GTSERVICIOREQUISITOS R
    INNER JOIN dbo.GTSERVICIOSAREAS A ON A.idServicio=@Servicio AND TRY_CONVERT(int,A.area)=R.sec
        AND A.tipo IN ('requisito','requisito_legado')
    WHERE R.tipo=L.Tipo AND R.requisito COLLATE Latin1_General_CI_AI LIKE L.Anterior
    ORDER BY R.sec) FROM @Lista L;

DECLARE @Orden int=1, @Tipo varchar(50), @Texto nvarchar(350), @Id int;
WHILE @Orden<=9
BEGIN
    SELECT @Tipo=Tipo,@Texto=Texto FROM @Lista WHERE Orden=@Orden;
    SET @Id=(SELECT TOP(1) sec FROM dbo.GTSERVICIOREQUISITOS WITH(UPDLOCK,HOLDLOCK)
        WHERE tipo=@Tipo AND requisito=@Texto ORDER BY sec);
    IF @Id IS NULL
    BEGIN
        INSERT dbo.GTSERVICIOREQUISITOS(tipo,requisito) VALUES(@Tipo,@Texto);
        SET @Id=CONVERT(int,SCOPE_IDENTITY());
    END;
    UPDATE @Lista SET RequisitoId=@Id WHERE Orden=@Orden;
    SET @Orden+=1;
END;

-- Los requisitos antiguos y sus respuestas se conservan para el historial.
UPDATE A SET tipo='requisito_legado' FROM dbo.GTSERVICIOSAREAS A
    WHERE A.idServicio=@Servicio AND A.tipo='requisito'
        AND NOT EXISTS(SELECT 1 FROM @Lista L WHERE L.RequisitoId=TRY_CONVERT(int,A.area));

SET @Orden=1;
WHILE @Orden<=9
BEGIN
    SELECT @Id=RequisitoId FROM @Lista WHERE Orden=@Orden;
    IF NOT EXISTS(SELECT 1 FROM dbo.GTSERVICIOSAREAS WITH(UPDLOCK,HOLDLOCK)
        WHERE idServicio=@Servicio AND tipo='requisito' AND TRY_CONVERT(int,area)=@Id)
        INSERT dbo.GTSERVICIOSAREAS(idServicio,area,tipo) VALUES(@Servicio,CONVERT(varchar(50),@Id),'requisito');
    SET @Orden+=1;
END;

INSERT dbo.GTSERVICIODEVREQ(idClientesServicios,idDevolucionRequisitos,estado)
SELECT V.sec,L.RequisitoId,D.estado FROM dbo.GTCLIENTESSERVICIOS V
    INNER JOIN dbo.CLIENTES C ON C.codCliente=V.idCliente
    LEFT JOIN dbo.FirmaElectronicaRequisitosTipo T ON T.VentaId=V.sec
    INNER JOIN @Lista L ON L.Tipo='NATURAL' AND L.AnteriorId IS NOT NULL
    CROSS APPLY(SELECT TOP(1) estado FROM dbo.GTSERVICIODEVREQ
        WHERE idClientesServicios=V.sec AND idDevolucionRequisitos=L.AnteriorId ORDER BY sec DESC) D
WHERE V.idServicio=@Servicio AND COALESCE(T.Tipo,CASE WHEN C.tipo_cliente='2' THEN 'EMPRESA' ELSE 'NATURAL' END)='NATURAL'
    AND NOT EXISTS(SELECT 1 FROM dbo.GTSERVICIODEVREQ
        WHERE idClientesServicios=V.sec AND idDevolucionRequisitos=L.RequisitoId);

COMMIT;
