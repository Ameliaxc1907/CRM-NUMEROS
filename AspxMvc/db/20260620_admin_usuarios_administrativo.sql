IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE usu_userName = 'JCARLOS')
BEGIN
    INSERT INTO dbo.Usuario
    (
        usu_nombre,
        usu_userName,
        usu_usuPassword,
        usu_estado,
        usuario,
        idEmpresa,
        idSucursal,
        idCaja,
        tipoUsuario,
        Apellidos,
        Nombres,
        cobranza
    )
    VALUES
    (
        'JEAN CARLOS',
        'JCARLOS',
        '+Won5TTolleglmyd9BvknQ==',
        'A',
        54,
        1,
        1,
        0,
        15,
        '',
        'JEAN CARLOS',
        0
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE usu_userName = 'SMOYA')
BEGIN
    INSERT INTO dbo.Usuario
    (
        usu_nombre,
        usu_userName,
        usu_usuPassword,
        usu_estado,
        usuario,
        idEmpresa,
        idSucursal,
        idCaja,
        tipoUsuario,
        Apellidos,
        Nombres,
        cobranza
    )
    VALUES
    (
        'SANTIAGO',
        'SMOYA',
        'FvzpjNQ0rVa/mskACzXlRg==',
        'A',
        54,
        1,
        1,
        0,
        3,
        '',
        'SANTIAGO',
        0
    );
END;
GO
