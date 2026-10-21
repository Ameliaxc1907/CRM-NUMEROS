using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal sealed class EfactOperacionSolicitud
    {
        internal int ClienteId { get; set; }
        internal int? VentaId { get; set; }
        internal int? FacturaId { get; set; }
        internal long IdUsuario { get; set; }
        internal string Proveedor { get; set; }
        internal string Ambiente { get; set; }
        internal string Tipo { get; set; }
        internal string ClaveOperacion { get; set; }
        internal string RequestId { get; set; }
        internal string HuellaSolicitud { get; set; }
    }

    internal sealed class EfactOperacionResultado
    {
        internal string Estado { get; set; }
        internal int? HttpStatus { get; set; }
        internal long? IdUsuario { get; set; }
        internal string PurchaseId { get; set; }
        internal long? IdReporte { get; set; }
        internal long? SolicitudId { get; set; }
        internal long? CodFactura { get; set; }
        internal long? ClienteExternoId { get; set; }
        internal string NumeroComprobante { get; set; }
        internal string EstadoPago { get; set; }
        internal string EstadoBackOffice { get; set; }
        internal string EstadoFirma { get; set; }
        internal string EstadoSRI { get; set; }
        internal string EstadoExterno { get; set; }
        internal bool? Aprobada { get; set; }
        internal bool? SaldoAplicado { get; set; }
        internal bool? FacturaAutorizada { get; set; }
        internal bool? PagoAprobado { get; set; }
        internal string Mensaje { get; set; }
        internal string EvidenciaDataUrl { get; set; }
        internal string EvidenciaRuta { get; set; }
        // Un checkout puede contener un token: estas URL no se persisten ni se registran.
        internal string PaymentUrl { get; set; }
        internal string CheckoutUrl { get; set; }
    }

    internal sealed class EfactOperacionPersistida
    {
        internal EfactOperacionSolicitud Solicitud { get; set; }
        internal EfactOperacionResultado Resultado { get; set; }
        internal DateTime? UltimaConsultaUtc { get; set; }
    }

    internal interface IEfactOperacionRepositorio
    {
        bool Disponible { get; }
        EfactOperacionPersistida Consultar(EfactOperacionSolicitud solicitud);
        bool IntentarIniciar(EfactOperacionSolicitud solicitud);
        void Completar(EfactOperacionSolicitud solicitud, EfactOperacionResultado resultado);
    }

    internal static class EfactOperacionValidacion
    {
        internal static void Solicitud(EfactOperacionSolicitud value)
        {
            if (value == null || value.ClienteId <= 0 || value.IdUsuario <= 0
                || (value.VentaId.HasValue && value.VentaId <= 0) || (value.FacturaId.HasValue && value.FacturaId <= 0))
                throw new InvalidOperationException("La operación Efact no tiene una identidad local válida.");
            Texto(value.Proveedor, 32); Texto(value.Ambiente, 128); Texto(value.Tipo, 32);
            Texto(value.ClaveOperacion, 128); Texto(value.RequestId, 64); Texto(value.HuellaSolicitud, 64);
            if (value.Proveedor != "Efact" || !new[] { "RECARGA_DOCUMENTOS", "EMISION_FACTURA", "FIRMA_SOLICITUD", "FIRMA_PAGO" }.Contains(value.Tipo)
                || value.HuellaSolicitud.Length != 64 || value.HuellaSolicitud.Any(c => !Uri.IsHexDigit(c)))
                throw new InvalidOperationException("Proveedor, operación o huella Efact no válidos.");
            if ((value.Tipo == "RECARGA_DOCUMENTOS" && (!value.VentaId.HasValue
                    || value.ClaveOperacion != value.VentaId.Value.ToString(CultureInfo.InvariantCulture)))
                || (value.Tipo == "EMISION_FACTURA" && (!value.VentaId.HasValue || !value.FacturaId.HasValue
                    || value.ClaveOperacion != value.FacturaId.Value.ToString(CultureInfo.InvariantCulture))))
                throw new InvalidOperationException("La clave estable de la operación debe corresponder a su venta o factura local.");
            long firma;
            if (value.Tipo == "FIRMA_PAGO" && (!long.TryParse(value.ClaveOperacion, NumberStyles.None, CultureInfo.InvariantCulture, out firma)
                || firma <= 0 || value.ClaveOperacion != firma.ToString(CultureInfo.InvariantCulture)))
                throw new InvalidOperationException("La clave estable del pago debe corresponder a la solicitud de firma.");
        }

        internal static void MismaSolicitud(EfactOperacionSolicitud expected, EfactOperacionSolicitud saved)
        {
            if (saved == null || expected.ClienteId != saved.ClienteId || expected.IdUsuario != saved.IdUsuario
                || expected.VentaId != saved.VentaId || expected.FacturaId != saved.FacturaId
                || expected.Proveedor != saved.Proveedor || expected.Ambiente != saved.Ambiente || expected.Tipo != saved.Tipo
                || expected.ClaveOperacion != saved.ClaveOperacion || expected.RequestId != saved.RequestId
                || !string.Equals(expected.HuellaSolicitud, saved.HuellaSolicitud, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La operación ya existe con una identidad, referencia o contenido diferente; no se reenviará.");
        }

        internal static EfactOperacionSolicitud Copiar(EfactOperacionSolicitud value)
        {
            if (value == null) return null;
            return new EfactOperacionSolicitud { ClienteId = value.ClienteId, VentaId = value.VentaId, FacturaId = value.FacturaId,
                IdUsuario = value.IdUsuario, Proveedor = value.Proveedor, Ambiente = value.Ambiente, Tipo = value.Tipo,
                ClaveOperacion = value.ClaveOperacion, RequestId = value.RequestId, HuellaSolicitud = value.HuellaSolicitud };
        }

        internal static void Resultado(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            if (result == null || !new[] { "CONFIRMADA", "PENDIENTE", "RECHAZADA", "RESULTADO_DESCONOCIDO" }.Contains(result.Estado)
                || (result.IdUsuario.HasValue && result.IdUsuario != request.IdUsuario)
                || new[] { result.IdUsuario, result.IdReporte, result.SolicitudId, result.CodFactura, result.ClienteExternoId }.Any(id => id.HasValue && id <= 0)
                || (result.HttpStatus.HasValue && (result.HttpStatus < 100 || result.HttpStatus > 599)))
                throw new InvalidOperationException("La respuesta Efact no corresponde a una operación verificable.");
            if ((result.Estado == "CONFIRMADA" || result.Estado == "PENDIENTE")
                && ((request.Tipo == "RECARGA_DOCUMENTOS" && string.IsNullOrWhiteSpace(result.PurchaseId))
                    || ((request.Tipo == "FIRMA_SOLICITUD" || request.Tipo == "FIRMA_PAGO") && !result.SolicitudId.HasValue)
                    || (request.Tipo == "EMISION_FACTURA" && !result.CodFactura.HasValue)))
                throw new InvalidOperationException("La respuesta no contiene el identificador de la operación externa.");
            if (request.Tipo == "FIRMA_PAGO" && result.SolicitudId.HasValue
                && request.ClaveOperacion != result.SolicitudId.Value.ToString(CultureInfo.InvariantCulture))
                throw new InvalidOperationException("El resultado de pago pertenece a otra solicitud de firma.");
            Opcional(result.PurchaseId, 128); Opcional(result.NumeroComprobante, 32);
            foreach (string state in new[] { result.EstadoPago, result.EstadoBackOffice, result.EstadoFirma, result.EstadoSRI, result.EstadoExterno }) Opcional(state, 64);
        }

        internal static void Texto(string value, int max)
        {
            if (string.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > max || value.Any(char.IsControl))
                throw new InvalidOperationException("Una clave de la operación Efact es inválida.");
        }
        private static void Opcional(string value, int max) { if (value != null) Texto(value, max); }

        internal static void Seguimiento(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            Solicitud(request);
            if (result == null) throw new ArgumentNullException("result");
            Resultado(request, new EfactOperacionResultado {
                Estado = "PENDIENTE", IdUsuario = result.IdUsuario, PurchaseId = result.PurchaseId, IdReporte = result.IdReporte,
                SolicitudId = result.SolicitudId, CodFactura = result.CodFactura, ClienteExternoId = result.ClienteExternoId,
                EstadoPago = result.EstadoPago, EstadoBackOffice = result.EstadoBackOffice, EstadoFirma = result.EstadoFirma,
                EstadoSRI = result.EstadoSRI, EstadoExterno = result.EstadoExterno, HttpStatus = result.HttpStatus });
            if (new[] { result.EstadoPago, result.EstadoBackOffice, result.EstadoFirma, result.EstadoSRI, result.EstadoExterno }.All(s => s == null)
                && !result.Aprobada.HasValue && !result.SaldoAplicado.HasValue && !result.FacturaAutorizada.HasValue && !result.PagoAprobado.HasValue)
                throw new InvalidOperationException("La consulta no contiene estados verificables para conservar.");
        }

        internal static string Huella(JObject body)
        {
            if (body == null) throw new ArgumentNullException("body");
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(Canonico(body).ToString(Formatting.None)))
                    .Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }
        private static JToken Canonico(JToken token)
        {
            var obj = token as JObject;
            if (obj != null) return new JObject(obj.Properties().OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => new JProperty(p.Name, Canonico(p.Value))));
            var array = token as JArray;
            return array == null ? token.DeepClone() : new JArray(array.Select(Canonico));
        }
    }

    internal sealed class EfactOperacionCoordinador
    {
        private readonly IEfactOperacionRepositorio repositorio;
        internal EfactOperacionCoordinador(IEfactOperacionRepositorio repositorio) { this.repositorio = repositorio; }

        internal EfactOperacionResultado ConsultarExistente(EfactOperacionSolicitud solicitud)
        {
            try
            {
                EfactOperacionValidacion.Solicitud(solicitud);
                if (repositorio == null || !repositorio.Disponible) return Detener("RECHAZADA", "Falta instalar o verificar la persistencia de operaciones Efact. No se envió la solicitud.");
                var saved = repositorio.Consultar(solicitud);
                if (saved == null) return null;
                EfactOperacionValidacion.MismaSolicitud(solicitud, saved.Solicitud);
                return saved.Resultado ?? Detener("RESULTADO_DESCONOCIDO", "Existe una reserva sin resultado verificable. No se repetirá el envío.");
            }
            catch (InvalidOperationException) { return Detener("RECHAZADA", "No se pudo verificar la identidad o el contenido de la operación existente; no se enviará."); }
            catch (Exception) { return Detener("RESULTADO_DESCONOCIDO", "No se pudo consultar la persistencia Efact. No se enviará la operación."); }
        }

        internal async Task<EfactOperacionResultado> EjecutarAsync(EfactOperacionSolicitud solicitud,
            Func<Task<EfactApiRespuesta>> enviar, Func<EfactApiRespuesta, EfactOperacionResultado> interpretar)
        {
            solicitud = EfactOperacionValidacion.Copiar(solicitud);
            EfactOperacionResultado existing = ConsultarExistente(solicitud);
            if (existing != null) return existing;
            if (enviar == null || interpretar == null) return Detener("RECHAZADA", "La operación Efact no dispone de un transporte autorizado.");
            try
            {
                if (!repositorio.IntentarIniciar(solicitud))
                    return ConsultarExistente(solicitud) ?? Detener("RESULTADO_DESCONOCIDO", "Otra solicitud reservó la operación. No se repetirá el envío.");
            }
            catch (Exception) { return Detener("RESULTADO_DESCONOCIDO", "No se pudo reservar la operación Efact de forma durable. No se envió la solicitud."); }

            EfactOperacionResultado result;
            try
            {
                EfactApiRespuesta response = await enviar().ConfigureAwait(false);
                result = response == null || response.ResultadoDesconocido
                    ? Detener("RESULTADO_DESCONOCIDO", "Resultado externo desconocido. No repetir la operación sin reconciliación.") : interpretar(response);
                EfactOperacionValidacion.Resultado(solicitud, result);
            }
            catch (Exception) { result = Detener("RESULTADO_DESCONOCIDO", "No se pudo verificar el resultado externo. No repetir la operación sin reconciliación."); }
            try { repositorio.Completar(solicitud, result); }
            catch (Exception) { return Detener("RESULTADO_DESCONOCIDO", "No se pudo conservar el resultado externo. La reserva permanece bloqueada; no repetir el envío."); }
            return result;
        }

        private static EfactOperacionResultado Detener(string state, string message) { return new EfactOperacionResultado { Estado = state, Mensaje = message }; }
    }

    internal sealed class EfactOperacionRepositorio : IEfactOperacionRepositorio
    {
        private readonly string connection;
        private readonly int? userId;
        private bool? disponible;
        internal EfactOperacionRepositorio(string connection, int? userId = null)
        {
            if (string.IsNullOrWhiteSpace(connection)) throw new ArgumentException("Se requiere la conexión del CRM.");
            this.connection = connection; this.userId = userId;
        }

        public bool Disponible
        {
            get
            {
                if (disponible.HasValue) return disponible.Value;
                try
                {
                    using (var sql = Open())
                    using (var command = new SqlCommand(@"
SELECT CASE WHEN OBJECT_ID(N'dbo.EfactOperacion',N'U') IS NOT NULL
 AND (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion'))=33
 AND NOT EXISTS(SELECT 1 FROM(VALUES
  (N'ClienteId',N'int',4,0),(N'Proveedor',N'nvarchar',64,0),(N'Ambiente',N'nvarchar',256,0),
  (N'Tipo',N'varchar',32,0),(N'ClaveOperacion',N'nvarchar',256,0),(N'RequestId',N'nvarchar',128,0),
  (N'HuellaSolicitud',N'varchar',64,0),(N'IdUsuarioExterno',N'bigint',8,0),
  (N'VentaId',N'int',4,1),(N'FacturaId',N'int',4,1),(N'Estado',N'varchar',24,0),
  (N'PurchaseId',N'nvarchar',256,1),(N'IdReporte',N'bigint',8,1),(N'SolicitudId',N'bigint',8,1),
  (N'CodFactura',N'bigint',8,1),(N'ClienteExternoId',N'bigint',8,1),(N'NumeroComprobante',N'nvarchar',64,1),
  (N'EstadoPago',N'nvarchar',128,1),(N'EstadoBackOffice',N'nvarchar',128,1),
  (N'EstadoFirma',N'nvarchar',128,1),(N'EstadoSRI',N'nvarchar',128,1),(N'EstadoExterno',N'nvarchar',128,1),
  (N'Aprobada',N'bit',1,1),(N'SaldoAplicado',N'bit',1,1),(N'FacturaAutorizada',N'bit',1,1),(N'PagoAprobado',N'bit',1,1),
  (N'HttpStatus',N'int',4,1),(N'Mensaje',N'nvarchar',1000,0),
  (N'CreadoUtc',N'datetime2',7,0),(N'ActualizadoUtc',N'datetime2',7,0),(N'UltimaConsultaUtc',N'datetime2',7,1),(N'UsuarioId',N'int',4,1),(N'Version',N'timestamp',8,0)) E(Nombre,Tipo,Longitud,Nulo)
  LEFT JOIN sys.columns C ON C.object_id=OBJECT_ID(N'dbo.EfactOperacion') AND C.name=E.Nombre
  WHERE C.column_id IS NULL OR TYPE_NAME(C.user_type_id)<>E.Tipo OR C.max_length<>E.Longitud OR C.is_nullable<>E.Nulo
   OR C.is_computed=1 OR(E.Tipo=N'datetime2' AND C.scale<>3))
 AND EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion') AND name=N'PK_EfactOperacion' AND is_primary_key=1 AND is_unique=1 AND is_disabled=0)
 AND EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion') AND name=N'UX_EfactOperacion_RequestIdLocal' AND is_unique=1 AND is_disabled=0)
 AND NOT EXISTS(SELECT 1 FROM(VALUES
  (N'PK_EfactOperacion',1,N'ClienteId'),(N'PK_EfactOperacion',2,N'Proveedor'),(N'PK_EfactOperacion',3,N'Ambiente'),(N'PK_EfactOperacion',4,N'Tipo'),(N'PK_EfactOperacion',5,N'ClaveOperacion'),
  (N'UX_EfactOperacion_RequestIdLocal',1,N'ClienteId'),(N'UX_EfactOperacion_RequestIdLocal',2,N'Proveedor'),(N'UX_EfactOperacion_RequestIdLocal',3,N'Ambiente'),(N'UX_EfactOperacion_RequestIdLocal',4,N'Tipo'),(N'UX_EfactOperacion_RequestIdLocal',5,N'RequestId')) E(Indice,Orden,Columna)
  LEFT JOIN sys.indexes I ON I.object_id=OBJECT_ID(N'dbo.EfactOperacion') AND I.name=E.Indice
  LEFT JOIN sys.index_columns IC ON IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=E.Orden
  LEFT JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
  WHERE C.name IS NULL OR C.name<>E.Columna OR I.has_filter=1
   OR(SELECT COUNT(*) FROM sys.index_columns K WHERE K.object_id=I.object_id AND K.index_id=I.index_id)<>5)
 AND NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.EfactOperacion') AND is_unique=1 AND name NOT IN(N'PK_EfactOperacion',N'UX_EfactOperacion_RequestIdLocal'))
 AND EXISTS(SELECT 1 FROM sys.foreign_keys F WHERE F.parent_object_id=OBJECT_ID(N'dbo.EfactOperacion') AND F.name=N'FK_EfactOperacion_Vinculo'
  AND F.referenced_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND F.is_disabled=0 AND F.is_not_trusted=0 AND F.delete_referential_action=0 AND F.update_referential_action=0
  AND(SELECT COUNT(*) FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id)=3
  AND NOT EXISTS(SELECT 1 FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id
   AND(COL_NAME(FC.parent_object_id,FC.parent_column_id)<>COL_NAME(FC.referenced_object_id,FC.referenced_column_id)
    OR COL_NAME(FC.parent_object_id,FC.parent_column_id) NOT IN(N'ClienteId',N'Proveedor',N'Ambiente'))))
 AND (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.EfactOperacion') AND is_disabled=0 AND is_not_trusted=0 AND name IN (N'CK_EfactOperacion_Estado',N'CK_EfactOperacion_Tipo',N'CK_EfactOperacion_Ids',N'CK_EfactOperacion_Http',N'CK_EfactOperacion_Huella'))=5
 THEN 1 ELSE 0 END;", sql))
                    { command.CommandTimeout = 10; disponible = Convert.ToInt32(command.ExecuteScalar()) == 1; }
                }
                catch (SqlException) { disponible = false; }
                return disponible.Value;
            }
        }

        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud request)
        {
            Ready(request);
            using (var sql = Open())
            using (var command = new SqlCommand("SELECT * FROM dbo.EfactOperacion WHERE " + Key, sql))
            {
                Parameters(command, request);
                using (var reader = command.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!reader.Read()) return null;
                    var saved = Read(reader); EfactOperacionValidacion.MismaSolicitud(request, saved.Solicitud); return saved;
                }
            }
        }

        internal IList<EfactOperacionPersistida> ListarPorCliente(int clienteId, string proveedor, string ambiente)
        {
            if (clienteId <= 0) throw new ArgumentOutOfRangeException("clienteId");
            EfactOperacionValidacion.Texto(proveedor, 32); EfactOperacionValidacion.Texto(ambiente, 128);
            if (!Disponible) throw new InvalidOperationException("La persistencia de operaciones Efact no está instalada o es incompatible.");
            var results = new List<EfactOperacionPersistida>();
            using (var sql = Open())
            using (var command = new SqlCommand(@"SELECT TOP(20) * FROM dbo.EfactOperacion
WHERE ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente ORDER BY ActualizadoUtc DESC,Tipo,ClaveOperacion;", sql))
            {
                Add(command, "@cliente", SqlDbType.Int, 0, clienteId); Add(command, "@proveedor", SqlDbType.NVarChar, 32, proveedor); Add(command, "@ambiente", SqlDbType.NVarChar, 128, ambiente);
                using (var reader = command.ExecuteReader()) { while (reader.Read()) results.Add(Read(reader)); }
            }
            return results;
        }

        internal bool PurchaseIdAsignadoAOtraVenta(string purchaseId, int ventaId, string proveedor, string ambiente)
        {
            if (string.IsNullOrWhiteSpace(purchaseId) || ventaId <= 0) throw new ArgumentException("Se requiere la identidad de la compra y la venta.");
            EfactOperacionValidacion.Texto(proveedor, 32); EfactOperacionValidacion.Texto(ambiente, 128);
            if (!Disponible) throw new InvalidOperationException("La persistencia de operaciones Efact no está instalada o es incompatible.");
            using (var sql = Open())
            using (var command = new SqlCommand(@"SELECT CASE WHEN EXISTS(
    SELECT 1 FROM dbo.EfactOperacion
    WHERE Proveedor=@proveedor AND Ambiente=@ambiente AND Tipo='RECARGA_DOCUMENTOS'
      AND PurchaseId=@purchase AND VentaId IS NOT NULL AND VentaId<>@venta
) THEN 1 ELSE 0 END;", sql))
            {
                Add(command, "@proveedor", SqlDbType.NVarChar, 32, proveedor);
                Add(command, "@ambiente", SqlDbType.NVarChar, 128, ambiente);
                Add(command, "@purchase", SqlDbType.NVarChar, 128, purchaseId);
                Add(command, "@venta", SqlDbType.Int, 0, ventaId);
                return Convert.ToInt32(command.ExecuteScalar()) == 1;
            }
        }

        public bool IntentarIniciar(EfactOperacionSolicitud request)
        {
            Ready(request);
            using (var sql = Open())
            using (var transaction = sql.BeginTransaction(IsolationLevel.Serializable))
            using (var command = new SqlCommand(@"
IF NOT EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo V WITH(UPDLOCK,HOLDLOCK)
 INNER JOIN dbo.CLIENTES C WITH(UPDLOCK,HOLDLOCK) ON C.codCliente=V.ClienteId
 WHERE V.ClienteId=@cliente AND V.Proveedor=@proveedor AND V.Ambiente=@ambiente
 AND V.Estado IN ('REGISTRO_CONFIRMADO','USUARIO_EXISTENTE_VERIFICADO') AND V.VerificadoUtc IS NOT NULL
 AND V.IdUsuarioExterno=@idUsuario AND V.IdVendedorExterno>0
 AND LTRIM(RTRIM(C.numeroIdentificacion)) COLLATE Latin1_General_100_BIN2=V.Identificacion COLLATE Latin1_General_100_BIN2)
 THROW 51050,'La operación no tiene un vínculo de identidad confirmado y vigente.',1;
IF @venta IS NOT NULL AND NOT EXISTS(SELECT 1 FROM dbo.GTCLIENTESSERVICIOS WITH(UPDLOCK,HOLDLOCK)
 WHERE sec=@venta AND idCliente=@cliente)
 THROW 51052,'La venta no pertenece al cliente de la operación.',1;
IF @factura IS NOT NULL
BEGIN
 IF OBJECT_ID(N'dbo.FacturacionElectronicaFacturas',N'U') IS NULL
  THROW 51053,'No está instalada la estructura de factura local.',1;
 DECLARE @facturaValida bit=0;
 EXEC sys.sp_executesql N'SELECT @ok=CASE WHEN EXISTS(SELECT 1 FROM dbo.FacturacionElectronicaFacturas F WITH(UPDLOCK,HOLDLOCK)
  INNER JOIN dbo.GTCLIENTESSERVICIOS V WITH(UPDLOCK,HOLDLOCK) ON V.sec=F.VentaId
  WHERE F.IdFactura=@f AND F.VentaId=@v AND V.idCliente=@c) THEN 1 ELSE 0 END;',
  N'@f int,@v int,@c int,@ok bit OUTPUT',@f=@factura,@v=@venta,@c=@cliente,@ok=@facturaValida OUTPUT;
 IF @facturaValida<>1
  THROW 51054,'La factura no pertenece a la venta y cliente de la operación.',1;
END;
IF EXISTS(SELECT 1 FROM dbo.EfactOperacion WITH(UPDLOCK,HOLDLOCK) WHERE " + Key + @") SELECT CAST(0 AS int);
ELSE BEGIN
 IF EXISTS(SELECT 1 FROM dbo.EfactOperacion WITH(UPDLOCK,HOLDLOCK)
  WHERE ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente AND Tipo=@tipo AND RequestId=@requestId)
  THROW 51051,'La referencia ya pertenece a otra operación local.',1;
 INSERT dbo.EfactOperacion(ClienteId,Proveedor,Ambiente,Tipo,ClaveOperacion,RequestId,HuellaSolicitud,
 IdUsuarioExterno,VentaId,FacturaId,Estado,Mensaje,CreadoUtc,ActualizadoUtc,UsuarioId)
 VALUES(@cliente,@proveedor,@ambiente,@tipo,@clave,@requestId,@huella,@idUsuario,@venta,@factura,'ENVIANDO',
 N'Operación reservada. Verificar resultado antes de repetir.',SYSUTCDATETIME(),SYSUTCDATETIME(),@usuario);
 SELECT CAST(1 AS int);
END;", sql, transaction))
            {
                Parameters(command, request); command.Parameters.Add("@usuario", SqlDbType.Int).Value = (object)userId ?? DBNull.Value;
                bool started = Convert.ToInt32(command.ExecuteScalar()) == 1;
                if (started) Cliente360ActividadService.Registrar(sql, transaction, request.ClienteId, userId ?? Cliente360ActividadService.UsuarioActual(),
                    "Efact: operación iniciada", request.Tipo + ". Referencia: " + request.RequestId + ".", true);
                transaction.Commit(); return started;
            }
        }

        public void Completar(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            Ready(request); EfactOperacionValidacion.Resultado(request, result);
            using (var sql = Open())
            using (var command = new SqlCommand(@"
UPDATE dbo.EfactOperacion SET Estado=@estado,PurchaseId=@purchase,IdReporte=@reporte,SolicitudId=@solicitud,CodFactura=@codFactura,ClienteExternoId=@clienteExterno,
 NumeroComprobante=@numero,EstadoPago=@pago,EstadoBackOffice=@backoffice,EstadoFirma=@firma,EstadoSRI=@sri,EstadoExterno=@externo,
 Aprobada=@aprobada,SaldoAplicado=@saldo,FacturaAutorizada=@autorizada,PagoAprobado=@pagoAprobado,HttpStatus=@http,Mensaje=@mensaje,ActualizadoUtc=SYSUTCDATETIME()
WHERE " + Key + @" AND Estado='ENVIANDO' AND RequestId=@requestId AND HuellaSolicitud=@huella AND IdUsuarioExterno=@idUsuario
 AND EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo V INNER JOIN dbo.CLIENTES C ON C.codCliente=V.ClienteId
 WHERE V.ClienteId=@cliente AND V.Proveedor=@proveedor AND V.Ambiente=@ambiente AND V.IdUsuarioExterno=@idUsuario
 AND V.Estado IN ('REGISTRO_CONFIRMADO','USUARIO_EXISTENTE_VERIFICADO') AND V.VerificadoUtc IS NOT NULL AND V.IdVendedorExterno>0
 AND LTRIM(RTRIM(C.numeroIdentificacion)) COLLATE Latin1_General_100_BIN2=V.Identificacion COLLATE Latin1_General_100_BIN2);", sql))
            {
                Parameters(command, request);
                Add(command, "@estado", SqlDbType.VarChar, 24, result.Estado); Add(command, "@purchase", SqlDbType.NVarChar, 128, result.PurchaseId);
                Add(command, "@reporte", SqlDbType.BigInt, 0, result.IdReporte); Add(command, "@solicitud", SqlDbType.BigInt, 0, result.SolicitudId);
                Add(command, "@codFactura", SqlDbType.BigInt, 0, result.CodFactura); Add(command, "@clienteExterno", SqlDbType.BigInt, 0, result.ClienteExternoId);
                Add(command, "@numero", SqlDbType.NVarChar, 32, result.NumeroComprobante); Add(command, "@pago", SqlDbType.NVarChar, 64, result.EstadoPago);
                Add(command, "@backoffice", SqlDbType.NVarChar, 64, result.EstadoBackOffice); Add(command, "@firma", SqlDbType.NVarChar, 64, result.EstadoFirma);
                Add(command, "@sri", SqlDbType.NVarChar, 64, result.EstadoSRI); Add(command, "@externo", SqlDbType.NVarChar, 64, result.EstadoExterno);
                Add(command, "@aprobada", SqlDbType.Bit, 0, result.Aprobada); Add(command, "@saldo", SqlDbType.Bit, 0, result.SaldoAplicado);
                Add(command, "@autorizada", SqlDbType.Bit, 0, result.FacturaAutorizada); Add(command, "@pagoAprobado", SqlDbType.Bit, 0, result.PagoAprobado);
                Add(command, "@http", SqlDbType.Int, 0, result.HttpStatus);
                Add(command, "@mensaje", SqlDbType.NVarChar, 500, "Resultado de operación Efact: " + result.Estado + ". Consultar su estado antes de repetir.");
                if (command.ExecuteNonQuery() != 1) throw new InvalidOperationException("No se pudo conservar el resultado en la reserva correspondiente.");
                Cliente360ActividadService.Registrar(sql, null, request.ClienteId, userId ?? Cliente360ActividadService.UsuarioActual(),
                    "Efact: resultado de operación", request.Tipo + ". Referencia: " + request.RequestId + ". Estado: " + result.Estado + ".", true);
            }
        }

        internal bool ActualizarSeguimiento(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            EfactOperacionValidacion.Seguimiento(request, result);
            Ready(request);
            using (var sql = Open())
            using (var command = new SqlCommand(@"
UPDATE dbo.EfactOperacion SET EstadoPago=COALESCE(@pago,EstadoPago),EstadoBackOffice=COALESCE(@backoffice,EstadoBackOffice),
 EstadoFirma=COALESCE(@firma,EstadoFirma),EstadoSRI=COALESCE(@sri,EstadoSRI),EstadoExterno=COALESCE(@externo,EstadoExterno),
 Aprobada=COALESCE(@aprobada,Aprobada),SaldoAplicado=COALESCE(@saldo,SaldoAplicado),
 FacturaAutorizada=COALESCE(@autorizada,FacturaAutorizada),PagoAprobado=COALESCE(@pagoAprobado,PagoAprobado),
 UltimaConsultaUtc=SYSUTCDATETIME(),ActualizadoUtc=SYSUTCDATETIME()
WHERE " + Key + @" AND RequestId=@requestId AND HuellaSolicitud=@huella AND IdUsuarioExterno=@idUsuario
 AND(@purchase IS NULL OR PurchaseId=@purchase) AND(@reporte IS NULL OR IdReporte=@reporte)
 AND(@solicitud IS NULL OR SolicitudId=@solicitud) AND(@codFactura IS NULL OR CodFactura=@codFactura)
 AND(@clienteExterno IS NULL OR ClienteExternoId=@clienteExterno)
 AND EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo V INNER JOIN dbo.CLIENTES C ON C.codCliente=V.ClienteId
 WHERE V.ClienteId=@cliente AND V.Proveedor=@proveedor AND V.Ambiente=@ambiente AND V.IdUsuarioExterno=@idUsuario
 AND V.Estado IN('REGISTRO_CONFIRMADO','USUARIO_EXISTENTE_VERIFICADO') AND V.VerificadoUtc IS NOT NULL AND V.IdVendedorExterno>0
 AND LTRIM(RTRIM(C.numeroIdentificacion)) COLLATE Latin1_General_100_BIN2=V.Identificacion COLLATE Latin1_General_100_BIN2);", sql))
            {
                Parameters(command, request);
                Add(command, "@purchase", SqlDbType.NVarChar, 128, result.PurchaseId); Add(command, "@reporte", SqlDbType.BigInt, 0, result.IdReporte);
                Add(command, "@solicitud", SqlDbType.BigInt, 0, result.SolicitudId); Add(command, "@codFactura", SqlDbType.BigInt, 0, result.CodFactura);
                Add(command, "@clienteExterno", SqlDbType.BigInt, 0, result.ClienteExternoId);
                Add(command, "@pago", SqlDbType.NVarChar, 64, result.EstadoPago); Add(command, "@backoffice", SqlDbType.NVarChar, 64, result.EstadoBackOffice);
                Add(command, "@firma", SqlDbType.NVarChar, 64, result.EstadoFirma); Add(command, "@sri", SqlDbType.NVarChar, 64, result.EstadoSRI); Add(command, "@externo", SqlDbType.NVarChar, 64, result.EstadoExterno);
                Add(command, "@aprobada", SqlDbType.Bit, 0, result.Aprobada); Add(command, "@saldo", SqlDbType.Bit, 0, result.SaldoAplicado);
                Add(command, "@autorizada", SqlDbType.Bit, 0, result.FacturaAutorizada); Add(command, "@pagoAprobado", SqlDbType.Bit, 0, result.PagoAprobado);
                bool actualizado = command.ExecuteNonQuery() == 1;
                if (actualizado) Cliente360ActividadService.Registrar(sql, null, request.ClienteId, userId ?? Cliente360ActividadService.UsuarioActual(),
                    "Efact: seguimiento actualizado", request.Tipo + ". Referencia: " + request.RequestId + ". Estado: " + result.Estado
                    + ". SRI: " + result.EstadoSRI + ". Firma: " + result.EstadoFirma + ".", true);
                return actualizado;
            }
        }

        private const string Key = "ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente AND Tipo=@tipo AND ClaveOperacion=@clave";
        private static EfactOperacionPersistida Read(SqlDataReader reader)
        {
            var saved = new EfactOperacionSolicitud { ClienteId = Convert.ToInt32(reader["ClienteId"]), Proveedor = (string)reader["Proveedor"], Ambiente = (string)reader["Ambiente"], Tipo = (string)reader["Tipo"], ClaveOperacion = (string)reader["ClaveOperacion"], RequestId = (string)reader["RequestId"], HuellaSolicitud = (string)reader["HuellaSolicitud"], IdUsuario = Convert.ToInt64(reader["IdUsuarioExterno"]), VentaId = Integer(reader, "VentaId"), FacturaId = Integer(reader, "FacturaId") };
            string state = (string)reader["Estado"];
            return new EfactOperacionPersistida { Solicitud = saved,
                UltimaConsultaUtc = reader["UltimaConsultaUtc"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["UltimaConsultaUtc"]),
                Resultado = new EfactOperacionResultado {
                Estado = state == "ENVIANDO" ? "RESULTADO_DESCONOCIDO" : state, HttpStatus = Integer(reader, "HttpStatus"), IdUsuario = saved.IdUsuario,
                PurchaseId = Text(reader, "PurchaseId"), IdReporte = Long(reader, "IdReporte"), SolicitudId = Long(reader, "SolicitudId"), CodFactura = Long(reader, "CodFactura"), ClienteExternoId = Long(reader, "ClienteExternoId"), NumeroComprobante = Text(reader, "NumeroComprobante"),
                EstadoPago = Text(reader, "EstadoPago"), EstadoBackOffice = Text(reader, "EstadoBackOffice"), EstadoFirma = Text(reader, "EstadoFirma"), EstadoSRI = Text(reader, "EstadoSRI"), EstadoExterno = Text(reader, "EstadoExterno"),
                Aprobada = Bit(reader, "Aprobada"), SaldoAplicado = Bit(reader, "SaldoAplicado"), FacturaAutorizada = Bit(reader, "FacturaAutorizada"), PagoAprobado = Bit(reader, "PagoAprobado"), Mensaje = Text(reader, "Mensaje") } };
        }
        private void Ready(EfactOperacionSolicitud request) { EfactOperacionValidacion.Solicitud(request); if (!Disponible) throw new InvalidOperationException("La persistencia de operaciones Efact no está instalada o es incompatible."); }
        private SqlConnection Open() { var sql = new SqlConnection(connection); try { sql.Open(); return sql; } catch { sql.Dispose(); throw; } }
        private static int? Integer(SqlDataReader r, string name) { return r[name] == DBNull.Value ? (int?)null : Convert.ToInt32(r[name]); }
        private static long? Long(SqlDataReader r, string name) { return r[name] == DBNull.Value ? (long?)null : Convert.ToInt64(r[name]); }
        private static bool? Bit(SqlDataReader r, string name) { return r[name] == DBNull.Value ? (bool?)null : Convert.ToBoolean(r[name]); }
        private static string Text(SqlDataReader r, string name) { return r[name] == DBNull.Value ? null : (string)r[name]; }
        private static void Add(SqlCommand command, string name, SqlDbType type, int size, object value)
        { SqlParameter parameter = size == 0 ? command.Parameters.Add(name, type) : command.Parameters.Add(name, type, size); parameter.Value = value ?? DBNull.Value; }
        private static void Parameters(SqlCommand command, EfactOperacionSolicitud r)
        {
            Add(command, "@cliente", SqlDbType.Int, 0, r.ClienteId); Add(command, "@proveedor", SqlDbType.NVarChar, 32, r.Proveedor);
            Add(command, "@ambiente", SqlDbType.NVarChar, 128, r.Ambiente); Add(command, "@tipo", SqlDbType.VarChar, 32, r.Tipo);
            Add(command, "@clave", SqlDbType.NVarChar, 128, r.ClaveOperacion); Add(command, "@requestId", SqlDbType.NVarChar, 64, r.RequestId);
            Add(command, "@huella", SqlDbType.VarChar, 64, r.HuellaSolicitud.ToLowerInvariant()); Add(command, "@idUsuario", SqlDbType.BigInt, 0, r.IdUsuario);
            Add(command, "@venta", SqlDbType.Int, 0, r.VentaId); Add(command, "@factura", SqlDbType.Int, 0, r.FacturaId);
        }
    }
}
