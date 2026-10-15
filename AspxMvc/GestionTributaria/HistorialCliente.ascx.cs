using System;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class HistorialCliente : UserControl
    {
        protected Panel pnlHistorial;
        protected System.Web.UI.HtmlControls.HtmlGenericControl ordenes;
        protected Label lblTitulo, lblCliente, lblMensaje;
        protected GridView gvCompras, gvCorreos;
        protected Button btnSincronizar;
        private int ClienteId { get { return Convert.ToInt32(ViewState["ClienteId"] ?? 0); } }
        private int UsuarioId { get { return Convert.ToInt32(Session["userId"] ?? 0); } }

        protected void Page_Load(object sender, EventArgs e)
        {
            var manager = ScriptManager.GetCurrent(Page);
            if (manager != null) manager.RegisterPostBackControl(gvCorreos);
        }

        public void Mostrar(int ventaId, bool compras)
        {
            if (UsuarioId <= 0) return;
            var datos = ClienteCorreoService.Consultar(@"SELECT V.idCliente,C.nombreRazonSocial FROM GTCLIENTESSERVICIOS V
                INNER JOIN CLIENTES C ON C.codCliente=V.idCliente WHERE V.sec=@venta AND V.estado<>'ELIMINADO'",
                new SqlParameter("@venta", ventaId));
            if (datos.Rows.Count != 1) return;
            ViewState["ClienteId"] = Convert.ToInt32(datos.Rows[0]["idCliente"]);
            lblCliente.Text = HttpUtility.HtmlEncode(Convert.ToString(datos.Rows[0]["nombreRazonSocial"]).ToUpperInvariant());
            lblTitulo.Text = compras ? "Historial del cliente" : "Historial de correos del cliente";
            lblMensaje.Text = string.Empty;
            pnlHistorial.Visible = true;
            ordenes.Visible = gvCompras.Visible = compras;
            gvCorreos.Visible = btnSincronizar.Visible = true;
            gvCorreos.PageIndex = 0;
            if (compras) { CargarCompras(); CargarCorreos(); }
            else Sincronizar(this, EventArgs.Empty);
        }

        private void CargarCompras()
        {
            var compras = ClienteCorreoService.Consultar(@"SELECT V.proceso AS Proceso,V.fechaRegistro AS Fecha,S.descripcion AS Servicio,
                V.Detalle,ISNULL(V.total,0) AS Total,ISNULL(E.descripcion,V.estado) AS Estado
                FROM GTCLIENTESSERVICIOS V INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                LEFT JOIN GTESTADOPROCESO E ON E.idEstadoProc=V.estadoProceso
                WHERE V.idCliente=@cliente AND S.descripcion COLLATE Latin1_General_CI_AI LIKE '%PAQUETE%FACTURACION%'
                    AND V.estado NOT IN ('ELIMINADO','COTIZACION') AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                ORDER BY V.sec DESC", new SqlParameter("@cliente", ClienteId));
            foreach (DataRow compra in compras.Rows)
                compra["Detalle"] = FacturacionElectronicaFlujoService.DetalleVisible(Convert.ToString(compra["Detalle"]));
            gvCompras.DataSource = compras;
            gvCompras.DataBind();
        }

        private void CargarCorreos()
        {
            var cantidad = ClienteCorreoService.Consultar("SELECT COUNT(*) AS Total FROM dbo.ClienteCorreoHistorial WHERE ClienteId=@cliente",
                new SqlParameter("@cliente", ClienteId));
            gvCorreos.VirtualItemCount = Convert.ToInt32(cantidad.Rows[0]["Total"]);
            gvCorreos.PageIndex = Math.Min(gvCorreos.PageIndex, Math.Max(0, (gvCorreos.VirtualItemCount - 1) / gvCorreos.PageSize));
            gvCorreos.DataSource = ClienteCorreoService.Consultar(@"SELECT Id,Fecha,CASE Tipo WHEN 'EMAIL_IN' THEN 'Recibido' ELSE 'Enviado' END AS Tipo,
                Estado,Remitente,Destinatarios,Asunto,Mensaje,Adjuntos,CopiadoEnEnviados FROM dbo.ClienteCorreoHistorial
                WHERE ClienteId=@cliente ORDER BY Fecha DESC,Id DESC OFFSET @desde ROWS FETCH NEXT @tamano ROWS ONLY",
                new SqlParameter("@cliente", ClienteId), new SqlParameter("@desde", gvCorreos.PageIndex * gvCorreos.PageSize),
                new SqlParameter("@tamano", gvCorreos.PageSize));
            gvCorreos.DataBind();
        }

        protected void Sincronizar(object sender, EventArgs e)
        {
            if (UsuarioId <= 0 || ClienteId <= 0) return;
            try { int recibidos = ClienteCorreoService.Sincronizar(UsuarioId, ClienteId); lblMensaje.Text = recibidos + " respuestas nuevas incorporadas."; }
            catch (InvalidOperationException ex) { lblMensaje.Text = HttpUtility.HtmlEncode(ex.Message); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Error sincronizando correo del cliente ({0}).", ex.GetType().Name);
                lblMensaje.Text = "No se pudo sincronizar su buzón. Revise la configuración IMAP de su cuenta.";
            }
            try { CargarCorreos(); }
            catch (SqlException) { lblMensaje.Text = "El historial de correos requiere aplicar la actualización de base de datos."; }
        }

        protected void Cerrar(object sender, EventArgs e) { pnlHistorial.Visible = false; }
        protected void Paginar(object sender, GridViewPageEventArgs e) { gvCorreos.PageIndex = e.NewPageIndex; CargarCorreos(); }

        protected void Descargar(object sender, GridViewCommandEventArgs e)
        {
            long id;
            if (UsuarioId <= 0 || ClienteId <= 0 || e.CommandName != "Correo" || !long.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
            var correo = ClienteCorreoService.Consultar("SELECT ContenidoMime FROM dbo.ClienteCorreoHistorial WHERE Id=@id AND ClienteId=@cliente",
                new SqlParameter("@id", id), new SqlParameter("@cliente", ClienteId));
            if (correo.Rows.Count != 1) return;
            Response.Clear();
            Response.ContentType = "message/rfc822";
            Response.AddHeader("Content-Disposition", "attachment; filename=correo-" + id + ".eml");
            Response.BinaryWrite((byte[])correo.Rows[0][0]);
            Response.End();
        }
    }
}
