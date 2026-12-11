using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    // Entrada de contenido: no contiene cliente, autor, fecha de registro, área ni rutas de archivos.
    internal sealed class Cliente360InteraccionDatos
    {
        public int? VentaId { get; set; }
        public int? ContactoId { get; set; }
        public string Canal { get; set; }
        public string CanalOtro { get; set; }
        public string Motivo { get; set; }
        public string MotivoOtro { get; set; }
        public string Titulo { get; set; }
        public string Resumen { get; set; }
        public string ResumenHtml { get; set; }
        public string Acuerdos { get; set; }
        public string Estado { get; set; }
        public DateTimeOffset? FechaConversacion { get; set; }
    }

    internal sealed class Cliente360DocumentoRef
    {
        public string Origen { get; set; }
        public long DocumentoId { get; set; }
    }

    internal sealed class Cliente360AdjuntoNuevo
    {
        public string Nombre { get; set; }
        public string Ruta { get; set; }
        public string Tipo { get; set; }
        public int Tamano { get; set; }
    }

    // Frontera del nuevo recorrido; aún no se expone mediante páginas, WebMethods ni endpoints.
    internal static class Cliente360InteraccionesService
    {
        internal static DataRow Obtener(HttpSessionState sesion, int cliente, int atencion)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => Leer(cn, tx, cliente, atencion, false));
        }

        internal static DataTable Cambios(HttpSessionState sesion, int cliente, int atencion, int pagina)
        {
            if (pagina < 0) throw new ArgumentOutOfRangeException("pagina");
            int desde = checked(pagina * 25);
            return Cliente360Autorizacion.Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => {
                Leer(cn, tx, cliente, atencion, false);
                using (var cmd = new SqlCommand(@"SELECT Id,ActorId,FechaUtc,Accion,Motivo,FormatoVersion,
ValoresAntes,ValoresDespues,VersionAnterior,VersionNueva FROM dbo.Xperticia360InteraccionCambio
WHERE AtencionId=@id ORDER BY Id DESC OFFSET @desde ROWS FETCH NEXT 25 ROWS ONLY", cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencion;
                    cmd.Parameters.Add("@desde", SqlDbType.Int).Value = desde;
                    var tabla = new DataTable();
                    da.Fill(tabla);
                    return tabla;
                }
            });
        }

        internal static DataRow Registrar(HttpSessionState sesion, int cliente, Cliente360InteraccionDatos entrada, Guid operacion)
        {
            return RegistrarConDocumentos(sesion, cliente, entrada, operacion, null, null);
        }

        internal static DataRow RegistrarConDocumentos(HttpSessionState sesion, int cliente, Cliente360InteraccionDatos entrada, Guid operacion,
            IEnumerable<Cliente360DocumentoRef> documentos, Cliente360AdjuntoNuevo adjuntoNuevo)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => {
                DataRow repetida = Reintento(cn, tx, cliente, usuario, operacion, "ALTA", null);
                if (repetida != null) return repetida;
                DateTime ahora = Ahora(cn, tx);
                var datos = Validar(entrada, ahora, null);
                Cliente360Autorizacion.ExigirVinculos(cn, tx, cliente, datos.VentaId, datos.ContactoId);
                var refs = NormalizarDocumentos(documentos);
                bool tablaDocsExiste = TablaDocumentosExiste(cn, tx);
                if (refs.Count > 0 && !tablaDocsExiste)
                    throw new InvalidOperationException("Falta configurar la tabla de documentos vinculados en la base de datos.");
                foreach (var doc in refs)
                    Cliente360DocumentosService.Obtener(cliente, usuario, doc.Origen, doc.DocumentoId);

                int id;
                using (var cmd = new SqlCommand(@"INSERT dbo.Xperticia360Atencion
(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario,ArchivoNombre,ArchivoRuta,ArchivoTipo,ArchivoTamanoBytes)
VALUES(@cliente,@usuario,@fecha,N'Interacción',@estado,@resumen,@archivoNombre,@archivoRuta,@archivoTipo,@archivoTamano); SELECT CONVERT(int,SCOPE_IDENTITY());", cn, tx))
                {
                    Parametros(cmd, datos);
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@fecha", SqlDbType.DateTime).Value = TimeZoneInfo.ConvertTimeFromUtc(ahora, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                    cmd.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 255).Value = adjuntoNuevo == null ? (object)DBNull.Value : adjuntoNuevo.Nombre;
                    cmd.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = adjuntoNuevo == null ? (object)DBNull.Value : adjuntoNuevo.Ruta;
                    cmd.Parameters.Add("@archivoTipo", SqlDbType.NVarChar, 120).Value = adjuntoNuevo == null ? (object)DBNull.Value : (object)(adjuntoNuevo.Tipo ?? string.Empty);
                    cmd.Parameters.Add("@archivoTamano", SqlDbType.Int).Value = adjuntoNuevo == null ? (object)DBNull.Value : adjuntoNuevo.Tamano;
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }
                using (var cmd = new SqlCommand(@"INSERT dbo.Xperticia360Interaccion
(AtencionId,ClienteId,VentaId,ContactoId,Canal,CanalOtro,Motivo,MotivoOtro,Titulo,Acuerdos,FechaConversacionUtc,FechaRegistroUtc,AreaRegistro,OperacionId" + (ColumnaResumenHtmlExiste(cn, tx) ? ",ResumenHtml" : "") + @")
VALUES(@id,@cliente,@venta,@contacto,@canal,@canalOtro,@motivo,@motivoOtro,@titulo,@acuerdos,@conversacion,@registro,
 (SELECT TOP(1) NULLIF(LEFT(LTRIM(RTRIM(descripcion)),120),'') FROM dbo.USUARIOTIPO WHERE idTipoUsuario=@perfil AND estado=1 ORDER BY sec),@operacion" + (ColumnaResumenHtmlExiste(cn, tx) ? ",@resumenHtml" : "") + ");", cn, tx))
                {
                    bool conHtml = ColumnaResumenHtmlExiste(cn, tx);
                    if (!conHtml && datos.ResumenHtml != null)
                        throw new InvalidOperationException("Falta configurar la columna ResumenHtml en la base de datos (script 025).");
                    Parametros(cmd, datos);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@registro", SqlDbType.DateTime2).Value = ahora;
                    cmd.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                    cmd.Parameters.Add("@operacion", SqlDbType.UniqueIdentifier).Value = operacion;
                    if (conHtml)
                        cmd.Parameters.Add("@resumenHtml", SqlDbType.NVarChar, -1).Value = (object)datos.ResumenHtml ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
                if (tablaDocsExiste)
                {
                    if (adjuntoNuevo != null)
                        InsertarVinculoDocumento(cn, tx, id, cliente, "GESTION", id, usuario);
                    foreach (var doc in refs)
                    {
                        if (adjuntoNuevo != null && doc.Origen == "GESTION" && doc.DocumentoId == id) continue;
                        InsertarVinculoDocumento(cn, tx, id, cliente, doc.Origen, doc.DocumentoId, usuario);
                    }
                }
                DataRow nueva = Leer(cn, tx, cliente, id, false);
                Auditar(cn, tx, operacion, usuario, "ALTA", null, null, nueva);
                return nueva;
            });
        }

        private static bool TablaDocumentosExiste(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionDocumento',N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        private static bool ColumnaResumenHtmlExiste(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN COL_LENGTH(N'dbo.Xperticia360Interaccion',N'ResumenHtml') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        private static List<Cliente360DocumentoRef> NormalizarDocumentos(IEnumerable<Cliente360DocumentoRef> documentos)
        {
            var lista = new List<Cliente360DocumentoRef>();
            if (documentos == null) return lista;
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var doc in documentos)
            {
                if (doc == null || string.IsNullOrWhiteSpace(doc.Origen) || doc.DocumentoId <= 0) continue;
                string origen = doc.Origen.Trim().ToUpperInvariant();
                string clave = origen + "|" + doc.DocumentoId.ToString(CultureInfo.InvariantCulture);
                if (vistos.Add(clave))
                    lista.Add(new Cliente360DocumentoRef { Origen = origen, DocumentoId = doc.DocumentoId });
            }
            return lista;
        }

        private static void InsertarVinculoDocumento(SqlConnection cn, SqlTransaction tx, int atencionId, int clienteId, string origen, long documentoId, int usuarioId)
        {
            using (var cmd = new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM dbo.Xperticia360InteraccionDocumento WHERE AtencionId=@atencion AND Origen=@origen AND DocumentoId=@doc)
INSERT dbo.Xperticia360InteraccionDocumento(AtencionId,ClienteId,Origen,DocumentoId,UsuarioId)
VALUES(@atencion,@cliente,@origen,@doc,@usuario);", cn, tx))
            {
                cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@origen", SqlDbType.VarChar, 30).Value = origen;
                cmd.Parameters.Add("@doc", SqlDbType.BigInt).Value = documentoId;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.ExecuteNonQuery();
            }
        }

        internal static DataRow Corregir(HttpSessionState sesion, int cliente, int atencion, byte[] version,
            Cliente360InteraccionDatos entrada, string motivo, Guid operacion)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => {
                DataRow anterior = Leer(cn, tx, cliente, atencion, true);
                Cliente360Autorizacion.ExigirAutor(usuario, perfil, (int)anterior["UsuarioId"]);
                DataRow repetida = Reintento(cn, tx, cliente, usuario, operacion, "CORRECCION", atencion);
                if (repetida != null) return repetida;
                if (version == null || version.Length != 8) throw new InvalidOperationException("Actualice el registro antes de corregirlo.");
                motivo = Texto(motivo, 1000, true, "motivo de la corrección");
                var datos = Validar(entrada, DateTime.SpecifyKind((DateTime)anterior["FechaRegistroUtc"], DateTimeKind.Utc), (DateTimeOffset)anterior["FechaConversacionUtc"]);
                // No volver a tratar las referencias históricas sin cambios como nuevas selecciones.
                Cliente360Autorizacion.ExigirVinculos(cn, tx, cliente,
                    datos.VentaId == IdOpcional(anterior, "VentaId") ? null : datos.VentaId,
                    datos.ContactoId == IdOpcional(anterior, "ContactoId") ? null : datos.ContactoId);
                bool conHtml = ColumnaResumenHtmlExiste(cn, tx);
                if (!conHtml && datos.ResumenHtml != null)
                    throw new InvalidOperationException("Falta configurar la columna ResumenHtml en la base de datos (script 025).");
                using (var cmd = new SqlCommand(@"UPDATE dbo.Xperticia360Interaccion
SET VentaId=@venta,ContactoId=@contacto,Canal=@canal,CanalOtro=@canalOtro,Motivo=@motivo,MotivoOtro=@motivoOtro,
Titulo=@titulo,Acuerdos=COALESCE(@acuerdos,Acuerdos),FechaConversacionUtc=@conversacion" + (conHtml ? ",ResumenHtml=@resumenHtml" : "") + " WHERE AtencionId=@id AND Version=@version; SELECT @@ROWCOUNT;", cn, tx))
                {
                    Parametros(cmd, datos);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencion;
                    cmd.Parameters.Add("@version", SqlDbType.Binary, 8).Value = version;
                    if (conHtml)
                        cmd.Parameters.Add("@resumenHtml", SqlDbType.NVarChar, -1).Value = (object)datos.ResumenHtml ?? DBNull.Value;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("Otra persona actualizó esta interacción. Recárguela antes de guardar.");
                }
                using (var cmd = new SqlCommand("UPDATE dbo.Xperticia360Atencion SET Comentario=@resumen,Estado=@estado WHERE Id=@id", cn, tx))
                {
                    Parametros(cmd, datos);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencion;
                    cmd.ExecuteNonQuery();
                }
                // Al pasar de seguimiento a resuelto, conservar el acuerdo hasta cambiar el estado
                // mantiene válidos los dos triggers; luego retirar el acuerdo si así se solicitó.
                if (datos.Acuerdos == null)
                    using (var cmd = new SqlCommand("UPDATE dbo.Xperticia360Interaccion SET Acuerdos=NULL WHERE AtencionId=@id AND Acuerdos IS NOT NULL", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencion;
                        cmd.ExecuteNonQuery();
                    }
                DataRow actual = Leer(cn, tx, cliente, atencion, false);
                Auditar(cn, tx, operacion, usuario, "CORRECCION", motivo, anterior, actual);
                return actual;
            });
        }

        private static DataRow Leer(SqlConnection cn, SqlTransaction tx, int cliente, int atencion, bool bloquear)
        {
            string colHtml = ColumnaResumenHtmlExiste(cn, tx) ? "I.ResumenHtml" : "CAST(NULL AS nvarchar(max)) AS ResumenHtml";
            string sql = @"SELECT A.Id AS AtencionId,A.ClienteId,A.UsuarioId,A.FechaAtencion,A.TipoAtencion,A.Estado,A.Comentario,
I.VentaId,I.ContactoId,I.Canal,I.CanalOtro,I.Motivo,I.MotivoOtro,I.Titulo,I.Acuerdos,I.FechaConversacionUtc,I.FechaRegistroUtc,I.AreaRegistro,I.OperacionId,I.Version," + colHtml + @"
FROM dbo.Xperticia360Interaccion I " + (bloquear ? "WITH(UPDLOCK) " : "") + @"
JOIN dbo.Xperticia360Atencion A ON A.Id=I.AtencionId AND A.ClienteId=I.ClienteId
WHERE I.AtencionId=@id AND I.ClienteId=@cliente;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencion;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                var tabla = new DataTable();
                da.Fill(tabla);
                if (tabla.Rows.Count != 1) throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                return tabla.Rows[0];
            }
        }

        private static DataRow Reintento(SqlConnection cn, SqlTransaction tx, int cliente, int usuario, Guid operacion, string accion, int? atencion)
        {
            if (operacion == Guid.Empty) throw new InvalidOperationException("La operación no es válida. Vuelva a abrir el formulario.");
            int id;
            using (var cmd = new SqlCommand("SELECT AtencionId,ActorId,Accion FROM dbo.Xperticia360InteraccionCambio WITH(UPDLOCK,HOLDLOCK) WHERE OperacionId=@operacion", cn, tx))
            {
                cmd.Parameters.Add("@operacion", SqlDbType.UniqueIdentifier).Value = operacion;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    id = rd.GetInt32(0);
                    if (rd.GetInt32(1) != usuario || rd.GetString(2) != accion || (atencion.HasValue && atencion.Value != id))
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                }
            }
            return Leer(cn, tx, cliente, id, false);
        }

        private static void Auditar(SqlConnection cn, SqlTransaction tx, Guid operacion, int usuario, string accion, string motivo, DataRow antes, DataRow despues)
        {
            using (var cmd = new SqlCommand(@"INSERT dbo.Xperticia360InteraccionCambio
(AtencionId,OperacionId,ActorId,Accion,Motivo,FormatoVersion,ValoresAntes,ValoresDespues,VersionAnterior,VersionNueva)
VALUES(@id,@operacion,@usuario,@accion,@motivo,1,@antes,@despues,@versionAntes,@versionNueva)", cn, tx))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = despues["AtencionId"];
                cmd.Parameters.Add("@operacion", SqlDbType.UniqueIdentifier).Value = operacion;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cmd.Parameters.Add("@accion", SqlDbType.VarChar, 20).Value = accion;
                cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 1000).Value = (object)motivo ?? DBNull.Value;
                cmd.Parameters.Add("@antes", SqlDbType.NVarChar, -1).Value = antes == null ? (object)DBNull.Value : Instantanea(antes);
                cmd.Parameters.Add("@despues", SqlDbType.NVarChar, -1).Value = Instantanea(despues);
                cmd.Parameters.Add("@versionAntes", SqlDbType.Binary, 8).Value = antes == null ? (object)DBNull.Value : antes["Version"];
                cmd.Parameters.Add("@versionNueva", SqlDbType.Binary, 8).Value = despues["Version"];
                cmd.ExecuteNonQuery();
            }
        }

        private static string Instantanea(DataRow fila)
        {
            var valores = new Dictionary<string, object>();
            foreach (DataColumn columna in fila.Table.Columns)
            {
                object valor = fila[columna];
                if (valor is byte[]) valor = Convert.ToBase64String((byte[])valor);
                else if (valor is DateTime) valor = ((DateTime)valor).ToString("o", CultureInfo.InvariantCulture);
                else if (valor is DateTimeOffset) valor = ((DateTimeOffset)valor).ToString("o", CultureInfo.InvariantCulture);
                valores.Add(columna.ColumnName, valor == DBNull.Value ? null : valor);
            }
            return new JavaScriptSerializer().Serialize(valores);
        }

        private static int? IdOpcional(DataRow fila, string campo) { return fila[campo] == DBNull.Value ? (int?)null : (int)fila[campo]; }

        private static DateTime Ahora(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CONVERT(datetime2(3),SYSUTCDATETIME())", cn, tx))
                return DateTime.SpecifyKind((DateTime)cmd.ExecuteScalar(), DateTimeKind.Utc);
        }

        private static readonly Dictionary<string, HashSet<string>> MotivosPorCanal =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                { "WHATSAPP", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "COBRANZA", "SERVICIO_TRAMITE", "CONSULTA_SOPORTE", "ENTREGA_INFORMACION", "DOCUMENTOS", "OTRO" } },
                { "LLAMADA", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "COBRANZA", "SERVICIO_TRAMITE", "CONSULTA_SOPORTE", "RECLAMO", "OTRO" } },
                { "REUNION", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "SERVICIO_TRAMITE", "ENTREGA_INFORMACION", "RECLAMO", "OTRO" } },
                { "CORREO", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "COBRANZA", "SERVICIO_TRAMITE", "CONSULTA_SOPORTE", "ENTREGA_INFORMACION", "DOCUMENTOS", "RECLAMO", "OTRO" } },
                { "VISITA", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "COBRANZA", "SERVICIO_TRAMITE", "ENTREGA_INFORMACION", "DOCUMENTOS", "RECLAMO", "OTRO" } },
                { "OTRO", new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SEGUIMIENTO_GENERAL", "COBRANZA", "SERVICIO_TRAMITE", "CONSULTA_SOPORTE", "ENTREGA_INFORMACION", "DOCUMENTOS", "RECLAMO", "OTRO" } }
            };

        private static Cliente360InteraccionDatos Validar(Cliente360InteraccionDatos entrada, DateTime ahora, DateTimeOffset? fechaOriginal)
        {
            if (entrada == null) throw new InvalidOperationException("Complete los datos de la interacción.");
            var fecha = (entrada.FechaConversacion ?? fechaOriginal ?? new DateTimeOffset(ahora)).ToUniversalTime();
            if (fecha > new DateTimeOffset(ahora)) throw new InvalidOperationException("La fecha de la conversación no puede ser posterior a su registro.");
            if (entrada.VentaId <= 0 || entrada.ContactoId <= 0) throw new InvalidOperationException("El contexto seleccionado no es válido.");
            string canal = Texto(entrada.Canal, 20, true, "canal").ToUpperInvariant();
            HashSet<string> motivosPermitidos;
            if (!MotivosPorCanal.TryGetValue(canal, out motivosPermitidos))
                throw new InvalidOperationException("El canal seleccionado no es válido.");
            string motivo = Texto(entrada.Motivo, 40, true, "motivo").ToUpperInvariant();
            if (!motivosPermitidos.Contains(motivo))
                throw new InvalidOperationException("El motivo seleccionado no corresponde al canal elegido.");
            string canalOtro = canal == "OTRO" ? Texto(entrada.CanalOtro, 100, true, "otro canal") : null;
            string motivoOtro = motivo == "OTRO" ? Texto(entrada.MotivoOtro, 200, true, "otro motivo") : null;
            string estado = Texto(entrada.Estado, 30, true, "estado").ToUpperInvariant();
            if (estado != "EN_SEGUIMIENTO" && estado != "RESUELTO")
                throw new InvalidOperationException("El estado de seguimiento seleccionado no es válido.");
            if (estado == "EN_SEGUIMIENTO" && string.IsNullOrWhiteSpace(entrada.Acuerdos))
                throw new InvalidOperationException("Indique el acuerdo o siguiente acción del seguimiento.");
            string textoPlano;
            string htmlSaneado;
            Cliente360NotasHtml.PrepararNota(entrada.Resumen, entrada.ResumenHtml, out textoPlano, out htmlSaneado);
            return new Cliente360InteraccionDatos {
                VentaId=entrada.VentaId, ContactoId=entrada.ContactoId, FechaConversacion=fecha,
                Canal=canal, CanalOtro=canalOtro,
                Motivo=motivo, MotivoOtro=motivoOtro,
                Titulo=Texto(entrada.Titulo,120,true,"título"), Resumen=textoPlano, ResumenHtml=htmlSaneado,
                Acuerdos=Texto(entrada.Acuerdos,1000,false,"acuerdos"), Estado=estado
            };
        }

        private static string Texto(string valor, int maximo, bool requerido, string campo)
        {
            valor = string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
            if ((requerido && valor == null) || (valor != null && valor.Length > maximo))
                throw new InvalidOperationException("Revise el campo " + campo + ". Límite: " + maximo + " caracteres.");
            return valor;
        }

        private static void Parametros(SqlCommand cmd, Cliente360InteraccionDatos datos)
        {
            cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)datos.VentaId ?? DBNull.Value;
            cmd.Parameters.Add("@contacto", SqlDbType.Int).Value = (object)datos.ContactoId ?? DBNull.Value;
            cmd.Parameters.Add("@canal", SqlDbType.VarChar,20).Value = datos.Canal;
            cmd.Parameters.Add("@canalOtro", SqlDbType.NVarChar,100).Value = (object)datos.CanalOtro ?? DBNull.Value;
            cmd.Parameters.Add("@motivo", SqlDbType.VarChar,40).Value = datos.Motivo;
            cmd.Parameters.Add("@motivoOtro", SqlDbType.NVarChar,200).Value = (object)datos.MotivoOtro ?? DBNull.Value;
            cmd.Parameters.Add("@titulo", SqlDbType.NVarChar,120).Value = datos.Titulo;
            cmd.Parameters.Add("@resumen", SqlDbType.NVarChar,2000).Value = datos.Resumen;
            cmd.Parameters.Add("@acuerdos", SqlDbType.NVarChar,1000).Value = (object)datos.Acuerdos ?? DBNull.Value;
            cmd.Parameters.Add("@estado", SqlDbType.NVarChar,30).Value = datos.Estado;
            cmd.Parameters.Add("@conversacion", SqlDbType.DateTimeOffset).Value = datos.FechaConversacion.Value;
        }
    }
}
