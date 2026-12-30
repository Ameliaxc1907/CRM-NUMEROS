using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class AsientosContables : System.Web.UI.Page
    {
        public string MensajeCssClass = "alert-info";

        private List<LineaAsientoDto> LineasEdicion
        {
            get
            {
                if (ViewState["LineasEdicion"] == null)
                {
                    ViewState["LineasEdicion"] = new List<LineaAsientoDto>();
                }
                return (List<LineaAsientoDto>)ViewState["LineasEdicion"];
            }
            set
            {
                ViewState["LineasEdicion"] = value;
            }
        }

        private List<CuentaSimple> CuentasCache
        {
            get
            {
                if (ViewState["CuentasCache"] == null)
                {
                    var list = new List<CuentaSimple>();
                    using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                    {
                        cn.Open();
                        string sql = "SELECT codigo, cuenta FROM CONTPLANCUENTAS WHERE estado = 1 AND fuente = 'PLAN_NUMEROS' ORDER BY codigo";
                        using (var cmd = new SqlCommand(sql, cn))
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string c = dr["codigo"].ToString().Trim();
                                string n = dr["cuenta"].ToString().Trim();
                                list.Add(new CuentaSimple { Codigo = c, Descripcion = c + " - " + n });
                            }
                        }
                    }
                    ViewState["CuentasCache"] = list;
                }
                return (List<CuentaSimple>)ViewState["CuentasCache"];
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                txtFiltroDesde.Text = new DateTime(DateTime.Today.Year, 1, 1).ToString("yyyy-MM-dd");
                txtFiltroHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
                BuscarAsientos();
            }
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            BuscarAsientos();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtFiltroDesde.Text = new DateTime(DateTime.Today.Year, 1, 1).ToString("yyyy-MM-dd");
            txtFiltroHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
            txtFiltroNum.Text = "";
            ddlFiltroOrigen.SelectedIndex = 0;
            ddlFiltroTipo.SelectedIndex = 0;
            txtFiltroRuc.Text = "";
            ddlFiltroEstado.SelectedIndex = 0;
            BuscarAsientos();
        }

        private void BuscarAsientos()
        {
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    using (var cmd = new SqlCommand())
                    {
                        cmd.Connection = cn;
                        string sql = @"
                            SELECT 
                                numAsiento,
                                MIN(fecha) as fecha,
                                MAX(origen) as origen,
                                MAX(tipo) as tipo,
                                MAX(ruc) as ruc,
                                MAX(descripcion) as descripcion,
                                SUM(ISNULL(debe, 0)) as totalDebe,
                                SUM(ISNULL(haber, 0)) as totalHaber,
                                CAST(MAX(CASE WHEN estado = 1 THEN 1 ELSE 0 END) AS bit) as estado,
                                CAST(MAX(CASE WHEN cerrado = 1 THEN 1 ELSE 0 END) AS bit) as cerrado
                            FROM CONTASIENTOS
                            WHERE 1 = 1 ";

                        if (DateTime.TryParse(txtFiltroDesde.Text, out DateTime dVal))
                        {
                            sql += " AND fecha >= @desde";
                            cmd.Parameters.Add("@desde", SqlDbType.Date).Value = dVal.Date;
                        }
                        if (DateTime.TryParse(txtFiltroHasta.Text, out DateTime hVal))
                        {
                            sql += " AND fecha <= @hasta";
                            cmd.Parameters.Add("@hasta", SqlDbType.Date).Value = hVal.Date;
                        }
                        if (!string.IsNullOrWhiteSpace(txtFiltroNum.Text))
                        {
                            sql += " AND numAsiento = @num";
                            cmd.Parameters.Add("@num", SqlDbType.NVarChar, 50).Value = txtFiltroNum.Text.Trim();
                        }
                        if (!string.IsNullOrWhiteSpace(ddlFiltroOrigen.SelectedValue))
                        {
                            sql += " AND origen = @origen";
                            cmd.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = ddlFiltroOrigen.SelectedValue;
                        }
                        if (!string.IsNullOrWhiteSpace(ddlFiltroTipo.SelectedValue))
                        {
                            sql += " AND tipo = @tipo";
                            cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = ddlFiltroTipo.SelectedValue;
                        }
                        if (!string.IsNullOrWhiteSpace(txtFiltroRuc.Text))
                        {
                            sql += " AND (ruc LIKE @q OR descripcion LIKE @q)";
                            cmd.Parameters.Add("@q", SqlDbType.NVarChar, 200).Value = "%" + txtFiltroRuc.Text.Trim() + "%";
                        }
                        if (!string.IsNullOrWhiteSpace(ddlFiltroEstado.SelectedValue))
                        {
                            sql += " AND estado = @estado";
                            cmd.Parameters.Add("@estado", SqlDbType.Bit).Value = ddlFiltroEstado.SelectedValue == "1";
                        }

                        sql += " GROUP BY numAsiento ORDER BY TRY_CAST(numAsiento AS int) DESC";
                        cmd.CommandText = sql;

                        DataTable dt = new DataTable();
                        using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);

                        gvAsientos.DataSource = dt;
                        gvAsientos.DataBind();
                        lblTotalRegistros.Text = dt.Rows.Count.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al buscar asientos: " + ex.Message, false);
            }
        }

        protected void gvAsientos_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string numAsiento = e.CommandArgument != null ? e.CommandArgument.ToString() : "";
            if (string.IsNullOrWhiteSpace(numAsiento)) return;

            if (e.CommandName == "VerDetalle")
            {
                VerDetalleAsiento(numAsiento);
            }
            else if (e.CommandName == "Modificar")
            {
                CargarAsientoParaEditar(numAsiento);
            }
            else if (e.CommandName == "Reversar")
            {
                int idUser = 0;
                if (Session["userId"] != null) int.TryParse(Session["userId"].ToString(), out idUser);

                string res = ContabilidadTributariaService.ReversarAsiento(numAsiento, idUser, "Reversión solicitada por usuario");
                if (res.StartsWith("OK:"))
                {
                    string nuevoNum = res.Substring(3);
                    MostrarMensaje(string.Format("Asiento #{0} reversado exitosamente. Se generó el contra-asiento #{1}.", numAsiento, nuevoNum), true);
                    BuscarAsientos();
                }
                else
                {
                    MostrarMensaje(res, false);
                }
            }
            else if (e.CommandName == "Eliminar")
            {
                string res = ContabilidadTributariaService.EliminarAsiento(numAsiento);
                if (res == "OK")
                {
                    MostrarMensaje(string.Format("Asiento #{0} eliminado/anulado correctamente.", numAsiento), true);
                    BuscarAsientos();
                }
                else
                {
                    MostrarMensaje(res, false);
                }
            }
        }

        private void VerDetalleAsiento(string numAsiento)
        {
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    string sql = @"SELECT cuenta, movimientoTexto, descripcion, debe, haber, fecha, origen, tipo, ruc, observacion
                                   FROM CONTASIENTOS WHERE numAsiento = @num ORDER BY sec";
                    DataTable dt = new DataTable();
                    using (var cmd = new SqlCommand(sql, cn))
                    {
                        cmd.Parameters.AddWithValue("@num", numAsiento);
                        using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
                    }

                    if (dt.Rows.Count > 0)
                    {
                        lblDetalleNumAsiento.Text = numAsiento;
                        var r0 = dt.Rows[0];
                        lblDetalleFecha.Text = r0["fecha"] != DBNull.Value ? Convert.ToDateTime(r0["fecha"]).ToString("dd/MM/yyyy") : "";
                        lblDetalleOrigen.Text = r0["origen"].ToString();
                        lblDetalleTipo.Text = r0["tipo"].ToString();
                        lblDetalleRuc.Text = r0["ruc"].ToString();
                        lblDetalleGlosa.Text = r0["descripcion"].ToString();
                        lblDetalleObs.Text = r0["observacion"] != DBNull.Value ? r0["observacion"].ToString() : "";

                        decimal sDebe = 0;
                        decimal sHaber = 0;
                        foreach (DataRow r in dt.Rows)
                        {
                            sDebe += r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0;
                            sHaber += r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0;
                        }
                        lblVerTotalDebe.Text = sDebe.ToString("N2");
                        lblVerTotalHaber.Text = sHaber.ToString("N2");

                        gvDetalleLineas.DataSource = dt;
                        gvDetalleLineas.DataBind();
                        pnlModalDetalle.Visible = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al consultar detalle del asiento: " + ex.Message, false);
            }
        }

        protected void btnCerrarDetalle_Click(object sender, EventArgs e)
        {
            pnlModalDetalle.Visible = false;
        }

        #region Creación / Modificación de Asiento Manual

        protected void btnNuevoAsiento_Click(object sender, EventArgs e)
        {
            lblTituloModal.Text = "Nuevo Asiento Contable Manual";
            txtModalNumAsiento.Text = "";
            txtModalFecha.Text = DateTime.Today.ToString("yyyy-MM-dd");
            txtModalRuc.Text = "";
            txtModalConcepto.Text = "";

            var lineas = new List<LineaAsientoDto>
            {
                new LineaAsientoDto { Cuenta = "1.1.1.1.1", Descripcion = "", Debe = 0, Haber = 0 },
                new LineaAsientoDto { Cuenta = "4.1.2.1", Descripcion = "", Debe = 0, Haber = 0 }
            };
            LineasEdicion = lineas;
            EnlazarLineasEdicion();
            pnlModalEdicion.Visible = true;
        }

        private void CargarAsientoParaEditar(string numAsiento)
        {
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    string sql = "SELECT * FROM CONTASIENTOS WHERE numAsiento = @num ORDER BY sec";
                    DataTable dt = new DataTable();
                    using (var cmd = new SqlCommand(sql, cn))
                    {
                        cmd.Parameters.AddWithValue("@num", numAsiento);
                        using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
                    }

                    if (dt.Rows.Count > 0)
                    {
                        lblTituloModal.Text = "Modificar Asiento Contable #" + numAsiento;
                        txtModalNumAsiento.Text = numAsiento;
                        var r0 = dt.Rows[0];
                        txtModalFecha.Text = r0["fecha"] != DBNull.Value ? Convert.ToDateTime(r0["fecha"]).ToString("yyyy-MM-dd") : DateTime.Today.ToString("yyyy-MM-dd");
                        txtModalRuc.Text = r0["ruc"] != DBNull.Value ? r0["ruc"].ToString() : "";
                        txtModalConcepto.Text = r0["descripcion"] != DBNull.Value ? r0["descripcion"].ToString() : "";

                        var lineas = new List<LineaAsientoDto>();
                        foreach (DataRow r in dt.Rows)
                        {
                            lineas.Add(new LineaAsientoDto
                            {
                                Sec = Convert.ToInt32(r["sec"]),
                                Cuenta = r["cuenta"] != DBNull.Value ? r["cuenta"].ToString().Trim() : "",
                                Descripcion = r["descripcion"] != DBNull.Value ? r["descripcion"].ToString() : "",
                                Debe = r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0,
                                Haber = r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0
                            });
                        }
                        LineasEdicion = lineas;
                        EnlazarLineasEdicion();
                        pnlModalEdicion.Visible = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cargar asiento para edición: " + ex.Message, false);
            }
        }

        private void EnlazarLineasEdicion()
        {
            gvLineasModal.DataSource = LineasEdicion;
            gvLineasModal.DataBind();
            CalcularCuadreModal();
        }

        protected void gvLineasModal_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                DropDownList ddl = e.Row.FindControl("ddlCuentaFila") as DropDownList;
                HiddenField hf = e.Row.FindControl("hfCuentaFila") as HiddenField;

                if (ddl != null)
                {
                    ddl.DataSource = CuentasCache;
                    ddl.DataTextField = "Descripcion";
                    ddl.DataValueField = "Codigo";
                    ddl.DataBind();

                    string cta = hf != null ? hf.Value.Trim() : "";
                    if (ddl.Items.FindByValue(cta) != null)
                    {
                        ddl.SelectedValue = cta;
                    }
                    else if (!string.IsNullOrWhiteSpace(cta))
                    {
                        ddl.Items.Insert(0, new ListItem(cta, cta));
                        ddl.SelectedIndex = 0;
                    }
                }
            }
        }

        protected void btnAgregarFila_Click(object sender, EventArgs e)
        {
            GuardarEstadoLineasDesdeUI();
            var lineas = LineasEdicion;
            lineas.Add(new LineaAsientoDto { Cuenta = "1.1.1.1.1", Descripcion = txtModalConcepto.Text, Debe = 0, Haber = 0 });
            LineasEdicion = lineas;
            EnlazarLineasEdicion();
        }

        protected void gvLineasModal_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "QuitarFila")
            {
                GuardarEstadoLineasDesdeUI();
                int idx = Convert.ToInt32(e.CommandArgument);
                var lineas = LineasEdicion;
                if (idx >= 0 && idx < lineas.Count && lineas.Count > 2)
                {
                    lineas.RemoveAt(idx);
                    LineasEdicion = lineas;
                    EnlazarLineasEdicion();
                }
                else
                {
                    MostrarMensaje("Un asiento contable debe tener al menos dos líneas.", false);
                }
            }
        }

        private void GuardarEstadoLineasDesdeUI()
        {
            var lineas = new List<LineaAsientoDto>();
            foreach (GridViewRow row in gvLineasModal.Rows)
            {
                if (row.RowType == DataControlRowType.DataRow)
                {
                    DropDownList ddl = row.FindControl("ddlCuentaFila") as DropDownList;
                    TextBox txtDesc = row.FindControl("txtDescFila") as TextBox;
                    TextBox txtDebe = row.FindControl("txtDebeFila") as TextBox;
                    TextBox txtHaber = row.FindControl("txtHaberFila") as TextBox;

                    decimal debe = 0;
                    decimal haber = 0;
                    if (txtDebe != null) decimal.TryParse(txtDebe.Text.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out debe);
                    if (txtHaber != null) decimal.TryParse(txtHaber.Text.Replace(",", "."), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out haber);

                    lineas.Add(new LineaAsientoDto
                    {
                        Cuenta = ddl != null ? ddl.SelectedValue : "",
                        Descripcion = txtDesc != null ? txtDesc.Text : "",
                        Debe = debe,
                        Haber = haber
                    });
                }
            }
            LineasEdicion = lineas;
        }

        protected void btnCalcularCuadre_Click(object sender, EventArgs e)
        {
            GuardarEstadoLineasDesdeUI();
            EnlazarLineasEdicion();
        }

        private void CalcularCuadreModal()
        {
            decimal sumDebe = Math.Round(LineasEdicion.Sum(l => l.Debe), 2);
            decimal sumHaber = Math.Round(LineasEdicion.Sum(l => l.Haber), 2);
            decimal diff = Math.Round(Math.Abs(sumDebe - sumHaber), 2);

            lblModalTotalDebe.Text = sumDebe.ToString("N2");
            lblModalTotalHaber.Text = sumHaber.ToString("N2");
            lblDiferencia.InnerText = diff.ToString("N2");

            if (diff == 0 && sumDebe > 0)
            {
                lblDiferencia.Attributes["class"] = "diff-balanced";
                btnGuardarAsiento.Enabled = true;
            }
            else
            {
                lblDiferencia.Attributes["class"] = "diff-unbalanced";
            }
        }

        protected void btnGuardarAsiento_Click(object sender, EventArgs e)
        {
            try
            {
                GuardarEstadoLineasDesdeUI();
                DateTime fecha = DateTime.Today;
                if (!DateTime.TryParse(txtModalFecha.Text, out fecha))
                {
                    MostrarMensaje("Ingrese una fecha válida para el asiento.", false);
                    return;
                }

                string concepto = txtModalConcepto.Text.Trim();
                if (string.IsNullOrWhiteSpace(concepto))
                {
                    MostrarMensaje("Ingrese un concepto o glosa general para el asiento.", false);
                    return;
                }

                int? idUser = null;
                if (Session["userId"] != null && int.TryParse(Session["userId"].ToString(), out int uVal)) idUser = uVal;

                string numExistente = txtModalNumAsiento.Text.Trim();
                string res = ContabilidadTributariaService.GuardarAsientoManual(numExistente, fecha, concepto, txtModalRuc.Text.Trim(), LineasEdicion, idUser);

                if (res.StartsWith("OK:"))
                {
                    string num = res.Substring(3);
                    pnlModalEdicion.Visible = false;
                    MostrarMensaje(string.Format("Asiento #{0} guardado exitosamente.", num), true);
                    BuscarAsientos();
                }
                else
                {
                    MostrarMensaje(res, false);
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al guardar asiento: " + ex.Message, false);
            }
        }

        protected void btnCerrarModal_Click(object sender, EventArgs e)
        {
            pnlModalEdicion.Visible = false;
        }

        #endregion

        private void MostrarMensaje(string texto, bool exito)
        {
            pnlMensaje.Visible = true;
            lblMensaje.Text = texto;
            MensajeCssClass = exito ? "alert-success" : "alert-error";
        }

        [Serializable]
        public class CuentaSimple
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
        }
    }
}
