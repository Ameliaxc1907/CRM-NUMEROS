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
internal sealed record ProvidenciaCrm(string Numero, string? Pdf, DateTime? FechaNotificacion, DateTime? FechaLimite = null);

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

    public async Task AplicarRutaReclamoAsync(int seguimientoId)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("dbo.GTResolverRutaReclamo", cn)
        {
            CommandType = System.Data.CommandType.StoredProcedure
        };
        cmd.Parameters.Add("@SeguimientoId", System.Data.SqlDbType.Int).Value = seguimientoId;
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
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
WHERE sec=@sec AND activo=1 AND estadoCrm<>'FINALIZADO';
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
DECLARE @estadoFinal NVARCHAR(100);
SELECT @estadoFinal = CASE
    WHEN UPPER(LTRIM(RTRIM(ISNULL(estadoSri,''))))='CONTESTACION' THEN 'CONTESTACION'
    WHEN UPPER(LTRIM(RTRIM(@nuevo)))='PROVIDENCIA'
      OR UPPER(LTRIM(RTRIM(ISNULL(estadoSri,''))))='PROVIDENCIA' THEN 'PROVIDENCIA'
    WHEN UPPER(LTRIM(RTRIM(@nuevo)))='NOTIFICADO'
      OR UPPER(LTRIM(RTRIM(ISNULL(estadoSri,''))))='NOTIFICADO' THEN 'NOTIFICADO'
    ELSE NULL END
FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec;

UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET estadoSri=@estadoFinal,
    estadoCrm=CASE WHEN UPPER(LTRIM(RTRIM(@nuevo)))='NOTIFICADO' AND estadoCrm='EN_SEGUIMIENTO' THEN 'NOTIFICADO' ELSE estadoCrm END,
    ultimaRevision=GETDATE(),
    ultimoError=NULL,
    intentosFallidos=0,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;

IF ISNULL(@anterior,'')<>ISNULL(@estadoFinal,'')
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje)
VALUES(@sec,'ESTADO',NULLIF(@anterior,''),@estadoFinal,'Estado SRI actualizado mediante consulta pública.');";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@nuevo", nuevoEstado);
        cmd.Parameters.AddWithValue("@anterior", estadoAnterior ?? string.Empty);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        await RegistrarActividad360Async(cn, sec, "Estado SRI actualizado");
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
        decimal? valorAprobado = null,
        DateTime? fechaLimite = null)
    {
        const string sql = @"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroProvidencia=COALESCE(@nroProvidencia,nroProvidencia),
    pdfProvidencia=COALESCE(@pdfProvidencia,pdfProvidencia),
    nroContestacion=COALESCE(@nroContestacion,nroContestacion),
    pdfContestacion=COALESCE(@pdfContestacion,pdfContestacion),
    fechaContestacion=COALESCE(@fechaContestacion,fechaContestacion),
    fechaLimite=CASE WHEN @nroProvidencia IS NOT NULL AND ISNULL(nroProvidencia,'')<>@nroProvidencia
        THEN @fechaLimite ELSE COALESCE(@fechaLimite,fechaLimite) END,
    fechaRespuestaProvidencia=CASE WHEN @nroProvidencia IS NOT NULL AND ISNULL(nroProvidencia,'')<>@nroProvidencia
        THEN NULL ELSE fechaRespuestaProvidencia END,
    valorAprobado=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN @valorAprobado ELSE COALESCE(@valorAprobado,valorAprobado) END,
    valorAprobadoIntereses=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorAprobadoIntereses END,
    fechaEmision=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE fechaEmision END,
    formaPago=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        AND ISNULL(formaPagoManual,0)=0 THEN NULL ELSE formaPago END,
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
    estadoSri=CASE
      WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION'
      WHEN COALESCE(@nroProvidencia,nroProvidencia) IS NOT NULL OR COALESCE(@pdfProvidencia,pdfProvidencia) IS NOT NULL THEN 'PROVIDENCIA'
      ELSE estadoSri END,
    ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE sec=@sec AND activo=1 AND estadoCrm<>'FINALIZADO';
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'DOCUMENTOS',@mensaje);";
        await EjecutarResultadoAsync(sql, tramite.Sec, nroProvidencia, pdfProvidencia, nroContestacion, pdfContestacion, fechaContestacion, mensaje, valorAprobado, fechaLimite);
        if (!string.IsNullOrWhiteSpace(nroProvidencia))
            await GuardarProvidenciaDetalleAsync(tramite.Sec, new ProvidenciaCrm(nroProvidencia, pdfProvidencia, null, fechaLimite));
    }

    public async Task GuardarProvidenciaAsync(int sec, string numero, string? pdf, DateTime? fechaLimite = null)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET fechaLimite=CASE WHEN ISNULL(nroProvidencia,'')<>@numero THEN @fechaLimite ELSE COALESCE(@fechaLimite,fechaLimite) END,
    fechaRespuestaProvidencia=CASE WHEN ISNULL(nroProvidencia,'')<>@numero THEN NULL ELSE fechaRespuestaProvidencia END,
    nroProvidencia=@numero,pdfProvidencia=@pdf,
    estadoSri=CASE WHEN estadoSri='CONTESTACION' THEN estadoSri ELSE 'PROVIDENCIA' END,
    estadoCrm=CASE WHEN estadoCrm='CONTESTACION' THEN estadoCrm ELSE 'PROVIDENCIA' END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'PROVIDENCIA_LINEA',@mensaje);", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@numero", numero);
        AddNullable(cmd, "@pdf", pdf);
        AddNullable(cmd, "@fechaLimite", fechaLimite);
        cmd.Parameters.AddWithValue("@mensaje", "Providencia validada por el trámite titular del PDF: " + numero);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        await RegistrarActividad360Async(cn, sec, "Providencia SRI registrada");
        await GuardarProvidenciaDetalleAsync(sec, new ProvidenciaCrm(numero, pdf, null, fechaLimite));
    }

    public async Task GuardarProvidenciasDetalleAsync(int sec, IEnumerable<ProvidenciaCrm> providencias)
    {
        foreach (var providencia in providencias
            .Where(x => !string.IsNullOrWhiteSpace(x.Numero))
            .GroupBy(x => x.Numero.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(x => x.OrderByDescending(p => p.FechaNotificacion).First()))
        {
            await GuardarProvidenciaDetalleAsync(sec, providencia);
        }
    }

    private async Task GuardarProvidenciaDetalleAsync(int sec, ProvidenciaCrm providencia)
    {
        const string sql = @"
IF OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA',N'U') IS NULL RETURN;
IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA WHERE idSeguimiento=@sec AND numero=@numero)
    UPDATE dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA
       SET pdf=COALESCE(@pdf,pdf),
           fechaNotificacion=COALESCE(@fechaNotificacion,fechaNotificacion),
           fechaLimite=COALESCE(@fechaLimite,fechaLimite),
           origen='WORKER',fechaActualizacion=GETDATE()
     WHERE idSeguimiento=@sec AND numero=@numero;
ELSE
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESPROVIDENCIA
        (idSeguimiento,numero,pdf,fechaNotificacion,fechaLimite,origen)
    VALUES(@sec,@numero,@pdf,@fechaNotificacion,@fechaLimite,'WORKER');";

        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.AddWithValue("@numero", providencia.Numero.Trim());
        AddNullable(cmd, "@pdf", providencia.Pdf);
        AddNullable(cmd, "@fechaNotificacion", providencia.FechaNotificacion);
        AddNullable(cmd, "@fechaLimite", providencia.FechaLimite);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        await RegistrarActividad360Async(cn, sec, "Detalle de providencia SRI registrado", "Providencia: " + providencia.Numero);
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
    fechaEmision=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE fechaEmision END,
    formaPago=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        AND ISNULL(formaPagoManual,0)=0 THEN NULL ELSE formaPago END,
    valorDeudaCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDeudaCompensada END,
    valorDevolucionCompensada=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE valorDevolucionCompensada END,
    pdfResolucionCompensacion=CASE WHEN @nroContestacion IS NOT NULL AND ISNULL(nroContestacion,'')<>@nroContestacion
        THEN NULL ELSE pdfResolucionCompensacion END,
    estadoCrm=CASE WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION' ELSE estadoCrm END,
    estadoSri=CASE WHEN COALESCE(@nroContestacion,nroContestacion) IS NOT NULL OR COALESCE(@pdfContestacion,pdfContestacion) IS NOT NULL THEN 'CONTESTACION' ELSE estadoSri END,
    ultimaRevision=GETDATE(),ultimaRevisionExitosa=GETDATE(),ultimoError=NULL,intentosFallidos=0,fechaActualizacion=GETDATE()
WHERE sec=@sec AND activo=1 AND estadoCrm<>'FINALIZADO';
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
        await RegistrarActividad360Async(cn, tramite.Sec, "Resultado SRI en línea guardado");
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
        await RegistrarActividad360Async(cn, sec, "Revisión SRI sin documento disponible", "Tipo de revisión: " + tipo);
    }

    public async Task<(string? Resolucion, DateTime? Fecha, decimal? Aprobado, bool Validada, string? FormaPago, bool FormaPagoManual)?> ObtenerDatosInteresesAsync(int sec)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("SELECT nroContestacion,fechaContestacion,valorAprobado,ISNULL(resolucionValidada,0),formaPago,ISNULL(formaPagoManual,0) FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        await cn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return (reader.IsDBNull(0) ? null : reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetDateTime(1),
            reader.IsDBNull(2) ? null : reader.GetDecimal(2), reader.GetBoolean(3), reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetBoolean(5));
    }

    public async Task<string> GuardarEndosoAsync(TramiteCrm tramite, string? resolucion, ResultadoEndosoSri resultado)
    {
        // La bitácora conserva la evidencia sin crear liquidaciones ni reemplazar datos manuales.
        const string sql = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS(SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WITH (UPDLOCK,HOLDLOCK)
    WHERE sec=@sec AND tramiteNum=@tramite AND ISNULL(nroContestacion,'')=ISNULL(@resolucion,'')
      AND activo=1 AND estadoCrm<>'FINALIZADO')
    THROW 51043,'El trámite o su resolución cambiaron durante la consulta del endoso. No se guardó la asociación.',1;
IF @codigo IS NOT NULL AND EXISTS(
    SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITESLOG l WITH (UPDLOCK,HOLDLOCK)
    INNER JOIN dbo.GTSEGUIMIENTOTRAMITES g ON g.sec=l.idSeguimiento
    WHERE l.tipo='ENDOSO_SRI' AND l.estadoNuevo=@codigo AND l.idSeguimiento<>@sec AND g.idCliente=@cliente)
BEGIN
    SET @tipo='ENDOSO_PENDIENTE';
    SET @mensaje='Endoso pendiente: el código ya fue relacionado con otro trámite del mismo cliente.';
    SET @codigo=NULL;
END;
IF NOT EXISTS(SELECT 1 FROM (
    SELECT TOP 1 tipo,estadoNuevo,detalleTecnico
    FROM dbo.GTSEGUIMIENTOTRAMITESLOG
    WHERE idSeguimiento=@sec AND tipo IN ('ENDOSO_SRI','ENDOSO_PENDIENTE')
    ORDER BY sec DESC
) ultimo WHERE tipo=@tipo AND ISNULL(estadoNuevo,'')=ISNULL(@codigo,'') AND detalleTecnico=@detalle)
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,estadoAnterior,estadoNuevo,mensaje,detalleTecnico)
    VALUES(@sec,@tipo,@emision,@codigo,@mensaje,@detalle);
COMMIT;
SELECT @mensaje;";
        var endoso = resultado.Endoso;
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", tramite.Sec);
        cmd.Parameters.AddWithValue("@cliente", tramite.IdCliente);
        AddNullable(cmd, "@tramite", tramite.NumeroTramite);
        AddNullable(cmd, "@resolucion", resolucion);
        AddNullable(cmd, "@emision", endoso?.CodigoEmision);
        cmd.Parameters.Add("@codigo", System.Data.SqlDbType.NVarChar, 100).Value = (object?)endoso?.Codigo ?? DBNull.Value;
        cmd.Parameters.Add("@tipo", System.Data.SqlDbType.NVarChar, 40).Value = endoso is null ? "ENDOSO_PENDIENTE" : "ENDOSO_SRI";
        var mensaje = resultado.Mensaje + (endoso is null ? string.Empty : " Beneficiario: " + endoso.Beneficiario + ".");
        cmd.Parameters.Add("@mensaje", System.Data.SqlDbType.NVarChar, 1500).Value = mensaje.Length > 1500 ? mensaje[..1500] : mensaje;
        cmd.Parameters.Add("@detalle", System.Data.SqlDbType.NVarChar, -1).Value = System.Text.Json.JsonSerializer.Serialize(new
        {
            Tramite = tramite.NumeroTramite,
            Resolucion = resolucion,
            Resultado = resultado
        });
        await cn.OpenAsync();
        return (string)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<string> GuardarInteresesAsync(int sec, ResultadoValorConIntereses resultado)
    {
        var mensaje = resultado.TieneImportesCompletos ? resultado.Mensaje
            : "No se pudieron obtener todos los importes de la devolución. Revise manualmente los campos pendientes en el SRI. " + resultado.Mensaje;
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET valorAprobadoIntereses=COALESCE(@valor,valorAprobadoIntereses),
    fechaEmision=CASE WHEN @valor IS NOT NULL THEN COALESCE(@fechaEmision,fechaEmision) ELSE fechaEmision END,
    formaPago=CASE WHEN @valor IS NOT NULL AND ISNULL(formaPagoManual,0)=0
        THEN COALESCE(NULLIF(NULLIF(@formaPago,''),'NO APLICA'),formaPago) ELSE formaPago END,
    valorDeudaCompensada=COALESCE(@deudaCompensada,valorDeudaCompensada),
    valorDevolucionCompensada=COALESCE(@devolucionCompensada,valorDevolucionCompensada),
    pdfResolucionCompensacion=COALESCE(@pdfCompensacion,pdfResolucionCompensacion),
    ultimoError=CASE WHEN @completo=0 THEN @mensaje ELSE ultimoError END,
    fechaActualizacion=GETDATE()
WHERE sec=@sec AND ISNULL(resolucionValidada,0)=0
  AND (@valor IS NULL OR @valor>=ISNULL(valorAprobado,0))
  AND (COALESCE(@valor,valorAprobadoIntereses) IS NULL
       OR COALESCE(@deudaCompensada,valorDeudaCompensada) IS NULL
       OR COALESCE(@devolucionCompensada,valorDevolucionCompensada) IS NULL
       OR COALESCE(@valor,valorAprobadoIntereses)=COALESCE(@deudaCompensada,valorDeudaCompensada)+COALESCE(@devolucionCompensada,valorDevolucionCompensada));
IF @@ROWCOUNT=0 AND EXISTS(SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=@sec AND ISNULL(resolucionValidada,0)=0)
    THROW 51042,'Los importes SRI no concuerdan con los importes actuales del trámite. Se conservaron los datos para revisión.',1;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@sec,@tipo,@mensaje);
SELECT @mensaje;", cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        cmd.Parameters.Add("@completo", System.Data.SqlDbType.Bit).Value = resultado.TieneImportesCompletos;
        var valor = cmd.Parameters.Add("@valor", System.Data.SqlDbType.Decimal);
        valor.Precision = 18;
        valor.Scale = 2;
        valor.Value = (object?)resultado.Emision?.Valor ?? DBNull.Value;
        AddNullable(cmd, "@fechaEmision", resultado.Emision is { } emision && !emision.Fuente.StartsWith("RESOLUCION_", StringComparison.Ordinal)
            ? emision.Fecha : (DateTime?)null);
        AddNullable(cmd, "@formaPago", resultado.Emision?.FormaPago);
        var deuda = cmd.Parameters.Add("@deudaCompensada", System.Data.SqlDbType.Decimal);
        deuda.Precision = 18;
        deuda.Scale = 2;
        deuda.Value = (object?)resultado.ValorDeudaCompensada ?? DBNull.Value;
        var devolucion = cmd.Parameters.Add("@devolucionCompensada", System.Data.SqlDbType.Decimal);
        devolucion.Precision = 18;
        devolucion.Scale = 2;
        devolucion.Value = (object?)resultado.ValorDevolucionCompensada ?? DBNull.Value;
        AddNullable(cmd, "@pdfCompensacion", resultado.RutaPdfCompensacion);
        cmd.Parameters.Add("@mensaje", System.Data.SqlDbType.NVarChar, 1400).Value = mensaje.Length > 1400 ? mensaje[..1400] : mensaje;
        cmd.Parameters.Add("@tipo", System.Data.SqlDbType.NVarChar, 40).Value = !resultado.TieneImportesCompletos
            ? "INTERESES_PENDIENTE" : resultado.Emision!.Fuente.StartsWith("RESOLUCION_", StringComparison.Ordinal) ? "DATOS_RESOLUCION" : "INTERESES";
        await cn.OpenAsync();
        string estado = (string)(await cmd.ExecuteScalarAsync())!;
        await RegistrarActividad360Async(cn, sec, "Cálculo de intereses SRI actualizado", "Resultado: " + estado);
        return estado;
    }

    public Task<string> GuardarAcreditacionSriAsync(TramiteCrm tramite, string resolucion,
        ResultadoAcreditacionSri resultado) => GuardarAcreditacionAsync(tramite, resolucion, resultado,
            "BANCO", "HISTORIAL_ACREDITACION", null);

    public Task<string> GuardarAcreditacionEmisionAsync(TramiteCrm tramite, string resolucion, EmisionSri? emision)
    {
        var resultado = SriAcreditacion.DesdeEmision(tramite.NumeroTramite, resolucion, emision, DateTime.UtcNow.AddHours(-5).Date);
        return GuardarAcreditacionAsync(tramite, resolucion, resultado, "NOTA DE CREDITO", "EMISION_NOTA_CREDITO",
            resultado.Acreditacion is null ? null : emision!.Codigo);
    }

    private async Task<string> GuardarAcreditacionAsync(TramiteCrm tramite, string resolucion,
        ResultadoAcreditacionSri resultado, string formaPago, string fuente, string? codigoEmision)
    {
        var acreditacion = resultado.Acreditacion;
        if (acreditacion is not null && (acreditacion.Tramite != tramite.NumeroTramite
            || !string.Equals(acreditacion.Resolucion, resolucion, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("La acreditación no corresponde al trámite y resolución consultados.");
        var evidencia = System.Text.Json.JsonSerializer.Serialize(new
        {
            Tramite = tramite.NumeroTramite, Resolucion = resolucion, Fuente = fuente,
            CodigoEmision = codigoEmision, Resultado = resultado
        });
        const string sql = @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS(SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WITH(UPDLOCK,HOLDLOCK)
    WHERE sec=@sec AND idCliente=@cliente AND tramiteNum=@tramite AND nroContestacion=@resolucion
      AND formaPago=@formaPago AND activo=1 AND estadoCrm<>'FINALIZADO')
BEGIN
    ROLLBACK;
    THROW 51043,'La acreditacion no corresponde a un tramite activo con esa resolucion y forma de pago.',1;
END;
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET fechaAcreditacionFinal=@fecha,fechaActualizacion=GETDATE()
WHERE sec=@sec AND fechaAcreditacionFinal IS NULL AND @fecha IS NOT NULL;
IF @@ROWCOUNT>0
    INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje,detalleTecnico)
    VALUES(@sec,'ACREDITACION_AUTOMATICA',@mensaje,@detalle);
IF NOT EXISTS(SELECT 1 FROM (
    SELECT TOP 1 tipo,mensaje,detalleTecnico FROM dbo.GTSEGUIMIENTOTRAMITESLOG
    WHERE idSeguimiento=@sec AND tipo IN ('ACREDITACION_SRI','ACREDITACION_PENDIENTE') ORDER BY sec DESC
) ultimo WHERE tipo=@tipo AND mensaje=@mensaje AND ISNULL(detalleTecnico,'')=@detalle)
    INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje,detalleTecnico)
    VALUES(@sec,@tipo,@mensaje,@detalle);
COMMIT;
SELECT @mensaje;";
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", tramite.Sec);
        cmd.Parameters.AddWithValue("@cliente", tramite.IdCliente);
        cmd.Parameters.AddWithValue("@tramite", tramite.NumeroTramite);
        cmd.Parameters.AddWithValue("@resolucion", resolucion);
        cmd.Parameters.AddWithValue("@formaPago", formaPago);
        cmd.Parameters.Add("@fecha", System.Data.SqlDbType.Date).Value = (object?)acreditacion?.Fecha.Date ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@tipo", acreditacion is null ? "ACREDITACION_PENDIENTE" : "ACREDITACION_SRI");
        cmd.Parameters.AddWithValue("@mensaje", resultado.Mensaje);
        cmd.Parameters.AddWithValue("@detalle", evidencia);
        await cn.OpenAsync();
        return Convert.ToString(await cmd.ExecuteScalarAsync()) ?? resultado.Mensaje;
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
        await RegistrarActividad360Async(cn, sec, "Revisión SRI con error", "Tipo de revisión: " + tipo);
    }

    private async Task EjecutarResultadoAsync(string sql, int sec, string? nroProvidencia, string? pdfProvidencia,
        string? nroContestacion, string? pdfContestacion, DateTime? fechaContestacion, string mensaje, decimal? valorAprobado,
        DateTime? fechaLimite)
    {
        await using var cn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.AddWithValue("@sec", sec);
        AddNullable(cmd, "@nroProvidencia", nroProvidencia);
        AddNullable(cmd, "@pdfProvidencia", pdfProvidencia);
        AddNullable(cmd, "@nroContestacion", nroContestacion);
        AddNullable(cmd, "@pdfContestacion", pdfContestacion);
        AddNullable(cmd, "@fechaContestacion", fechaContestacion);
        AddNullable(cmd, "@fechaLimite", fechaLimite);
        var importe = cmd.Parameters.Add("@valorAprobado", System.Data.SqlDbType.Decimal);
        importe.Precision = 18;
        importe.Scale = 2;
        importe.Value = (object?)valorAprobado ?? DBNull.Value;
        cmd.Parameters.AddWithValue("@mensaje", mensaje);
        await cn.OpenAsync();
        await cmd.ExecuteNonQueryAsync();
        await RegistrarActividad360Async(cn, sec, "Resultado del trámite SRI guardado");
    }

    private static async Task RegistrarActividad360Async(SqlConnection conexion, int seguimiento, string accion, string detalle = "")
    {
        try
        {
            const string sql = @"
IF OBJECT_ID('dbo.Xperticia360Atencion','U') IS NOT NULL
BEGIN
    INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario)
    SELECT S.idCliente,0,GETDATE(),N'Actividad automática','RESUELTO',A.Comentario
    FROM dbo.GTSEGUIMIENTOTRAMITES S
    CROSS APPLY(SELECT LEFT(CONCAT(N'Acción automática: ',@accion,N'. Seguimiento #',S.sec,
        N'. Estado SRI: ',ISNULL(S.estadoSri,N'pendiente'),N'. Estado de gestión: ',ISNULL(S.estadoCrm,N'pendiente'),
        N'. Providencia: ',ISNULL(S.nroProvidencia,N''),N'. Contestación: ',ISNULL(S.nroContestacion,N''),
        N'. Valor aprobado: ',S.valorAprobado,N'. Valor con intereses: ',S.valorAprobadoIntereses,N'. ',@detalle),2000) AS Comentario) A
    WHERE S.sec=@seguimiento AND S.idCliente>0
        AND NOT EXISTS(SELECT 1 FROM dbo.Xperticia360Atencion H WITH(UPDLOCK,HOLDLOCK)
            WHERE H.ClienteId=S.idCliente AND H.TipoAtencion=N'Actividad automática' AND H.Comentario=A.Comentario);
END;";
            await using var cmd = new SqlCommand(sql, conexion);
            cmd.Parameters.AddWithValue("@seguimiento", seguimiento);
            cmd.Parameters.AddWithValue("@accion", accion);
            cmd.Parameters.AddWithValue("@detalle", detalle);
            await cmd.ExecuteNonQueryAsync();
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine($"Cliente 360: no se pudo registrar el seguimiento #{seguimiento} (SQL {ex.Number}).");
        }
    }

    private static void AddNullable(SqlCommand cmd, string nombre, object? valor) =>
        cmd.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
}
