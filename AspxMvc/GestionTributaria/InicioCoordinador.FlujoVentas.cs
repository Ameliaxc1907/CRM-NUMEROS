using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class InicioCoordinador
    {
        protected override void OnPreRender(EventArgs e)
        {
            CargarExcepcionesSinAnticipo();
            base.OnPreRender(e);
        }

        private void CargarExcepcionesSinAnticipo()
        {
            int idUsuario = Session["userId"] == null ? 0 : Convert.ToInt32(Session["userId"]);
            int tipoUsuario = Session["tipouser"] == null ? 0 : Convert.ToInt32(Session["tipouser"]);
            if (!VentasFlujoService.PuedeResolverExcepcionSinAnticipo(idUsuario, tipoUsuario))
            {
                RadGrid2.DataSource = new DataTable();
                RadGrid2.DataBind();
                return;
            }

            string consulta = @"
                SELECT S.sec, F.sec AS COD, C.nombreRazonSocial AS CLIENTE, SV.descripcion AS SERVICIO,
                       F.fechaEmisor AS FECHA, F.mensajeEmisor, F.mensajeReceptor,
                       ISNULL(U.usu_nombre,'') AS VENDEDOR, F.respuestaLeido,
                       S.observacionCoordinador, S.estadoAprobado,
                       ISNULL(UR.usu_nombre,'') AS RecibidoPor,F.emisorLeido,F.idEmisor,F.idReceptor,
                       CONVERT(varchar,S.fechaVenta,103) AS fechaVenta,F.atendido,
                       ISNULL((SELECT descripcion FROM gtCONDICIONES WHERE idCondicion=S.condicionesPago),'') AS condicionesPago,
                       ISNULL(S.acuerdoPago,'') AS acuerdopago,ISNULL(S.Detalle,'') AS DETALLE
                FROM GTCLIENTESSERVICIOS S
                INNER JOIN GTSERVICIOS SV ON SV.idServicio=S.idServicio
                INNER JOIN CLIENTES C ON C.codCliente=S.idCliente
                INNER JOIN GTFLUJOESTADO F ON F.idServicioFlujo=S.sec AND F.origen='VENTAS'
                LEFT JOIN Usuario U ON U.usu_secuencial=F.idEmisor
                LEFT JOIN Usuario UR ON UR.usu_secuencial=F.idReceptor
                WHERE F.idReceptor=" + idUsuario + @"
                  AND TRY_CONVERT(int, S.condicionesPago)=3
                  AND S.estado IN ('COORDINADORC','COORDINADOR_RECHAZADO')
                ORDER BY F.fechaEmisor DESC,F.sec DESC";
            DataSet datos = new Clases.sqlMetodos().EjecutarConsulta(consulta, null);
            RadGrid2.DataSource = datos.Tables.Count > 0 ? datos.Tables[0] : new DataTable();
            RadGrid2.DataBind();
        }

        protected void RadGrid2_FlujoVentas_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;
            if (e.CommandName != "Editar")
            {
                RadGrid2_ItemCommand(sender, e);
                return;
            }

            DropDownList estado = item.FindControl("ddlEstadoServicio") as DropDownList;
            TextBox motivo = item.FindControl("txtMotivoNegado") as TextBox;
            if (estado == null || estado.SelectedValue == "PENDIENTE")
                return;

            bool aprobar = estado.SelectedValue == "APROBADO";
            string observacion = motivo == null ? string.Empty : motivo.Text.Trim();
            if (!aprobar && string.IsNullOrWhiteSpace(observacion))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "motivoExcepcion", "alert('Ingrese el motivo del rechazo.');", true);
                return;
            }

            int idVenta = Convert.ToInt32(item["sec"].Text);
            int idUsuario = Convert.ToInt32(Session["userId"]);
            int tipoUsuario = Convert.ToInt32(Session["tipouser"]);
            if (!VentasFlujoService.ResolverVentaSinAnticipo(idVenta, aprobar, observacion, idUsuario, tipoUsuario))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "coordinadorExclusivo", "alert('Solo un coordinador comercial activo puede resolver esta solicitud.');", true);
                return;
            }

            CargarExcepcionesSinAnticipo();
            string mensaje = aprobar
                ? "Venta aprobada y enviada al flujo correspondiente."
                : "Venta rechazada por el coordinador comercial.";
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "decisionCoordinador", "alert('" + mensaje + "');", true);
        }
    }
}
