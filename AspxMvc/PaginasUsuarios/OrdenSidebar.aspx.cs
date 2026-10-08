using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.PaginasUsuarios
{
    public partial class OrdenSidebar : Page
    {
        protected DropDownList Perfil, Modulo, Grupo;
        protected ListBox Elementos;
        protected Label Mensaje;
        protected Button Subir, Bajar, Guardar, Restaurar;

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (Convert.ToString(Session["tipouser"]) != "1")
                throw new System.Web.HttpException(403, "Solo el administrador puede ordenar los menús por perfil.");
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            Mensaje.Text = string.Empty;
            if (!IsPostBack) Ejecutar(() =>
            {
                var sql = new sqlMetodos();
                var perfiles = sql.EjecutarConsulta("SELECT idTipoUsuario, descripcion FROM USUARIOTIPO WHERE estado='true' ORDER BY descripcion", null).Tables[0];
                if (!perfiles.Columns.Contains("idTipoUsuario")) throw new InvalidOperationException("No se pudieron cargar los perfiles.");
                Perfil.DataSource = perfiles;
                Perfil.DataTextField = "descripcion";
                Perfil.DataValueField = "idTipoUsuario";
                Perfil.DataBind();
                CargarModulos();
            });
        }

        private IEnumerable<DataRow> Menus()
        {
            int perfil;
            return int.TryParse(Perfil.SelectedValue, out perfil)
                ? SidebarOrden.ObtenerMenus(perfil).AsEnumerable() : Enumerable.Empty<DataRow>();
        }

        private static string Padre(DataRow fila)
        {
            string padre = Convert.ToString(fila["padre"]).Trim();
            return padre == "0" ? string.Empty : padre;
        }

        private void CargarModulos()
        {
            Modulo.Items.Clear();
            foreach (string modulo in Menus().Where(f => !SidebarOrden.EsCliente360(f)).Select(f => Convert.ToString(f["tipo"]).Trim()).Distinct().OrderBy(m => m))
                Modulo.Items.Add(new ListItem(modulo, modulo));
            if (Modulo.Items.Count == 0) Modulo.Items.Add(new ListItem("GENERAL", "GENERAL"));
            CargarGrupos();
        }

        private void CargarGrupos()
        {
            Grupo.Items.Clear();
            var menus = MenusModulo().ToList();
            bool soloServicioCliente = EsExperticia && menus.Count(f => Padre(f) == string.Empty) == 1
                && menus.Any(f => Padre(f) == string.Empty && Convert.ToString(f["descripcion"]) == "SERVICIO AL CLIENTE");
            if (!soloServicioCliente) Grupo.Items.Add(new ListItem("Elementos principales", string.Empty));
            var padres = new HashSet<string>(menus.Select(Padre));
            var porId = menus.ToDictionary(f => Convert.ToString(f["id"]));
            foreach (var fila in menus.OrderBy(f => Convert.ToString(f["descripcion"])))
            {
                string id = Convert.ToString(fila["id"]);
                if (!padres.Contains(id)) continue;
                string nombre = Convert.ToString(fila["descripcion"]);
                string padre = Padre(fila);
                var vistos = new HashSet<string> { id };
                while (porId.ContainsKey(padre) && vistos.Add(padre))
                {
                    nombre = Convert.ToString(porId[padre]["descripcion"]) + " / " + nombre;
                    padre = Padre(porId[padre]);
                }
                Grupo.Items.Add(new ListItem(nombre, id));
            }
            CargarElementos();
        }

        private IEnumerable<DataRow> MenusGrupo()
        {
            return MenusModulo().Where(f => Padre(f) == Grupo.SelectedValue);
        }

        private IEnumerable<DataRow> MenusModulo()
        {
            int perfil;
            if (!int.TryParse(Perfil.SelectedValue, out perfil)) return Enumerable.Empty<DataRow>();
            DataTable catalogo = SidebarOrden.ObtenerMenus(perfil);
            DataTable modulo = catalogo.Clone();
            foreach (DataRow fila in catalogo.Rows)
                if (PerteneceAlModulo(fila)) modulo.ImportRow(fila);
            foreach (DataRow fila in modulo.Rows)
                if (SidebarOrden.EsCliente360(fila)) fila["padre"] = DBNull.Value;
            if (perfil == 1) modulo = SidebarOrden.FiltrarPorModulo(modulo, Modulo.SelectedValue);
            if (EsExperticia) SidebarOrden.AgruparServicioCliente(modulo);
            return modulo.AsEnumerable();
        }

        private bool EsExperticia
        {
            get { return string.Equals(Modulo.SelectedValue, "EXPERTICIA", StringComparison.OrdinalIgnoreCase); }
        }

        private bool PerteneceAlModulo(DataRow fila)
        {
            if (SidebarOrden.EsCliente360(fila)) return true;
            if (Perfil.SelectedValue == "1" && SidebarOrden.EsHistorialDevueltas(fila)
                && new[] { "COMERCIAL", "ANALISIS", "EXPERTICIA", "COBRANZA" }.Contains(Modulo.SelectedValue.ToUpperInvariant()))
                return true;
            if (string.Equals(Convert.ToString(fila["tipo"]).Trim(), Modulo.SelectedValue, StringComparison.OrdinalIgnoreCase))
                return true;

            // El sidebar comercial incluye Ventas Devueltas aunque esté registrado en Experticia.
            return string.Equals(Modulo.SelectedValue, "COMERCIAL", StringComparison.OrdinalIgnoreCase)
                && string.Equals(Convert.ToString(fila["descripcion"]).Trim(), "VENTAS DEVUELTAS", StringComparison.OrdinalIgnoreCase);
        }

        private void CargarElementos()
        {
            Elementos.Items.Clear();
            int perfil;
            if (!int.TryParse(Perfil.SelectedValue, out perfil)) return;
            var orden = SidebarOrden.ObtenerOrden(perfil);
            foreach (var fila in MenusGrupo().OrderBy(f => orden.ContainsKey(Convert.ToInt32(f["id"])) ? orden[Convert.ToInt32(f["id"])] : int.MaxValue)
                .ThenBy(f => EsExperticia ? SidebarOrden.PosicionServicioCliente(f) : Convert.ToInt32(f["id"])))
                Elementos.Items.Add(new ListItem(Convert.ToString(fila["descripcion"]), Convert.ToString(fila["id"])));
            if (Elementos.Items.Count > 0) Elementos.SelectedIndex = 0;
        }

        protected void CambiarPerfil(object sender, EventArgs e) { Ejecutar(CargarModulos); }
        protected void CambiarModulo(object sender, EventArgs e) { Ejecutar(CargarGrupos); }
        protected void CambiarGrupo(object sender, EventArgs e) { Ejecutar(CargarElementos); }

        protected void Mover(object sender, EventArgs e)
        {
            int origen = Elementos.SelectedIndex;
            int destino = origen + int.Parse(((Button)sender).CommandArgument);
            if (origen < 0 || destino < 0 || destino >= Elementos.Items.Count) return;
            var item = Elementos.Items[origen];
            Elementos.Items.RemoveAt(origen);
            Elementos.Items.Insert(destino, item);
            Elementos.SelectedIndex = destino;
            Mensaje.Text = "Orden modificado. Pulse Guardar orden del grupo para aplicarlo.";
        }

        protected void GuardarOrden(object sender, EventArgs e) { Ejecutar(() => Persistir(false)); }
        protected void RestaurarOrden(object sender, EventArgs e) { Ejecutar(() => Persistir(true)); }

        private void Persistir(bool restaurar)
        {
            int perfil = int.Parse(Perfil.SelectedValue);
            var sql = new sqlMetodos();
            var activo = sql.EjecutarConsulta("SELECT idTipoUsuario FROM USUARIOTIPO WHERE idTipoUsuario=@perfil AND estado='true'",
                new[] { new SqlParameter("@perfil", SqlDbType.Int) { Value = perfil } }).Tables[0];
            if (activo.Rows.Count != 1) throw new InvalidOperationException("El perfil ya no está activo.");
            var ids = Elementos.Items.Cast<ListItem>().Select(i => int.Parse(i.Value)).ToList();
            var permitidos = new HashSet<int>(MenusGrupo().Select(f => Convert.ToInt32(f["id"])));
            if (ids.Count != ids.Distinct().Count() || !permitidos.SetEquals(ids))
                throw new InvalidOperationException("Los permisos cambiaron. Seleccione nuevamente el perfil antes de guardar.");
            if (ids.Count == 0) { Mensaje.Text = "Este grupo no contiene elementos."; return; }
            SidebarOrden.Guardar(perfil, ids, restaurar);
            CargarElementos();
            Mensaje.Text = restaurar ? "Orden personalizado del grupo eliminado." : "Orden del grupo guardado.";
        }

        private void Ejecutar(Action accion)
        {
            try { accion(); }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("OrdenSidebar: {0}", ex);
                Mensaje.Text = "No se pudo acceder al orden del sidebar. Verifique la conexión y que se haya aplicado el script 20261005_001_sidebar_orden_perfil.sql.";
            }
            catch (InvalidOperationException ex) { Mensaje.Text = Server.HtmlEncode(ex.Message); }
        }
    }
}
