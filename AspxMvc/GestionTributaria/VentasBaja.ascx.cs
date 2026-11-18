using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class VentasBaja : UserControl
    {
        protected GridView gridBajas;
        protected Label lblResultado, lblPagina;
        protected Button btnAnterior, btnSiguiente;
        public string Cliente { get; set; }
        public int ClienteId { get; set; }
        public string Proceso { get; set; }
        public int ServicioId { get; set; }
        public string Servicio { get; set; }
        public bool UsarFechaRegistro { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        private int UsuarioId { get { return Convert.ToInt32(Session["userId"] ?? 0); } }
        private int Pagina
        {
            get { return (int)(ViewState["Pagina"] ?? 0); }
            set { ViewState["Pagina"] = Math.Max(0, value); }
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (!Visible) return;
            if (!BajaServicioAutorizacionService.PuedeGestionarVentasBaja(UsuarioId))
            {
                Visible = false;
                return;
            }
            string filtro = string.Join("|", ClienteId, Cliente, Proceso, ServicioId, Servicio, FechaDesde, FechaHasta);
            if (!string.Equals(filtro, Convert.ToString(ViewState["Filtro"]), StringComparison.Ordinal))
                Pagina = 0;
            ViewState["Filtro"] = filtro;
            int total;
            var tabla = BajaServicioAutorizacionService.ListarVentasBaja(UsuarioId, Cliente, Proceso,
                ServicioId, FechaDesde, FechaHasta, Pagina, 20, out total, ClienteId, Servicio, UsarFechaRegistro);
            if (tabla.Rows.Count == 0 && Pagina > 0)
            {
                Pagina = 0;
                tabla = BajaServicioAutorizacionService.ListarVentasBaja(UsuarioId, Cliente, Proceso,
                    ServicioId, FechaDesde, FechaHasta, Pagina, 20, out total, ClienteId, Servicio, UsarFechaRegistro);
            }
            gridBajas.DataSource = tabla;
            gridBajas.DataBind();
            btnAnterior.Enabled = Pagina > 0;
            btnSiguiente.Enabled = (Pagina + 1) * 20 < total;
            lblPagina.Text = " Página " + (Pagina + 1) + " · " + total + " servicios ";
        }

        protected void Reactivar_Command(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ReactivarVenta") return;
            int ventaId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out ventaId)) return;
            var resultado = BajaServicioAutorizacionService.ReactivarVenta(ventaId, UsuarioId);
            lblResultado.Text = Server.HtmlEncode(resultado.Mensaje);
        }

        protected void Anterior_Click(object sender, EventArgs e) { Pagina--; }
        protected void Siguiente_Click(object sender, EventArgs e) { Pagina++; }
    }
}
