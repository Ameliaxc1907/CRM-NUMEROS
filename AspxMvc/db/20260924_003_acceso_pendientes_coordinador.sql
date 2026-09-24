SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.PERFILES
    WHERE idMenu = 31
      AND idPerfil = 2
)
BEGIN
    INSERT INTO dbo.PERFILES (idMenu, idPerfil)
    VALUES (31, 2);
END;

INSERT INTO dbo.MENUACCESO (mac_idMenu, mac_idUser)
SELECT 31, U.usu_secuencial
FROM dbo.Usuario U
WHERE U.tipoUsuario = 2
  AND U.usu_estado = 'A'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MENUACCESO A
      WHERE A.mac_idMenu = 31
        AND A.mac_idUser = U.usu_secuencial
  );

COMMIT TRANSACTION;
