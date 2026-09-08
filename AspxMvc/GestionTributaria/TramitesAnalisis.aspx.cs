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
        }

        protected void btnConfirmarGestion_Click(object sender, EventArgs e)
        {
            int id;
            if (!int.TryParse(hdnTramiteGestionId.Value, out id))
            {
                LimpiarGestion();
                MostrarMensaje("El trámite seleccionado ya no está disponible.", true);
                return;
            }

            string observacion = (txtObservacion.Text ?? string.Empty).Trim();
            string numeroTramite = (txtNumeroTramite.Text ?? string.Empty).Trim();
            bool tramiteEnLinea = chkTramiteEnLinea.Checked;

            if (string.IsNullOrWhiteSpace(observacion))
            {
                MostrarMensajeModal("Ingrese una observación antes de gestionar el trámite.");
                return;
            }
            if (!chkTieneNumeroTramite.Checked || string.IsNullOrWhiteSpace(numeroTramite))
            {
                MostrarMensajeModal("Marque que el trámite cuenta con número SRI e ingréselo para enviarlo a Seguimiento de trámites.");
                return;
            }

            int clienteId;
            try
            {
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        try
                        {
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
                                if (resultado == null || resultado == DBNull.Value) throw new InvalidOperationException("El trámite ya no está disponible en análisis.");
                                clienteId = Convert.ToInt32(resultado);
                            }

                            if (!SincronizarSeguimiento(conexion, transaccion, id, numeroTramite, tramiteEnLinea))
                                throw new InvalidOperationException("No fue posible preparar el trámite para Seguimiento de trámites.");

                            using (SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE dbo.AnalisisOportunidadTramite
                                SET NumeroTramite=@numero,TramiteEnLinea=@tramiteEnLinea,Estado='EN_SEGUIMIENTO',FechaActualizacion=GETDATE()
                                WHERE Id=@id AND Estado='EN_ANALISIS'"))
                            {
                                actualizar.Parameters.AddWithValue("@numero", numeroTramite);
                                actualizar.Parameters.AddWithValue("@tramiteEnLinea", tramiteEnLinea);
                                actualizar.Parameters.AddWithValue("@id", id);
                                if (actualizar.ExecuteNonQuery() != 1) throw new InvalidOperationException("El trámite no pudo enviarse a seguimiento.");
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
                MostrarMensajeModal("No fue posible gestionar el trámite: " + ex.Message);
                return;
            }

            Cliente360ActividadService.Registrar(clienteId, UsuarioActual, "Gestión de trámite", "Proceso " + id + ". Número SRI: " + numeroTramite + (tramiteEnLinea ? ". Trámite en línea. " : ". Trámite normal. ") + observacion);
            Response.Redirect("Seguimiento.aspx");
        }

        private void AbrirGestion(int id)
        {
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                MostrarMensaje("Antes de usar esta sección, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            DataTable datos = Consultar(@"SELECT TOP 1 o.Id,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio
                FROM dbo.AnalisisOportunidadTramite o INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
                INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId WHERE o.Id=@id AND o.Estado='EN_ANALISIS'", new SqlParameter("@id", id));
            if (datos.Rows.Count == 0)
            {
                MostrarMensaje("El trámite ya no está disponible en análisis.", true);
                CargarListado();
                return;
            }

            hdnTramiteGestionId.Value = id.ToString();
            txtObservacion.Text = string.Empty;
            txtNumeroTramite.Text = string.Empty;
            chkTieneNumeroTramite.Checked = false;
            chkTramiteEnLinea.Checked = false;
            pnlNumeroTramite.CssClass = "ta-modal-number is-hidden";
            lblCasoGestion.Text = Server.HtmlEncode("Proceso " + id + " · " + Convert.ToString(datos.Rows[0]["Cliente"]) + " · " + Convert.ToString(datos.Rows[0]["Servicio"]));
            pnlGestion.Visible = true;
        }

        private bool SincronizarSeguimiento(SqlConnection conexion, SqlTransaction transaccion, int oportunidadId, string numeroTramite, bool tramiteEnLinea)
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
       @detalle='Periodo '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta),
       @fechaBase=ISNULL(o.FechaActualizacion,o.FechaCreacion)
FROM dbo.AnalisisOportunidadTramite o INNER JOIN dbo.CLIENTES c ON c.codCliente=o.ClienteId
INNER JOIN dbo.GTSERVICIOS s ON s.idServicio=o.ServicioId WHERE o.Id=@id AND o.Estado='EN_ANALISIS';

IF @cliente IS NULL BEGIN SELECT CAST(0 AS INT); RETURN; END;
SET @tasaSeguimiento=CASE WHEN @tasaOrigen IS NULL THEN NULL WHEN ABS(@tasaOrigen)>1 THEN @tasaOrigen/100.0 ELSE @tasaOrigen END;
SET @tasaExitoSeguimiento=CASE UPPER(LTRIM(RTRIM(ISNULL(@tipo,''))))
    WHEN 'DEVOLUCION IVA DISCAPACITADOS' THEN 0.95
    WHEN 'DEVOLUCION IVA TERCERA EDAD' THEN 0.95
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
        valorSolicitado=@valor,tasa=@tasaSeguimiento,tasaExito=COALESCE(@tasaExitoSeguimiento,tasaExito),tramiteNum=@numero,tramiteEnLinea=@tramiteEnLinea,estadoCrm='EN_SEGUIMIENTO',fechaActualizacion=GETDATE() WHERE idOportunidad=@id;
    DECLARE @existente INT=(SELECT TOP 1 sec FROM dbo.GTSEGUIMIENTOTRAMITES WHERE idOportunidad=@id ORDER BY sec DESC);
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@existente,'ACTUALIZACION','Trámite gestionado desde Trámites en análisis.');
    SELECT CAST(1 AS INT); RETURN;
END;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
    (idCliente,idServicio,idOportunidad,nombreRazonSocial,tipoTramite,detalle,valorSolicitado,tasa,tasaExito,fechaIngreso,tramiteNum,tramiteEnLinea,estadoCrm,fechaEstimadaVencimiento,mesAnioIngreso,fechaCreacion,fechaActualizacion)
VALUES
    (@cliente,@servicio,@id,@nombre,@tipo,@detalle,@valor,@tasaSeguimiento,@tasaExitoSeguimiento,@fechaBase,@numero,@tramiteEnLinea,'EN_SEGUIMIENTO',dbo.fn_GT_SumarDiasLaborables(@fechaBase,120),
     UPPER(LEFT(DATENAME(MONTH,@fechaBase),3))+' '+CONVERT(VARCHAR(4),YEAR(@fechaBase)),GETDATE(),GETDATE());
DECLARE @nuevo INT=CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@nuevo,'INGRESO','Trámite gestionado desde Trámites en análisis.');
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
                lblResultados.Text = "0 trámite(s) mostrado(s)";
                MostrarMensaje("Antes de usar esta sección, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            string filtro = (txtBuscar.Text ?? string.Empty).Trim();
            string consulta = @"SELECT o.Id,o.Id AS NumeroProceso,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,
                RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta) AS Periodo,
                CONVERT(VARCHAR(10),o.FechaIngreso,103) AS FechaIngreso,CONVERT(VARCHAR(10),o.FechaEntrega,103) AS FechaEntrega,
                ISNULL(o.ValorSolicitado,0) AS ValorSolicitado,ISNULL(o.Tasa,0) AS Tasa
                FROM dbo.AnalisisOportunidadTramite o INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
                INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId WHERE o.Estado='EN_ANALISIS'";
            SqlParameter parametro = null;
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
            lblResultados.Text = datos.Rows.Count + " trámite(s) mostrado(s)";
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
