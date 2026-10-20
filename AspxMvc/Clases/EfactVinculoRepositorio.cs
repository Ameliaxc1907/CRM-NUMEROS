using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

namespace AspxMvc.Clases
{
    internal interface IEfactVinculoRepositorio
    {
        bool Disponible { get; }
        EfactVinculo Consultar(int clienteId, string proveedor, string ambiente);
        bool IntentarIniciar(int clienteId, string proveedor, string ambiente, string tipoDocumento,
            string identificacion, string referencia);
        void Completar(int clienteId, string proveedor, string ambiente, string referencia,
            EfactRegistroResultado resultado);
    }

    internal sealed class EfactVinculo
    {
        internal int ClienteId { get; set; }
        internal string Proveedor { get; set; }
        internal string Ambiente { get; set; }
        internal string TipoDocumento { get; set; }
        internal string Identificacion { get; set; }
        internal string Referencia { get; set; }
        internal long? IdUsuario { get; set; }
        internal long? IdVendedor { get; set; }
        internal string Estado { get; set; }
        internal string Mensaje { get; set; }
    }

    internal sealed class EfactVinculoRepositorio : IEfactVinculoRepositorio
    {
        private readonly string cadenaConexion;
        private readonly int? usuarioId;
        private bool? disponible;

        internal EfactVinculoRepositorio(string cadenaConexion, int? usuarioId = null)
        {
            if (string.IsNullOrWhiteSpace(cadenaConexion))
                throw new ArgumentException("Se requiere la conexión existente del CRM.", "cadenaConexion");
            this.cadenaConexion = cadenaConexion;
            this.usuarioId = usuarioId;
        }

        public bool Disponible
        {
            get
            {
                if (disponible.HasValue) return disponible.Value;
                try
                {
                    using (var conexion = AbrirConexion())
                    using (var comando = new SqlCommand(@"
SELECT CASE WHEN OBJECT_ID(N'dbo.ClienteEfactVinculo', N'U') IS NOT NULL
 AND (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo'))=17
 AND NOT EXISTS (
  SELECT 1 FROM (VALUES
   (N'ClienteId',N'int',4,0),(N'Proveedor',N'nvarchar',64,0),(N'Ambiente',N'nvarchar',256,0),
   (N'TipoDocumento',N'nvarchar',32,0),(N'Identificacion',N'nvarchar',128,0),
   (N'Referencia',N'nvarchar',128,0),(N'IdUsuarioExterno',N'bigint',8,1),
   (N'IdVendedorExterno',N'bigint',8,1),(N'Estado',N'varchar',48,0),
   (N'Mensaje',N'nvarchar',1000,0),(N'HttpStatus',N'int',4,1),
   (N'CreadoUtc',N'datetime2',7,0),(N'ActualizadoUtc',N'datetime2',7,0),
   (N'VerificadoUtc',N'datetime2',7,1),(N'Fuente',N'varchar',24,0),
   (N'UsuarioId',N'int',4,1),(N'Version',N'timestamp',8,0)) E(Nombre,Tipo,Longitud,Nulo)
  LEFT JOIN sys.columns C ON C.object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND C.name=E.Nombre
  WHERE C.column_id IS NULL OR TYPE_NAME(C.user_type_id)<>E.Tipo OR C.max_length<>E.Longitud
   OR C.is_nullable<>E.Nulo)
 AND EXISTS(SELECT 1 FROM sys.indexes I WHERE I.object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
  AND I.is_primary_key=1 AND I.is_unique=1 AND I.is_disabled=0
  AND (SELECT COUNT(*) FROM sys.index_columns IC WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id)=3
  AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
   WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=1 AND C.name=N'ClienteId')
  AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
   WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=2 AND C.name=N'Proveedor')
  AND EXISTS(SELECT 1 FROM sys.index_columns IC JOIN sys.columns C ON C.object_id=IC.object_id AND C.column_id=IC.column_id
   WHERE IC.object_id=I.object_id AND IC.index_id=I.index_id AND IC.key_ordinal=3 AND C.name=N'Ambiente'))
 AND EXISTS(SELECT 1 FROM sys.foreign_keys F JOIN sys.foreign_key_columns FC ON FC.constraint_object_id=F.object_id
  WHERE F.parent_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND F.referenced_object_id=OBJECT_ID(N'dbo.CLIENTES')
   AND COL_NAME(FC.parent_object_id,FC.parent_column_id)=N'ClienteId'
   AND COL_NAME(FC.referenced_object_id,FC.referenced_column_id)=N'codCliente'
   AND F.delete_referential_action=0 AND F.update_referential_action=0
   AND F.is_disabled=0 AND F.is_not_trusted=0)
 THEN 1 ELSE 0 END;", conexion))
                    {
                        comando.CommandTimeout = 10;
                        disponible = Convert.ToInt32(comando.ExecuteScalar()) == 1;
                    }
                }
                catch (SqlException ex)
                {
                    Trace.TraceWarning("Persistencia Efact no disponible; código SQL {0}.", ex.Number);
                    disponible = false;
                }
                return disponible.Value;
            }
        }

        public EfactVinculo Consultar(int clienteId, string proveedor, string ambiente)
        {
            ValidarClave(clienteId, proveedor, ambiente);
            ExigirDisponible();
            using (var conexion = AbrirConexion())
            using (var comando = new SqlCommand(@"
SELECT V.ClienteId,V.Proveedor,V.Ambiente,V.TipoDocumento,V.Identificacion,V.Referencia,
 V.IdUsuarioExterno,V.IdVendedorExterno,V.Estado,V.Mensaje,C.numeroIdentificacion
FROM dbo.ClienteEfactVinculo V
LEFT JOIN dbo.CLIENTES C ON C.codCliente=V.ClienteId
WHERE V.ClienteId=@cliente AND V.Proveedor=@proveedor AND V.Ambiente=@ambiente;", conexion))
            {
                AgregarClave(comando, clienteId, proveedor, ambiente);
                using (var lector = comando.ExecuteReader(CommandBehavior.SingleRow))
                {
                    if (!lector.Read()) return null;
                    if (lector.IsDBNull(10) || !string.Equals(lector.GetString(4).Trim(),
                        Convert.ToString(lector.GetValue(10)).Trim(), StringComparison.Ordinal))
                        throw new InvalidOperationException("La identificación del vínculo Efact no coincide con el cliente CRM. Requiere revisión.");
                    return new EfactVinculo
                    {
                        ClienteId = lector.GetInt32(0), Proveedor = lector.GetString(1), Ambiente = lector.GetString(2),
                        TipoDocumento = lector.GetString(3), Identificacion = lector.GetString(4), Referencia = lector.GetString(5),
                        IdUsuario = lector.IsDBNull(6) ? (long?)null : lector.GetInt64(6),
                        IdVendedor = lector.IsDBNull(7) ? (long?)null : lector.GetInt64(7),
                        Estado = lector.GetString(8), Mensaje = lector.GetString(9)
                    };
                }
            }
        }

        public bool IntentarIniciar(int clienteId, string proveedor, string ambiente, string tipoDocumento,
            string identificacion, string referencia)
        {
            ValidarClave(clienteId, proveedor, ambiente);
            ValidarTexto(tipoDocumento, 16, "tipo de documento");
            ValidarTexto(identificacion, 64, "identificación");
            ValidarTexto(referencia, 64, "referencia");
            ExigirDisponible();
            using (var conexion = AbrirConexion())
            using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
            using (var comando = new SqlCommand(@"
IF NOT EXISTS(SELECT 1 FROM dbo.CLIENTES WITH (UPDLOCK,HOLDLOCK)
 WHERE codCliente=@cliente AND LTRIM(RTRIM(numeroIdentificacion)) COLLATE Latin1_General_100_BIN2
  = @identificacion COLLATE Latin1_General_100_BIN2)
 THROW 51001, 'La identificación no coincide con el cliente CRM.', 1;
IF EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo WITH (UPDLOCK,HOLDLOCK)
 WHERE ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente)
 SELECT CAST(0 AS int);
ELSE BEGIN
 INSERT dbo.ClienteEfactVinculo(ClienteId,Proveedor,Ambiente,TipoDocumento,Identificacion,
  Referencia,Estado,Mensaje,CreadoUtc,ActualizadoUtc,Fuente,UsuarioId)
 VALUES(@cliente,@proveedor,@ambiente,@tipoDocumento,@identificacion,@referencia,
  'ENVIANDO',N'Registro iniciado. Su resultado debe verificarse antes de cualquier nuevo envío.',
  SYSUTCDATETIME(),SYSUTCDATETIME(),'REGISTRO_CRM',@usuario);
 SELECT CAST(1 AS int);
END;", conexion, transaccion))
            {
                AgregarClave(comando, clienteId, proveedor, ambiente);
                comando.Parameters.Add("@tipoDocumento", SqlDbType.NVarChar, 16).Value = tipoDocumento.Trim();
                comando.Parameters.Add("@identificacion", SqlDbType.NVarChar, 64).Value = identificacion.Trim();
                comando.Parameters.Add("@referencia", SqlDbType.NVarChar, 64).Value = referencia.Trim();
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                bool iniciado = Convert.ToInt32(comando.ExecuteScalar()) == 1;
                if (iniciado) Cliente360ActividadService.Registrar(conexion, transaccion, clienteId, usuarioId ?? Cliente360ActividadService.UsuarioActual(),
                    "Registro de vínculo Efact iniciado", "Referencia: " + referencia + ".", true);
                transaccion.Commit();
                return iniciado;
            }
        }

        internal bool AsociarUsuarioConfirmado(int clienteId, string proveedor, string ambiente, string tipoDocumento, string identificacion, long idUsuario, long idVendedor, string referencia)
        {
            ValidarClave(clienteId, proveedor, ambiente);
            ValidarTexto(tipoDocumento, 16, "tipo de documento");
            ValidarTexto(identificacion, 64, "identificación");
            ValidarTexto(referencia, 64, "referencia");
            if (idUsuario <= 0 || idVendedor <= 0) throw new ArgumentOutOfRangeException("idUsuario/idVendedor");
            ExigirDisponible();
            using (var conexion = AbrirConexion())
            using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
            using (var comando = new SqlCommand(@"
IF NOT EXISTS(SELECT 1 FROM dbo.CLIENTES WITH (UPDLOCK,HOLDLOCK)
 WHERE codCliente=@cliente AND LTRIM(RTRIM(numeroIdentificacion)) COLLATE Latin1_General_100_BIN2
  = @identificacion COLLATE Latin1_General_100_BIN2)
 THROW 51001, 'La identificación no coincide con el cliente CRM.', 1;

IF EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo WITH (UPDLOCK,HOLDLOCK)
 WHERE ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente)
BEGIN
 UPDATE dbo.ClienteEfactVinculo
 SET IdUsuarioExterno=@idUsuario, IdVendedorExterno=@idVendedor,
     TipoDocumento=@tipoDocumento, Identificacion=@identificacion,
     Estado='USUARIO_EXISTENTE_VERIFICADO', Mensaje=N'Usuario asociado manualmente tras verificación de identidad.',
     VerificadoUtc=SYSUTCDATETIME(), ActualizadoUtc=SYSUTCDATETIME(),
     UsuarioId=@usuario
 WHERE ClienteId=@cliente AND Proveedor=@proveedor AND Ambiente=@ambiente;
END
ELSE BEGIN
 INSERT dbo.ClienteEfactVinculo(ClienteId,Proveedor,Ambiente,TipoDocumento,Identificacion,
  Referencia,IdUsuarioExterno,IdVendedorExterno,Estado,Mensaje,CreadoUtc,ActualizadoUtc,VerificadoUtc,Fuente,UsuarioId)
 VALUES(@cliente,@proveedor,@ambiente,@tipoDocumento,@identificacion,
  @referencia,@idUsuario,@idVendedor,'USUARIO_EXISTENTE_VERIFICADO',N'Usuario asociado manualmente tras verificación de identidad.',
  SYSUTCDATETIME(),SYSUTCDATETIME(),SYSUTCDATETIME(),'ASOCIACION_MANUAL',@usuario);
END;", conexion, transaccion))
            {
                AgregarClave(comando, clienteId, proveedor, ambiente);
                comando.Parameters.Add("@tipoDocumento", SqlDbType.NVarChar, 16).Value = tipoDocumento.Trim();
                comando.Parameters.Add("@identificacion", SqlDbType.NVarChar, 64).Value = identificacion.Trim();
                comando.Parameters.Add("@referencia", SqlDbType.NVarChar, 64).Value = referencia.Trim();
                comando.Parameters.Add("@idUsuario", SqlDbType.BigInt).Value = idUsuario;
                comando.Parameters.Add("@idVendedor", SqlDbType.BigInt).Value = idVendedor;
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                comando.ExecuteNonQuery();
                Cliente360ActividadService.Registrar(conexion, transaccion, clienteId, usuarioId ?? Cliente360ActividadService.UsuarioActual(),
                    "Usuario Efact vinculado", "Referencia: " + referencia + ".", true);
                transaccion.Commit();
                return true;
            }
        }

        public void Completar(int clienteId, string proveedor, string ambiente, string referencia,
            EfactRegistroResultado resultado)
        {
            ValidarClave(clienteId, proveedor, ambiente);
            ValidarTexto(referencia, 64, "referencia");
            if (resultado == null) throw new ArgumentNullException("resultado");
            if ((resultado.IdUsuario.HasValue && resultado.IdUsuario.Value <= 0)
                || (resultado.IdVendedor.HasValue && resultado.IdVendedor.Value <= 0))
                throw new InvalidOperationException("Los identificadores externos no son válidos.");
            if (resultado.Confirmado && !resultado.IdUsuario.HasValue)
                throw new InvalidOperationException("No se puede confirmar un vínculo sin el usuario externo.");
            if (resultado.Confirmado && !resultado.IdVendedor.HasValue)
                throw new InvalidOperationException("La confirmación requiere el identificador del vendedor externo.");
            string estado = EstadoPersistido(resultado.Estado);
            ExigirDisponible();
            using (var conexion = AbrirConexion())
            using (var comando = new SqlCommand(@"
UPDATE V SET IdUsuarioExterno=@idUsuario,IdVendedorExterno=@idVendedor,
 Estado=@estado,Mensaje=@mensaje,HttpStatus=@http,ActualizadoUtc=SYSUTCDATETIME(),
 VerificadoUtc=CASE WHEN @verificado=1 THEN SYSUTCDATETIME() ELSE NULL END
FROM dbo.ClienteEfactVinculo V
WHERE V.ClienteId=@cliente AND V.Proveedor=@proveedor AND V.Ambiente=@ambiente
 AND V.Referencia=@referencia AND V.Estado='ENVIANDO'
 AND EXISTS(SELECT 1 FROM dbo.CLIENTES C WHERE C.codCliente=V.ClienteId
  AND LTRIM(RTRIM(C.numeroIdentificacion)) COLLATE Latin1_General_100_BIN2
   = V.Identificacion COLLATE Latin1_General_100_BIN2);", conexion))
            {
                AgregarClave(comando, clienteId, proveedor, ambiente);
                comando.Parameters.Add("@referencia", SqlDbType.NVarChar, 64).Value = referencia.Trim();
                comando.Parameters.Add("@idUsuario", SqlDbType.BigInt).Value = (object)resultado.IdUsuario ?? DBNull.Value;
                comando.Parameters.Add("@idVendedor", SqlDbType.BigInt).Value = (object)resultado.IdVendedor ?? DBNull.Value;
                comando.Parameters.Add("@estado", SqlDbType.VarChar, 48).Value = estado;
                // No almacenar el cuerpo externo: puede contener contraseñas, tokens o datos personales.
                comando.Parameters.Add("@mensaje", SqlDbType.NVarChar, 500).Value = MensajePersistido(resultado.Estado);
                comando.Parameters.Add("@http", SqlDbType.Int).Value = resultado.HttpStatus.HasValue
                    && resultado.HttpStatus.Value >= 100 && resultado.HttpStatus.Value <= 599
                    ? (object)resultado.HttpStatus.Value : DBNull.Value;
                comando.Parameters.Add("@verificado", SqlDbType.Bit).Value = resultado.Confirmado;
                if (comando.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("No se confirmó la persistencia del resultado Efact. No repita el registro.");
                Cliente360ActividadService.Registrar(conexion, null, clienteId, usuarioId ?? Cliente360ActividadService.UsuarioActual(),
                    "Registro de vínculo Efact actualizado", "Referencia: " + referencia + ". Estado: " + EstadoPersistido(resultado.Estado) + ".", true);
            }
        }

        internal static string EstadoPersistido(EfactRegistroEstado estado)
        {
            switch (estado)
            {
                case EfactRegistroEstado.RegistroConfirmado: return "REGISTRO_CONFIRMADO";
                case EfactRegistroEstado.UsuarioExistentePendienteVerificacion: return "USUARIO_EXISTENTE_PENDIENTE_VERIFICACION";
                case EfactRegistroEstado.UsuarioExistenteVerificado: return "USUARIO_EXISTENTE_VERIFICADO";
                case EfactRegistroEstado.ResultadoDesconocido: return "RESULTADO_DESCONOCIDO";
                case EfactRegistroEstado.Error: return "ERROR";
                default: throw new ArgumentOutOfRangeException("estado");
            }
        }

        private static string MensajePersistido(EfactRegistroEstado estado)
        {
            switch (estado)
            {
                case EfactRegistroEstado.RegistroConfirmado: return "Registro confirmado por Efact.";
                case EfactRegistroEstado.UsuarioExistentePendienteVerificacion: return "Cuenta existente pendiente de verificar su identidad.";
                case EfactRegistroEstado.UsuarioExistenteVerificado: return "Identidad de la cuenta existente verificada.";
                case EfactRegistroEstado.ResultadoDesconocido: return "Resultado desconocido. No reenviar sin reconciliación.";
                case EfactRegistroEstado.Error: return "Registro rechazado. Requiere revisión antes de cualquier nuevo envío.";
                default: throw new ArgumentOutOfRangeException("estado");
            }
        }

        private SqlConnection AbrirConexion()
        {
            var conexion = new SqlConnection(cadenaConexion);
            try { conexion.Open(); return conexion; }
            catch { conexion.Dispose(); throw; }
        }

        private void ExigirDisponible()
        {
            if (!Disponible)
                throw new InvalidOperationException("La vinculación Efact no está disponible. Revise y aplique manualmente el script de Fase 1 antes de enviar.");
        }

        private static void ValidarClave(int clienteId, string proveedor, string ambiente)
        {
            if (clienteId <= 0) throw new ArgumentOutOfRangeException("clienteId");
            ValidarTexto(proveedor, 32, "proveedor");
            ValidarTexto(ambiente, 128, "ambiente");
        }

        private static void ValidarTexto(string valor, int longitud, string nombre)
        {
            if (string.IsNullOrWhiteSpace(valor) || valor.Trim().Length > longitud)
                throw new ArgumentException("Valor no válido para " + nombre + ".");
        }

        private static void AgregarClave(SqlCommand comando, int clienteId, string proveedor, string ambiente)
        {
            comando.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
            comando.Parameters.Add("@proveedor", SqlDbType.NVarChar, 32).Value = proveedor.Trim();
            comando.Parameters.Add("@ambiente", SqlDbType.NVarChar, 128).Value = ambiente.Trim();
        }
    }
}
