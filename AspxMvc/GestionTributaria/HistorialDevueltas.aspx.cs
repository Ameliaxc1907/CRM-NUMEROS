using System;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class HistorialDevueltas : Page
    {
        protected TextBox Busqueda, Desde, Hasta;
        protected DropDownList Movimiento;
        protected Label Alcance, Mensaje;
        protected RadGrid Historial;
        private int Usuario { get { return Convert.ToInt32(Session["userId"]); } }
        private bool VerTodo { get { return Convert.ToInt32(Session["tipouser"]) == 1; } }

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!HistorialDevueltasService.PuedeConsultar(Usuario, Convert.ToInt32(Session["tipouser"])))
                throw new HttpException(403, "Su perfil no tiene acceso al historial de devoluciones.");
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Alcance.Text = VerTodo ? "Consulta de todo el historial." : "Historial de las ventas en cuyos movimientos ha participado.";
        }

        protected void Consultar_Click(object sender, EventArgs e)
        {
            Historial.CurrentPageIndex = 0;
            Historial.Rebind();
        }

        protected void Limpiar_Click(object sender, EventArgs e)
        {
            Busqueda.Text = Desde.Text = Hasta.Text = string.Empty;
            Movimiento.SelectedIndex = 0;
            Consultar_Click(sender, e);
        }

        private static DateTime? Fecha(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            DateTime fecha;
            if (!DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)
                || fecha.Year < 1900 || fecha.Year >= 9999)
                throw new InvalidOperationException("Ingrese una fecha válida.");
            return fecha;
        }

        protected void Historial_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            try
            {
                DateTime? desde = Fecha(Desde.Text), hasta = Fecha(Hasta.Text);
                if (desde.HasValue && hasta.HasValue && desde > hasta)
                    throw new InvalidOperationException("La fecha Desde no puede ser posterior a Hasta.");
                int total;
                Historial.DataSource = HistorialDevueltasService.Consultar(Usuario, VerTodo, Busqueda.Text,
                    Movimiento.SelectedValue, desde, hasta, Historial.CurrentPageIndex, Historial.PageSize, out total);
                Historial.VirtualItemCount = total;
                Mensaje.Text = total + " movimientos encontrados.";
            }
            catch (InvalidOperationException ex)
            {
                Mensaje.Text = Server.HtmlEncode(ex.Message);
                Historial.DataSource = new DataTable();
                Historial.VirtualItemCount = 0;
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("HistorialDevueltas: {0}", ex);
                Mensaje.Text = "No se pudo consultar el historial. Verifique la conexión y la instalación del historial de devoluciones.";
                Historial.DataSource = new DataTable();
                Historial.VirtualItemCount = 0;
            }
        }
    }
}
