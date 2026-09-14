using Microsoft.Data.SqlClient;
using ApiTramites.Services;

namespace ApiTramites.CrmWorker;

internal sealed record TramiteCrm(
    int Sec,
    int IdCliente,
    string NumeroTramite,
    bool TramiteEnLinea,
    string TipoTramite,
    DateTime FechaIngreso,
    string EstadoSri,
    decimal? ValorSolicitado);

internal sealed record CredencialCrm(string Usuario, string Adicional, string Password);

internal sealed class SeguimientoCrmSqlService
{
    private readonly string _connectionString;

    public SeguimientoCrmSqlService(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            TrustServerCertificate = true
        };
        _connectionString = builder.ConnectionString;
    }

    public async Task<List<TramiteCrm>> ObtenerActivosAsync(
        int limite,
        string? numeroTramite = null,
        string? tipoLogFiltro = null,
        int? idCliente = null,
        string? paginaFiltro = null)
    {
        var lista = new List<TramiteCrm>();
        var top = limite > 0 ? $"TOP ({limite})" : string.Empty;
        var sql = $@"
SELECT {top} g.sec,g.idCliente,g.tramiteNum,g.tramiteEnLinea,ISNULL(g.tipoTramite,''),g.fechaIngreso,ISNULL(g.estadoSri,''),g.valorSolicitado
FROM dbo.GTSEGUIMIENTOTRAMITES g
WHERE g.activo=1
  AND g.estadoCrm<>'FINALIZADO'
  AND (@idCliente IS NULL OR g.idCliente=@idCliente)
  AND (@pagina IS NULL OR CHARINDEX(','+CONVERT(VARCHAR(12),g.sec)+',', ','+@pagina+',')>0)
  AND g.tramiteNum IS NOT NULL
  AND LTRIM(RTRIM(g.tramiteNum))<>''
  AND (@numeroTramite IS NULL OR LTRIM(RTRIM(g.tramiteNum))=@numeroTramite)
  AND (
        @tipoLogFiltro IS NULL
        OR EXISTS
        (
            SELECT 1
            FROM dbo.GTSEGUIMIENTOTRAMITESLOG l
            WHERE l.idSeguimiento=g.sec
              AND l.tipo COLLATE DATABASE_DEFAULT=@tipoLogFiltro COLLATE DATABASE_DEFAULT
        )
      )
ORDER BY ISNULL(g.ultimaRevision,'19000101'),g.sec;";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@numeroTramite", string.IsNullOrWhiteSpace(numeroTramite) ? DBNull.Value : numeroTramite.Trim());
        cmd.Parameters.AddWithValue("@tipoLogFiltro", string.IsNullOrWhiteSpace(tipoLogFiltro) ? DBNull.Value : tipoLogFiltro.Trim());
        cmd.Parameters.Add("@idCliente", System.Data.SqlDbType.Int).Value = (object?)idCliente ?? DBNull.Value;
        cmd.Parameters.Add("@pagina", System.Data.SqlDbType.VarChar, 240).Value = string.IsNullOrEmpty(paginaFiltro) ? DBNull.Value : paginaFiltro;
        await cn.OpenAsync();
        await using var dr = await cmd.ExecuteReaderAsync();
        while (await dr.ReadAsync())
        {
            lista.Add(new TramiteCrm(
                dr.GetInt32(0),
                dr.GetInt32(1),
                dr.GetString(2).Trim(),
                !dr.IsDBNull(3) && dr.GetBoolean(3),
                dr.IsDBNull(4) ? string.Empty : dr.GetString(4).Trim(),
                dr.GetDateTime(5),
                dr.IsDBNull(6) ? string.Empty : dr.GetString(6).Trim(),
                dr.IsDBNull(7) ? null : dr.GetDecimal(7)));
        }
        return lista;
    }

    public async Task PrepararRevisionAsync(int sec)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET ultimoError=NULL,
    intentosFallidos=0,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'REVISION_INICIO','Se inició una nueva revisión directa desde Seguimiento de Trámites.');";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task ActualizarEstadoSriAsync(int sec, string nuevoEstado, string estadoAnterior)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET estadoSri=@nuevo,
    estadoCrm=CASE WHEN UPPER(LTRIM(RTRIM(@nuevo)))='NOTIFICADO' AND estadoCrm='EN_SEGUIMIENTO' THEN 'NOTIFICADO' ELSE estadoCrm END,
    ultimaRevision=GETDATE(),
    ultimoError=NULL,
    intentosFallidos=0,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;

IF ISNULL(@anterior,'')<>ISNULL(@nuevo,'')
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje)
VALUES(@sec,'ESTADO',NULLIF(@anterior,''),@nuevo,'Estado SRI actualizado mediante consulta pública.');";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@nuevo", nuevoEstado);
        cmd.Parameters.AddWithValue("@anterior", estadoAnterior ?? string.Empty);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<CredencialCrm?> ObtenerCredencialAsync(int idCliente)
    {
        const string sql = @"
SELECT TOP 1 NombreUsuario,adicional,Password
FROM dbo.CLIENTEPASSWORD
WHERE idCliente=@idCliente
  AND (UPPER(ISNULL(Institucion,'')) LIKE '%SRI%' OR UPPER(ISNULL(Institucion,'')) LIKE '%RENTAS%')
ORDER BY CASE WHEN UPPER(ISNULL(Institucion,'')) LIKE '%SRI%' THEN 0 ELSE 1 END,sec DESC;";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@idCliente", idCliente);
        await cn.OpenAsync();
        await using var dr = await cmd.ExecuteReaderAsync();
        if (!await dr.ReadAsync()) return null;

        var usuario = dr.IsDBNull(0) ? string.Empty : dr.GetString(0).Trim();
        var adicional = dr.IsDBNull(1) ? string.Empty : dr.GetString(1).Trim();
        var password = dr.IsDBNull(2) ? string.Empty : dr.GetString(2);
        return string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password)
            ? null
            : new CredencialCrm(usuario, adicional, password);
    }

    public async Task GuardarResultadoNormalAsync(
        TramiteCrm tramite,
        string? nroProvidencia,
        string? pdfProvidencia,
        string? nroContestacion,
        string? pdfContestacion,
        DateTime? fechaContestacion,
        string mensaje,
        decimal? valorAprobado = null)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroProvidencia=COALESCE(@nroProvidencia,nroProvidencia),
    pdfProvidencia=COALESCE(@pdfProvidencia,pdfProvidencia),
    nroContestacion=COALESCE(@nroContestacion,nroContestacion),
    pdfContestacion=COALESCE(@pdfContestacion,pdfContestacion),
    fechaContestacion=COALESCE(@fechaContestacion,fechaContestacion),
    valorAprobado=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN @valorAprobado ELSE COALESCE(@valorAprobado,valorAprobado) END,
    valorAprobadoIntereses=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorAprobadoIntereses END,
    valorDeudaCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDeudaCompensada END,
    valorDevolucionCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDevolucionCompensada END,
    pdfResolucionCompensacion=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE pdfResolucionCompensacion END,
    estadoCrm=CASE
      WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION'
      WHEN COALESCE(@nroProvidencia,nroProvidencia) IS NOT NULL OR COALESCE(@pdfProvidencia,pdfProvidencia) IS NOT NULL THEN 'PROVIDENCIA'
      ELSE estadoCrm END,
    ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'DOCUMENTOS',@mensaje);";
        await EjecutarResultadoAsync(sql, tramite.Sec, nroProvidencia, pdfProvidencia, nroContestacion, pdfContestacion, fechaContestacion, mensaje, valorAprobado);
    }

    public async Task GuardarProvidenciaAsync(int sec, string numero, string? pdf)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroProvidencia=@numero,pdfProvidencia=@pdf,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'PROVIDENCIA_LINEA',@mensaje);", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@numero", numero);
        AddNullable(cmd, "@pdf", pdf);
        cmd.Parameters.AddWithValue("@mensaje", "Providencia validada por el trámite titular del PDF: " + numero);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task GuardarResultadoEnLineaAsync(
        TramiteCrm tramite,
        string? nroContestacion,
        string? pdfContestacion,
        DateTime? fechaContestacion,
        string mensaje,
        decimal? valorAprobado = null)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroContestacion=COALESCE(@nroContestacion,nroContestacion),
    pdfContestacion=COALESCE(@pdfContestacion,pdfContestacion),
    fechaContestacion=COALESCE(@fechaContestacion,fechaContestacion),
    valorAprobado=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN @valorAprobado ELSE COALESCE(@valorAprobado,valorAprobado) END,
    valorAprobadoIntereses=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorAprobadoIntereses END,
    valorDeudaCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDeudaCompensada END,
    valorDevolucionCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDevolucionCompensada END,
    pdfResolucionCompensacion=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE pdfResolucionCompensacion END,
    estadoCrm=CASE WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION' ELSE estadoCrm END,
    ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'DOCUMENTOS_LINEA',@mensaje);";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", tramite.Sec);
        AddNullable(cmd, "@nroContestacion", nroContestacion);
        AddNullable(cmd, "@pdfContestacion", pdfContestacion);
        AddNullable(cmd, "@fechaContestacion", fechaContestacion);
        var importe = cmd.Parameters.Add("@valorAprobado", System.Data.SqlDbType.Decimal);
        importe.Precision = 18;
        importe.Scale = 2;
        importe.Value = (object?)valorAprobado ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@mensaje", mensaje);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task MarcarSinDocumentoAsync(int sec, string mensaje, string tipo)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,@tipo,@mensaje);";
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@tipo", tipo);
        cmd.Parameters.AddWithValue("@mensaje", mensaje);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<(string? Resolucion, DateTime? Fecha, decimal? Aprobado)?> ObtenerDatosInteresesAsync(int sec)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("SELECT nroContestacion,fechaContestacion,valorAprobado FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        await cn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return (reader.IsDBNull(0) ? null : reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetDateTime(1),
            reader.IsDBNull(2) ? null : reader.GetDecimal(2));
    }

    public async Task<string> GuardarInteresesAsync(int sec, ResultadoValorConIntereses resultado)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(@"
IF @fuente='ESTADO_CUENTA' AND EXISTS (
    SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES otro
    INNER JOIN dbo.GTSEGUIMIENTOTRAMITES actual ON actual.sec=@sec AND actual.idCliente=otro.idCliente
    WHERE otro.sec<>@sec AND otro.fechaContestacion<=@fechaEmision
      AND otro.fechaContestacion>=DATEADD(day,-30,@fechaEmision)
      AND otro.valorAprobado>0
      AND ABS(otro.valorAprobado-@valor)<=CASE WHEN otro.valorAprobado*0.01<5 THEN 5
          WHEN otro.valorAprobado*0.01>25 THEN 25 ELSE otro.valorAprobado*0.01 END)
BEGIN
    SET @valor=NULL;
    SET @tipo='INTERESES_PENDIENTE';
    SET @mensaje='La emisión del estado de cuenta también coincide con otro trámite del cliente; se requiere revisión.';
END;
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET valorAprobadoIntereses=COALESCE(@valor,valorAprobadoIntereses),
    valorDeudaCompensada=CASE WHEN @fuente='RESOLUCION_COMPENSACION' THEN @deudaCompensada ELSE valorDeudaCompensada END,
    valorDevolucionCompensada=CASE WHEN @fuente='RESOLUCION_COMPENSACION' THEN @devolucionCompensada ELSE valorDevolucionCompensada END,
    pdfResolucionCompensacion=CASE WHEN @fuente='RESOLUCION_COMPENSACION'
        THEN COALESCE(@pdfCompensacion,pdfResolucionCompensacion) ELSE pdfResolucionCompensacion END,
    ultimoError=CASE WHEN @valor IS NULL THEN @mensaje ELSE ultimoError END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@sec,@tipo,@mensaje);
SELECT @mensaje;", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@fuente", resultado.Emision?.Fuente ?? "");
        cmd.Parameters.Add("@fechaEmision", System.Data.SqlDbType.DateTime).Value = (object?)resultado.Emision?.Fecha ?? DBNull.Value;
        var valor = cmd.Parameters.Add("@valor", System.Data.SqlDbType.Decimal);
        valor.Precision = 18;
        valor.Scale = 2;
        valor.Value = (object?)resultado.Emision?.Valor ?? DBNull.Value;
        var deuda = cmd.Parameters.Add("@deudaCompensada", System.Data.SqlDbType.Decimal);
        deuda.Precision = 18;
        deuda.Scale = 2;
        deuda.Value = (object?)resultado.ValorDeudaCompensada ?? DBNull.Value;
        var devolucion = cmd.Parameters.Add("@devolucionCompensada", System.Data.SqlDbType.Decimal);
        devolucion.Precision = 18;
        devolucion.Scale = 2;
        devolucion.Value = (object?)resultado.ValorDevolucionCompensada ?? DBNull.Value;
        AddNullable(cmd, "@pdfCompensacion", resultado.RutaPdfCompensacion);
        cmd.Parameters.Add("@mensaje", System.Data.SqlDbType.NVarChar, 1400).Value = resultado.Mensaje.Length > 1400 ? resultado.Mensaje[..1400] : resultado.Mensaje;
        cmd.Parameters.Add("@tipo", System.Data.SqlDbType.NVarChar, 40).Value = resultado.Emision is null ? "INTERESES_PENDIENTE" : "INTERESES";
        await cn.OpenAsync();
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task RegistrarErrorAsync(int sec, string tipo, string mensaje)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET ultimaRevision=GETDATE(),ultimoError=@mensaje,intentosFallidos=ISNULL(intentosFallidos,0)+1,fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,@tipo,@mensaje);";
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@tipo", tipo);
        cmd.Parameters.AddWithValue("@mensaje", mensaje.Length > 1400 ? mensaje[..1400] : mensaje);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task EjecutarResultadoAsync(string sql, int sec, string? nroProvidencia, string? pdfProvidencia,
        string? nroContestacion, string? pdfContestacion, DateTime? fechaContestacion, string mensaje, decimal? valorAprobado)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        AddNullable(cmd, "@nroProvidencia", nroProvidencia);
        AddNullable(cmd, "@pdfProvidencia", pdfProvidencia);
        AddNullable(cmd, "@nroContestacion", nroContestacion);
        AddNullable(cmd, "@pdfContestacion", pdfContestacion);
        AddNullable(cmd, "@fechaContestacion", fechaContestacion);
        var importe = cmd.Parameters.Add("@valorAprobado", System.Data.SqlDbType.Decimal);
        importe.Precision = 18;
        importe.Scale = 2;
        importe.Value = (object?)valorAprobado ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@mensaje", mensaje);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
    }

    private static void AddNullable(SqlCommand cmd, string nombre, object? valor) =>
        cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
}
