using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public static class HistorialDevueltasService
    {
        internal const string Ruta = "~/GestionTributaria/HistorialDevueltas.aspx";
        private static string Cadena { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        internal static string AreaEstado(int estado)
        {
            switch (estado)
            {
                case 1: return "Finalizado";
                case 2: case 6: return "Análisis";
                case 7: return "Comercial";
                case 3: case 10: return "Servicio al Cliente";
                case 11: return "Cobranza";
                default: return "Flujo";
            }
        }

        internal static string FiltroVigente(string alias)
        {
            return " AND EXISTS (SELECT 1 FROM VentasDevueltasHistorial H WHERE H.VentaId=" + alias + @".sec
                AND H.Id=(SELECT MAX(H2.Id) FROM VentasDevueltasHistorial H2 WHERE H2.VentaId=H.VentaId)
                AND H.Movimiento IN ('DEVOLUCION','RETORNO') AND H.AreaOrigen<>H.AreaDestino AND H.AreaDestino=CASE
                    WHEN " + alias + @".estadoProceso IN (3,10) THEN N'Servicio al Cliente'
                    WHEN " + alias + @".estadoProceso IN (2,6) THEN N'Análisis'
                    WHEN " + alias + @".estadoProceso=7 THEN N'Comercial'
                    WHEN " + alias + @".estadoProceso=11 THEN N'Cobranza' END)";
        }

        internal static string NombreDepartamento(string nombre)
        {
            var comparador = System.Globalization.CultureInfo.InvariantCulture.CompareInfo;
            return new[] { "Comercial", "Análisis", "Cobranza", "Servicio al Cliente" }.FirstOrDefault(area =>
                comparador.Compare(area, (nombre ?? string.Empty).Trim(),
                    System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) == 0) ?? string.Empty;
        }

        internal static string FiltroBandeja(string alias, int estado, int usuarioId, bool verTodo)
        {
            string estados = estado == 3 ? "3,10" : estado == 6 ? "2,6" : estado == 7 ? "7" : estado == 11 ? "11" : null;
            if (estados == null && !verTodo) return " AND 1=0";
            string filtro = FiltroVigente(alias) + (estados == null ? "" : " AND " + alias + ".estadoProceso IN (" + estados + ")");
            if (verTodo) return filtro;
            return filtro + " AND (EXISTS(SELECT 1 FROM GTFLUJOESTADO F WHERE F.idServicioFlujo=" + alias + @".sec
                AND ISNULL(F.origen,'FLUJO')='FLUJO' AND F.estado='PENDIENTE' AND ISNULL(F.atendido,0)=0
                AND F.idReceptor=" + usuarioId + ")" + (estado == 3 ? " OR (" + alias + ".estadoProceso=10 AND (ISNULL(" + alias
                + ".asignacionUsuario,0)=0 OR " + alias + ".asignacionUsuario=" + usuarioId + "))" : "") + ")";
        }

        internal sealed class DevolucionActual
        {
            public string AreaOrigen { get; set; }
            public string AreaDestino { get; set; }
            public int UsuarioId { get; set; }
        }

        internal static DevolucionActual UltimaDevolucion(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            return db.Database.SqlQuery<DevolucionActual>(@"SELECT TOP(1) AreaOrigen,AreaDestino,UsuarioId FROM VentasDevueltasHistorial
                WHERE VentaId=@venta AND Movimiento IN ('DEVOLUCION','RETORNO') AND AreaOrigen<>AreaDestino
                    AND AreaDestino IN (N'Comercial',N'Análisis',N'Cobranza',N'Servicio al Cliente') ORDER BY Id DESC",
                new SqlParameter("@venta", ventaId)).FirstOrDefault();
        }

        internal static string DepartamentoOrigen(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var devolucion = UltimaDevolucion(db, ventaId);
                return NombreDepartamento(devolucion == null ? null : devolucion.AreaOrigen);
            }
        }

        internal static void PrepararDestinos(System.Web.UI.WebControls.DropDownList lista, int ventaId, string areaActual)
        {
            string origen = DepartamentoOrigen(ventaId);
            var destinos = new[] {
                new { Codigo = "COMERCIAL", Nombre = "Comercial" },
                new { Codigo = "ANALISIS", Nombre = "Análisis" },
                new { Codigo = "COBRANZA", Nombre = "Cobranza" },
                new { Codigo = "SERVICIO_CLIENTE", Nombre = "Servicio al Cliente" }
            };
            lista.Items.Clear();
            foreach (var destino in destinos.Where(d => d.Codigo != areaActual).OrderByDescending(d => d.Nombre == origen))
                lista.Items.Add(new System.Web.UI.WebControls.ListItem(
                    destino.Nombre == origen ? "↩ " + destino.Nombre + " (origen)" : destino.Nombre, destino.Codigo));
            lista.ToolTip = string.IsNullOrEmpty(origen) ? "Departamento de destino" : "La devolución llegó desde " + origen;
        }

        internal static string FormatearMensaje(int estadoOrigen, string usuarioNombre, string motivo)
        {
            string area = estadoOrigen == 2 || estadoOrigen == 6 ? "ANALISIS" : AreaEstado(estadoOrigen).ToUpperInvariant();
            return area + "(" + (usuarioNombre ?? string.Empty).Trim() + "): " + (motivo ?? string.Empty).Trim();
        }

        public static string MensajeVisible(string mensaje)
        {
            if (!string.IsNullOrEmpty(mensaje) && mensaje.StartsWith("Devuelto a ", StringComparison.OrdinalIgnoreCase))
            {
                int separador = mensaje.IndexOf(": ", StringComparison.Ordinal);
                if (separador >= 0) return mensaje.Substring(separador + 2);
            }
            return mensaje;
        }

        internal static Datos.GTCLIENTESSERVICIOS CargarVenta(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            return db.GTCLIENTESSERVICIOS.SqlQuery(@"SELECT * FROM dbo.GTCLIENTESSERVICIOS WITH (UPDLOCK,HOLDLOCK)
                WHERE sec=@venta", new SqlParameter("@venta", ventaId)).FirstOrDefault();
        }

        internal static void Registrar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId,
            int estadoOrigen, int estadoDestino, string movimiento, string motivo, int usuarioId)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("El motivo o mensaje de gestión es obligatorio.");
            if (db.Database.CurrentTransaction == null)
                throw new InvalidOperationException("El historial debe guardarse junto con el movimiento de la venta.");
            string tabla = movimiento == "OBSERVACION" ? "dbo.VentasObservacionesHistorial" : "dbo.VentasDevueltasHistorial";
            int registros = db.Database.ExecuteSqlCommand(@"
                INSERT " + tabla + @"
                    (VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
                SELECT V.sec,@movimiento,@origen,@destino,@etiqueta+'('+ISNULL(U.usu_nombre,'')+'): '+@motivo,U.usu_secuencial,
                       ISNULL(U.usu_nombre,''),ISNULL(T.descripcion,''),ISNULL(V.proceso,''),
                       ISNULL(C.nombreRazonSocial,''),ISNULL(S.descripcion,'')
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN Usuario U ON U.usu_secuencial=@usuario
                LEFT JOIN USUARIOTIPO T ON T.idTipoUsuario=U.tipoUsuario
                LEFT JOIN CLIENTES C ON C.codCliente=V.idCliente
                LEFT JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                WHERE V.sec=@venta;",
                new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId),
                new SqlParameter("@movimiento", movimiento), new SqlParameter("@origen", AreaEstado(estadoOrigen)),
                new SqlParameter("@destino", AreaEstado(estadoDestino)),
                new SqlParameter("@etiqueta", estadoOrigen == 2 || estadoOrigen == 6 ? "ANALISIS" : AreaEstado(estadoOrigen).ToUpperInvariant()),
                new SqlParameter("@motivo", motivo.Trim()));
            if (registros != 1) throw new InvalidOperationException("No se pudo registrar el historial de la venta.");
            Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId,
                movimiento == "OBSERVACION" ? "Observación registrada" : "Movimiento de servicio: " + movimiento + ", de " + AreaEstado(estadoOrigen) + " a " + AreaEstado(estadoDestino));
        }

        internal static bool PuedeConsultar(int usuarioId, int perfil)
        {
            if (perfil == 1) return true;
            const string consulta = @"SELECT COUNT(*) FROM MENU M
                WHERE LOWER(REPLACE(LTRIM(RTRIM(M.url)),'~/',''))='gestiontributaria/historialdevueltas.aspx'
                AND ((EXISTS (SELECT 1 FROM MENUACCESO WHERE mac_idUser=@usuario)
                      AND EXISTS (SELECT 1 FROM MENUACCESO WHERE mac_idUser=@usuario AND mac_idmenu=M.id))
                  OR (NOT EXISTS (SELECT 1 FROM MENUACCESO WHERE mac_idUser=@usuario)
                      AND EXISTS (SELECT 1 FROM PERFILES WHERE idPerfil=@perfil AND idMenu=M.id)))";
            using (var conexion = new SqlConnection(Cadena))
            using (var comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        internal static DataTable Consultar(int usuarioId, bool verTodo, string busqueda, string movimiento,
            DateTime? desde, DateTime? hasta, int pagina, int tamano, out int total, int ventaId = 0)
        {
            const string filtro = @" FROM (SELECT * FROM dbo.VentasDevueltasHistorial
                    UNION ALL SELECT * FROM dbo.VentasObservacionesHistorial) H
                WHERE (@verTodo=1 OR EXISTS (SELECT 1 FROM dbo.VentasDevueltasHistorial P
                       WHERE P.VentaId=H.VentaId AND P.UsuarioId=@usuario)
                    OR EXISTS(SELECT 1 FROM dbo.VentasObservacionesHistorial P WHERE P.VentaId=H.VentaId AND P.UsuarioId=@usuario)
                    OR EXISTS(SELECT 1 FROM GTCLIENTESSERVICIOS V WHERE V.sec=H.VentaId AND V.asignacionUsuario=@usuario)
                    OR EXISTS(SELECT 1 FROM GTFLUJOESTADO F WHERE F.idServicioFlujo=H.VentaId AND F.idReceptor=@usuario))
                  AND (@venta=0 OR H.VentaId=@venta)
                  AND H.Movimiento IN ('DEVOLUCION','RETORNO','OBSERVACION')
                  AND (@busqueda='' OR H.Proceso LIKE @patron OR H.Cliente LIKE @patron OR H.Servicio LIKE @patron
                       OR CONVERT(varchar(20),H.VentaId)=@busqueda)
                  AND (@movimiento='' OR H.Movimiento=@movimiento)
                  AND (@desde IS NULL OR H.Fecha>=@desde)
                  AND (@hasta IS NULL OR H.Fecha<DATEADD(DAY,1,@hasta))";
            using (var conexion = new SqlConnection(Cadena))
            using (var comando = new SqlCommand("SELECT COUNT(*)" + filtro + "; SELECT H.*" + filtro
                + " ORDER BY H.Fecha DESC,H.Id DESC,H.Movimiento OFFSET @inicio ROWS FETCH NEXT @tamano ROWS ONLY;", conexion))
            using (var adaptador = new SqlDataAdapter(comando))
            {
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@verTodo", SqlDbType.Bit).Value = verTodo;
                comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                comando.Parameters.Add("@busqueda", SqlDbType.NVarChar, 200).Value = (busqueda ?? string.Empty).Trim();
                comando.Parameters.Add("@patron", SqlDbType.NVarChar, 202).Value = "%" + (busqueda ?? string.Empty).Trim() + "%";
                comando.Parameters.Add("@movimiento", SqlDbType.VarChar, 12).Value = movimiento ?? string.Empty;
                comando.Parameters.Add("@desde", SqlDbType.Date).Value = desde.HasValue ? (object)desde.Value.Date : DBNull.Value;
                comando.Parameters.Add("@hasta", SqlDbType.Date).Value = hasta.HasValue ? (object)hasta.Value.Date : DBNull.Value;
                comando.Parameters.Add("@inicio", SqlDbType.Int).Value = checked(pagina * tamano);
                comando.Parameters.Add("@tamano", SqlDbType.Int).Value = tamano;
                var datos = new DataSet();
                adaptador.Fill(datos);
                total = Convert.ToInt32(datos.Tables[0].Rows[0][0]);
                return datos.Tables[1];
            }
        }
    }
}
