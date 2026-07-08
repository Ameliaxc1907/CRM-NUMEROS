using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    [Serializable]
    public class GrupoServicio
    {
        public int IdServicio { get; set; }
        public string NombreServicio { get; set; }
        public decimal ValorPorMovimiento { get; set; }
        public List<TarifaDetalle> Detalles { get; set; } = new List<TarifaDetalle>();
    }
    [Serializable]
    public class TarifaDetalle
    {
        public string Periodicidad { get; set; }
        public int Movimientos { get; set; }
        public decimal Tarifa { get; set; }
    }

    public partial class GTVALORESSERVICIOS : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        private List<GrupoServicio> ListaMaestra
        {
            get { return ViewState["ListaMaestra"] as List<GrupoServicio> ?? new List<GrupoServicio>(); }
            set { ViewState["ListaMaestra"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarCombos();
                cargaPeriodicidad();
                cargaTipoServicio();
                cargaServicios();
            }
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicioLinea.DataSource = db.GTSERVICIOSLINEA.ToList();
                ddlServicioLinea.DataTextField = "descripcion";
                ddlServicioLinea.DataValueField = "idLinea";
                ddlServicioLinea.DataBind();
                ddlServicioLinea.Items.Insert(0, "Seleccione un tipo");
            }
        }
        void cargaServicios()
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idServicioLinea = ddlServicioLinea.SelectedValue;
                ddlServicio.DataSource = db.GTSERVICIOS.Where(a => a.linea == idServicioLinea).ToList();
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idServicio";
                ddlServicio.DataBind();
                ddlServicio.Items.Insert(0, "Selecciones un servicio");
            }
        }
        void cargaPeriodicidad()
        {
            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                ddlPeriodicidad.DataSource = sql.EjecutarConsulta("select * from GTIVAPERIODICIDAD", null).Tables[0];
                ddlPeriodicidad.DataTextField = "descripcion";
                ddlPeriodicidad.DataValueField = "idPeriodicidad";
                ddlPeriodicidad.DataBind();
            }
            catch
            {

            }
        }
        protected void btnRegistrar_Click(object sender, EventArgs e)
        {
            var lista = ListaMaestra;
            int idServ = int.Parse(ddlServicio.SelectedValue);

            // 1. Buscar si el servicio ya existe en la lista de Grids
            var grupo = lista.FirstOrDefault(x => x.IdServicio == idServ);

            if (grupo == null)
            {
                // Si no existe, creamos un nuevo encabezado de servicio
                grupo = new GrupoServicio
                {
                    IdServicio = idServ,
                    NombreServicio = ddlServicio.SelectedItem.Text,
                    ValorPorMovimiento = decimal.Parse(txtValorMov.Text)
                };
                lista.Add(grupo);
            }

            // 2. Agregar el detalle (la fila de la tabla)
            grupo.Detalles.Add(new TarifaDetalle
            {
                Periodicidad = ddlPeriodicidad.SelectedItem.Text,
                Movimientos = int.Parse(txtMovimientos.Text),
                Tarifa = decimal.Parse(txtTarifa.Text)
            });

            ListaMaestra = lista;
            ActualizarRepeater();
        }

        private void ActualizarRepeater()
        {
            rptServicios.DataSource = ListaMaestra;
            rptServicios.DataBind();
        }

        protected void rptServicios_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
            {
                // Buscamos el GridView interno y le pasamos los detalles de ese servicio específico
                var grupo = (GrupoServicio)e.Item.DataItem;
                GridView gv = (GridView)e.Item.FindControl("gvDetalleTarifas");
                gv.DataSource = grupo.Detalles;
                gv.DataBind();
            }
        }

        private void CargarCombos()
        {
            // Aquí llenas ddlServicio y ddlPeriodicidad desde tu BD (gtServicios y gtPeriodicidad)
        }

        protected void ddlServicioLinea_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                cargaServicios();
            }
            catch (Exception ex)
            {
                string err = ex.Message;
            }
        }

        protected void txtMovMin_TextChanged(object sender, EventArgs e)
        {
            try
            {
                if (v.validaNumInt(txtMovimientos.Text) < v.validaNumInt(txtMovMin.Text))
                {
                    txtTarifa.Text = (v.validaNumInt(txtMovMin.Text) * v.validaNum(txtValorMov.Text)).ToString();
                }
                else
                {
                    txtTarifa.Text = (v.validaNumInt(txtMovimientos.Text) * v.validaNum(txtValorMov.Text)).ToString();
                }

            }
            catch
            {

            }

        }
    }
}
