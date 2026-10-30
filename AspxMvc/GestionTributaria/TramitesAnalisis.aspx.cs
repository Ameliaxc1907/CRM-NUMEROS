using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class TramitesAnalisis : Page
    {
        protected global::System.Web.UI.WebControls.HyperLink lnkIrOrdenesAceptadas;

        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private int UsuarioActual
        {
            get { int usuario; return int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) CargarListado();
        }

        protected void btnBuscar_Click(object sender, EventArgs e) { CargarListado(); }

        protected void btnLimpiarBusqueda_Click(object sender, EventArgs e)
        {
            txtBuscar.Text = string.Empty;
            CargarListado();
        }

        protected void gvTramites_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "AbrirGestion") return;
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
            AbrirGestion(id);
        }

        protected void btnCancelarGestion_Click(object sender, EventArgs e)
        {
            LimpiarGestion();
            CargarListado();
        }

        protected void btnGuardarObservacion_Click(object sender, EventArgs e)
        {
            int id;
            if (!ObtenerIdGestion(out id)) return;

            string observacion = (txtObservacion.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(observacion))
            {
                MostrarMensajeModal("Escriba la observación que desea guardar.");
                return;
            }

            try
            {
                AsegurarEstructuraGestion();
                using (SqlConnection conexion = new SqlConnection(connectionString))
                using (SqlCommand comando = new SqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM dbo.AnalisisOportunidadTramite WHERE Id=@tramite AND Estado='EN_ANALISIS')
    THROW 51041, 'El trámite ya no está disponible en análisis.', 1;
INSERT INTO dbo.AnalisisOportunidadTramiteObservacion
    (OportunidadId,Observacion,Estado,UsuarioRegistroId,FechaRegistro)
VALUES (@tramite,@observacion,'PENDIENTE',@usuario,GETDATE());", conexion))
                {
                    comando.Parameters.AddWithValue("@tramite", id);
                    comando.Parameters.AddWithValue("@observacion", observacion);
                    comando.Parameters.AddWithValue("@usuario", UsuarioActual > 0 ? (object)UsuarioActual : DBNull.Value);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }

                txtObservacion.Text = string.Empty;
                CargarObservaciones(id);
                MostrarMensaje("Observación guardada. El caso permanece en análisis.", false);
            }
            catch (Exception ex)
            {
                MostrarMensajeModal("No fue posible guardar la observación: " + ex.Message);
            }
        }

        protected void gvObservaciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CompletarObservacion" && e.CommandName != "ReabrirObservacion") return;

            int idGestion;
            int idObservacion;
            if (!ObtenerIdGestion(out idGestion) || !int.TryParse(Convert.ToString(e.CommandArgument), out idObservacion)) return;

            bool completar = e.CommandName == "CompletarObservacion";
            try
            {
                AsegurarEstructuraGestion();
                using (SqlConnection conexion = new SqlConnection(connectionString))
                using (SqlCommand comando = new SqlCommand(@"
UPDATE dbo.AnalisisOportunidadTramiteObservacion
SET Estado=@estado,
    FechaCompletada=CASE WHEN @completar=1 THEN GETDATE() ELSE NULL END,
    UsuarioCompletaId=CASE WHEN @completar=1 THEN @usuario ELSE NULL END
WHERE Id=@id AND OportunidadId=@tramite;", conexion))
                {
                    comando.Parameters.AddWithValue("@estado", completar ? "COMPLETADA" : "PENDIENTE");
                    comando.Parameters.AddWithValue("@completar", completar);
                    comando.Parameters.AddWithValue("@usuario", UsuarioActual > 0 ? (object)UsuarioActual : DBNull.Value);
                    comando.Parameters.AddWithValue("@id", idObservacion);
                    comando.Parameters.AddWithValue("@tramite", idGestion);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }

                CargarObservaciones(idGestion);
                MostrarMensaje(completar ? "Observación marcada como completada." : "Observación reabierta como pendiente.", false);
            }
            catch (Exception ex)
            {
                MostrarMensajeModal("No fue posible actualizar la observación: " + ex.Message);
            }
        }

        protected void btnConfirmarGestion_Click(object sender, EventArgs e)
        {
            int id;
            if (!ObtenerIdGestion(out id)) return;

            string numeroTramite = (txtNumeroTramite.Text ?? string.Empty).Trim();
            bool tramiteEnLinea = chkTramiteEnLinea.Checked;

            if (!chkTieneNumeroTramite.Checked || string.IsNullOrWhiteSpace(numeroTramite))
            {
                MostrarMensajeModal("Ingrese el número de trámite SRI antes de enviarlo a Seguimiento de trámites.");
                return;
            }

            int clienteId;
            try
            {
                AsegurarEstructuraGestion();
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand pendientes = CrearComando(conexion, transaccion, @"
SELECT COUNT(*) FROM dbo.AnalisisOportunidadTramiteObservacion
WHERE OportunidadId=@id AND Estado='PENDIENTE';"))
                            {
                                pendientes.Parameters.AddWithValue("@id", id);
                                if (Convert.ToInt32(pendientes.ExecuteScalar()) > 0)
                                    throw new InvalidOperationException("Aún existen observaciones pendientes. Complételas antes de enviar el caso a Seguimiento.");
                            }

                            using (SqlCommand verificarEstructura = CrearComando(conexion, transaccion, @"
SELECT CASE WHEN COL_LENGTH('dbo.AnalisisOportunidadTramite','TramiteEnLinea') IS NOT NULL
             AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tramiteEnLinea') IS NOT NULL
            THEN 1 ELSE 0 END"))
                            {
                                if (Convert.ToInt32(verificarEstructura.ExecuteScalar()) != 1)
                                    throw new InvalidOperationException("Falta ejecutar la migración 20260902_005_tramite_en_linea.sql.");
                            }

                            using (SqlCommand consultar = CrearComando(conexion, transaccion, "SELECT ClienteId FROM dbo.AnalisisOportunidadTramite WHERE Id=@id AND Estado='EN_ANALISIS'"))
                            {
                                consultar.Parameters.AddWithValue("@id", id);
                                object resultado = consultar.ExecuteScalar();
                                if (resultado == null || resultado == DBNull.Value)
                                    throw new InvalidOperationException("El trámite ya no está disponible en análisis.");
                                clienteId = Convert.ToInt32(resultado);
                            }

                            if (!SincronizarSeguimiento(conexion, transaccion, id, numeroTramite, tramiteEnLinea))
                                throw new InvalidOperationException("No fue posible preparar el trámite para Seguimiento de trámites.");

                            using (SqlCommand actualizar = CrearComando(conexion, transaccion, @"
UPDATE dbo.AnalisisOportunidadTramite
SET NumeroTramite=@numero,TramiteEnLinea=@tramiteEnLinea,Estado='EN_SEGUIMIENTO',FechaActualizacion=GETDATE()
WHERE Id=@id AND Estado='EN_ANALISIS'"))
                            {
                                actualizar.Parameters.AddWithValue("@numero", numeroTramite);
                                actualizar.Parameters.AddWithValue("@tramiteEnLinea", tramiteEnLinea);
                                actualizar.Parameters.AddWithValue("@id", id);
                                if (actualizar.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("El trámite no pudo enviarse a seguimiento.");
                            }

                            transaccion.Commit();
                        }
                        catch
                        {
                            transaccion.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensajeModal("No fue posible finalizar la gestión: " + ex.Message);
                CargarObservaciones(id);
                return;
            }

            Cliente360ActividadService.Registrar(clienteId, UsuarioActual, "Gestión de trámite",
                "Proceso " + id + ". Revisión completada. Número SRI: " + numeroTramite +
                (tramiteEnLinea ? ". Trámite en línea." : ". Trámite normal."));
            Response.Redirect("Seguimiento.aspx");
        }

        private void AbrirGestion(int id)
        {
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                MostrarMensaje("Antes de usar esta sección, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            try { AsegurarEstructuraGestion(); }
            catch (Exception ex)
            {
                MostrarMensaje("No se pudo preparar el repositorio de observaciones: " + ex.Message, true);
                return;
            }

            DataTable datos = Consultar(@"
SELECT TOP 1 o.Id,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,o.NumeroTramite,
       ISNULL(o.TramiteEnLinea,0) AS TramiteEnLinea
FROM dbo.AnalisisOportunidadTramite o
INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId
WHERE o.Id=@id AND o.Estado='EN_ANALISIS'", new SqlParameter("@id", id));

            if (datos.Rows.Count == 0)
            {
                MostrarMensaje("El trámite ya no está disponible en análisis.", true);
                CargarListado();
                return;
            }

            hdnTramiteGestionId.Value = id.ToString();
            txtObservacion.Text = string.Empty;
            txtNumeroTramite.Text = Convert.ToString(datos.Rows[0]["NumeroTramite"]);
            chkTieneNumeroTramite.Checked = !string.IsNullOrWhiteSpace(txtNumeroTramite.Text);
            chkTramiteEnLinea.Checked = Convert.ToBoolean(datos.Rows[0]["TramiteEnLinea"]);
            pnlNumeroTramite.CssClass = chkTieneNumeroTramite.Checked ? "ta-modal-number" : "ta-modal-number is-hidden";
            lblCasoGestion.Text = Server.HtmlEncode("Proceso " + id + " · " + Convert.ToString(datos.Rows[0]["Cliente"]) + " · " + Convert.ToString(datos.Rows[0]["Servicio"]));
            pnlGestion.Visible = true;
            CargarObservaciones(id);
        }

        private void CargarObservaciones(int oportunidadId)
        {
            AsegurarEstructuraGestion();
            DataTable datos = Consultar(@"
SELECT Id,Observacion,Estado,
       CONVERT(VARCHAR(16),FechaRegistro,103)+' '+CONVERT(VARCHAR(5),FechaRegistro,108) AS FechaRegistro,
       CASE WHEN FechaCompletada IS NULL THEN '' ELSE CONVERT(VARCHAR(16),FechaCompletada,103)+' '+CONVERT(VARCHAR(5),FechaCompletada,108) END AS FechaCompletada
FROM dbo.AnalisisOportunidadTramiteObservacion
WHERE OportunidadId=@id
ORDER BY CASE WHEN Estado='PENDIENTE' THEN 0 ELSE 1 END, Id DESC", new SqlParameter("@id", oportunidadId));

            gvObservaciones.DataSource = datos;
            gvObservaciones.DataBind();

            int pendientes = 0;
            int completadas = 0;
            foreach (DataRow fila in datos.Rows)
            {
                if (Convert.ToString(fila["Estado"]) == "COMPLETADA") completadas++;
                else pendientes++;
            }

            lblResumenObservaciones.Text = pendientes + " pendiente(s) · " + completadas + " completada(s)";
            lblEstadoCierre.Text = pendientes == 0
                ? "Sin observaciones pendientes. Puede ingresar el número SRI y finalizar."
                : "Faltan resolver " + pendientes + " observación(es).";
            btnConfirmarGestion.Enabled = pendientes == 0;
            btnConfirmarGestion.ToolTip = pendientes == 0 ? string.Empty : "Complete todas las observaciones pendientes antes de enviar.";
            pnlGestion.Visible = true;
        }

        internal static bool SincronizarSeguimiento(SqlConnection conexion, SqlTransaction transaccion, int oportunidadId, string numeroTramite, bool tramiteEnLinea)
        {
            using (SqlCommand verificar = CrearComando(conexion, transaccion, @"SELECT CASE WHEN OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITES',N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITESLOG',N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.fn_GT_SumarDiasLaborables',N'FN') IS NOT NULL
                AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tramiteEnLinea') IS NOT NULL
                AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tasa') IS NOT NULL
                AND COL_LENGTH('dbo.GTSEGUIMIENTOTRAMITES','tasaExito') IS NOT NULL THEN 1 ELSE 0 END"))
            {
                if (Convert.ToInt32(verificar.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("La estructura de Seguimiento de trámites no está completa. Ejecute el script de seguimiento correspondiente.");
            }

            using (SqlCommand sincronizar = CrearComando(conexion, transaccion, @"
DECLARE @cliente INT,@servicio INT,@valor DECIMAL(18,2),@tasaOrigen DECIMAL(18,6),@tasaSeguimiento DECIMAL(18,6),@tasaExitoSeguimiento DECIMAL(18,6),@nombre NVARCHAR(250),@tipo NVARCHAR(250),@detalle NVARCHAR(MAX),@fechaBase DATETIME;
SELECT @cliente=o.ClienteId,@servicio=o.ServicioId,@valor=ISNULL(o.ValorSolicitado,0),@tasaOrigen=o.Tasa,@nombre=c.nombreRazonSocial,@tipo=s.descripcion,
       @detalle='Periodo '+CASE WHEN o.AnioDesde BETWEEN 1900 AND 2200 AND o.AnioDesde=o.AnioHasta THEN CONVERT(VARCHAR(4),o.AnioDesde)
                               ELSE RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta) END,
       @fechaBase=ISNULL(o.FechaActualizacion,o.FechaCreacion)
FROM dbo.AnalisisOportunidadTramite o INNER JOIN dbo.CLIENTES c ON c.codCliente=o.ClienteId
INNER JOIN dbo.GTSERVICIOS s ON s.idServicio=o.ServicioId WHERE o.Id=@id AND o.Estado='EN_ANALISIS';

IF @cliente IS NULL BEGIN SELECT CAST(0 AS INT); RETURN; END;
SET @tasaSeguimiento=CASE WHEN @tasaOrigen IS NULL THEN NULL WHEN ABS(@tasaOrigen)>1 THEN @tasaOrigen/100.0 ELSE @tasaOrigen END;
SET @tasaExitoSeguimiento=CASE UPPER(LTRIM(RTRIM(ISNULL(@tipo,''))))
    WHEN 'DEVOLUCION IVA DISCAPACITADOS' THEN 0.95
    WHEN 'DEVOLUCION IVA TERCERA EDAD' THEN 0.95
    WHEN 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS' THEN 0.85
    WHEN 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES' THEN 0.85
    WHEN 'RECLAMO DE IVA EMPRESAS' THEN 0.85
    WHEN 'RECLAMO DE IVA NATURALES' THEN 0.85
    WHEN 'RECLAMO DE RENTA EMPRESAS' THEN 0.85
    WHEN 'RECLAMO DE RENTA NATURALES' THEN 0.85
    ELSE NULL END;
IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WHERE tramiteNum=@numero AND activo=1 AND ISNULL(idOportunidad,0)<>@id)
    THROW 51021, 'El número de trámite ya está asociado a otro registro activo de Seguimiento.', 1;

IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WHERE idOportunidad=@id)
BEGIN
    UPDATE dbo.GTSEGUIMIENTOTRAMITES SET idCliente=@cliente,idServicio=@servicio,nombreRazonSocial=@nombre,tipoTramite=@tipo,detalle=@detalle,
        valorSolicitado=@valor,tasa=@tasaSeguimiento,tasaExito=COALESCE(@tasaExitoSeguimiento,tasaExito),tramiteNum=@numero,tramiteEnLinea=@tramiteEnLinea,estadoCrm='EN_SEGUIMIENTO',activo=1,fechaActualizacion=GETDATE() WHERE idOportunidad=@id;
    DECLARE @existente INT=(SELECT TOP 1 sec FROM dbo.GTSEGUIMIENTOTRAMITES WHERE idOportunidad=@id ORDER BY sec DESC);
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@existente,'ACTUALIZACION','Trámite enviado desde Gestión de análisis después de resolver pendientes.');
    SELECT CAST(1 AS INT); RETURN;
END;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
    (idCliente,idServicio,idOportunidad,nombreRazonSocial,tipoTramite,detalle,valorSolicitado,tasa,tasaExito,fechaIngreso,tramiteNum,tramiteEnLinea,estadoCrm,fechaEstimadaVencimiento,mesAnioIngreso,fechaCreacion,fechaActualizacion)
VALUES
    (@cliente,@servicio,@id,@nombre,@tipo,@detalle,@valor,@tasaSeguimiento,@tasaExitoSeguimiento,@fechaBase,@numero,@tramiteEnLinea,'EN_SEGUIMIENTO',dbo.fn_GT_SumarDiasLaborables(@fechaBase,120),
     UPPER(LEFT(DATENAME(MONTH,@fechaBase),3))+' '+CONVERT(VARCHAR(4),YEAR(@fechaBase)),GETDATE(),GETDATE());
DECLARE @nuevo INT=CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@nuevo,'INGRESO','Trámite enviado desde Gestión de análisis después de resolver pendientes.');
SELECT CAST(1 AS INT);"))
            {
                sincronizar.Parameters.AddWithValue("@id", oportunidadId);
                sincronizar.Parameters.AddWithValue("@numero", numeroTramite);
                sincronizar.Parameters.AddWithValue("@tramiteEnLinea", tramiteEnLinea);
                object resultado = sincronizar.ExecuteScalar();
                return resultado != null && resultado != DBNull.Value && Convert.ToInt32(resultado) == 1;
            }
        }

        private void CargarListado()
        {
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                gvTramites.DataSource = null;
                gvTramites.DataBind();
                lblResultados.Text = "0 orden(es) mostrada(s)";
                MostrarMensaje("Antes de usar esta sección, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            try { AsegurarEstructuraGestion(); }
            catch { }

            string filtro = (txtBuscar.Text ?? string.Empty).Trim();
            string consulta = @"
SELECT o.Id,o.Id AS NumeroProceso,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,
       CASE
         WHEN o.AnioDesde BETWEEN 1900 AND 2200 AND o.AnioDesde=o.AnioHasta THEN CONVERT(VARCHAR(4),o.AnioDesde)
         WHEN o.AnioDesde BETWEEN 1900 AND 2200 AND o.AnioHasta BETWEEN 1900 AND 2200
              THEN RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta)
         ELSE CONVERT(VARCHAR(4),YEAR(o.FechaIngreso))
       END AS Periodo,
       CONVERT(VARCHAR(10),o.FechaIngreso,103) AS FechaIngreso,CONVERT(VARCHAR(10),o.FechaEntrega,103) AS FechaEntrega,
       ISNULL(o.ValorSolicitado,0) AS ValorSolicitado,ISNULL(o.Tasa,0) AS Tasa,
       CASE WHEN OBJECT_ID(N'dbo.AnalisisOportunidadTramiteObservacion',N'U') IS NULL THEN 0
            ELSE (SELECT COUNT(*) FROM dbo.AnalisisOportunidadTramiteObservacion x WHERE x.OportunidadId=o.Id AND x.Estado='PENDIENTE') END AS Pendientes
FROM dbo.AnalisisOportunidadTramite o
INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId
WHERE o.Estado='EN_ANALISIS'";

            SqlParameter parametro = null;
            if (OrdenesDevolucionesGestionService.EstructuraDisponible())
                consulta += " AND NOT EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES OD JOIN dbo.GTOrdenDevolucionGestion GD ON GD.OrdenId=OD.Id WHERE OD.VentaId=o.VentaId)";
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                consulta += @" AND (c.nombreRazonSocial LIKE @filtro OR s.descripcion LIKE @filtro OR CONVERT(VARCHAR(20),o.Id) LIKE @filtro
                    OR CONVERT(VARCHAR(4),o.AnioDesde) LIKE @filtro OR CONVERT(VARCHAR(4),o.AnioHasta) LIKE @filtro)";
                parametro = new SqlParameter("@filtro", "%" + filtro + "%");
            }
            consulta += " ORDER BY o.Id DESC";

            DataTable datos = Consultar(consulta, parametro);
            gvTramites.DataSource = datos;
            gvTramites.DataBind();
            lblResultados.Text = datos.Rows.Count + " orden(es) mostrada(s)";
        }

        private void AsegurarEstructuraGestion()
        {
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(@"
IF OBJECT_ID(N'dbo.AnalisisOportunidadTramiteObservacion',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AnalisisOportunidadTramiteObservacion
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AnalisisOportunidadTramiteObservacion PRIMARY KEY,
        OportunidadId INT NOT NULL,
        Observacion NVARCHAR(2000) NOT NULL,
        Estado VARCHAR(20) NOT NULL CONSTRAINT DF_AnalisisOportunidadTramiteObservacion_Estado DEFAULT('PENDIENTE'),
        UsuarioRegistroId INT NULL,
        UsuarioCompletaId INT NULL,
        FechaRegistro DATETIME NOT NULL CONSTRAINT DF_AnalisisOportunidadTramiteObservacion_Fecha DEFAULT(GETDATE()),
        FechaCompletada DATETIME NULL,
        CONSTRAINT FK_AnalisisOportunidadTramiteObservacion_Oportunidad FOREIGN KEY(OportunidadId) REFERENCES dbo.AnalisisOportunidadTramite(Id)
    );
    CREATE INDEX IX_AnalisisOportunidadTramiteObservacion_Caso ON dbo.AnalisisOportunidadTramiteObservacion(OportunidadId,Estado,Id DESC);
END", conexion))
            {
                conexion.Open();
                comando.ExecuteNonQuery();
            }
        }

        private bool ObtenerIdGestion(out int id)
        {
            lnkIrOrdenesAceptadas.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas");
            if (int.TryParse(hdnTramiteGestionId.Value, out id))
            {
                DataTable caso = Consultar("SELECT ISNULL(VentaId,0) AS VentaId FROM dbo.AnalisisOportunidadTramite WHERE Id=@id", new SqlParameter("@id", id));
                if (caso.Rows.Count > 0)
                {
                    int ventaId = Convert.ToInt32(caso.Rows[0]["VentaId"]);
                    if (OrdenesDevolucionesGestionService.EsGestionada(ventaId))
                    {
                        pnlGestion.Visible = false;
                        lnkIrOrdenesAceptadas.NavigateUrl = ResolveUrl("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ventaId);
                        MostrarMensaje("Continúe esta devolución desde Órdenes Aceptadas.", true);
                        return false;
                    }
                }
                return true;
            }
            LimpiarGestion();
            MostrarMensaje("El trámite seleccionado ya no está disponible.", true);
            return false;
        }

        private DataTable Consultar(string consulta, SqlParameter parametro)
        {
            DataTable tabla = new DataTable();
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametro != null) comando.Parameters.Add(parametro);
                adaptador.Fill(tabla);
            }
            return tabla;
        }

        private static SqlCommand CrearComando(SqlConnection conexion, SqlTransaction transaccion, string texto)
        {
            return new SqlCommand(texto, conexion, transaccion);
        }

        private void LimpiarGestion()
        {
            hdnTramiteGestionId.Value = string.Empty;
            txtObservacion.Text = string.Empty;
            txtNumeroTramite.Text = string.Empty;
            chkTieneNumeroTramite.Checked = false;
            chkTramiteEnLinea.Checked = false;
            pnlNumeroTramite.CssClass = "ta-modal-number is-hidden";
            gvObservaciones.DataSource = null;
            gvObservaciones.DataBind();
            pnlGestion.Visible = false;
        }

        private void MostrarMensajeModal(string texto)
        {
            pnlGestion.Visible = true;
            pnlNumeroTramite.CssClass = chkTieneNumeroTramite.Checked ? "ta-modal-number" : "ta-modal-number is-hidden";
            MostrarMensaje(texto, true);
        }

        private void MostrarMensaje(string texto, bool error)
        {
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "ta-message " + (error ? "error" : "ok");
            lblMensaje.Text = Server.HtmlEncode(texto);
        }
    }
}
