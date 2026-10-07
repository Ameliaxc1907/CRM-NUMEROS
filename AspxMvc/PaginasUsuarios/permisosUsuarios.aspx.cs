using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Data;
namespace AspxMvc.PaginasUsuarios
{
    
    public partial class permisosUsuarios : System.Web.UI.Page
    {
        DataSet dataSetArbol;
        DataSet dataSetArbolVertical;
        string consulta;
        Clases.sqlMetodos sql = new Clases.sqlMetodos();
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("IngresoSistema.aspx");
            if (!IsPostBack)
            {
                // Dim sql As New sqlMetodos
                // Dim url As String = "HospUsuarios.aspx"
                // Session("url") = url
                // If sql.ValidaIngreso(url, Session("iduser")) = False Then
                // Response.Redirect("hisPrincipal.aspx")
                // Exit Sub
                // End If
                CrearDataSet();
                CrearNodosDelPadre(0, default);
                llena_usuarios(0);
            }
        }
        private void CrearNodosDelPadre(int indicePadre, TreeNode nodePadre)
        {
            DataView dataViewHijos;
            // Crear un DataView con los Nodos que dependen del Nodo padre pasado como parámetro.
            dataViewHijos = new DataView(dataSetArbol.Tables[0]);
            dataViewHijos.RowFilter = dataSetArbol.Tables[0].Columns["IdentificadorPadre"].ColumnName + " = " + indicePadre.ToString();
            // Agregar al TreeView los nodos Hijos que se han obtenido en el DataView.
            foreach (DataRowView dataRowCurrent in dataViewHijos)
            {
                var nuevoNodo = new TreeNode();
                nuevoNodo.Text = dataRowCurrent["NombreNodo"].ToString().Trim();
                nuevoNodo.Value = dataRowCurrent["id"].ToString();
                // si el parámetro nodoPadre es nulo es porque es la primera llamada, son los Nodos
                // del primer nivel que no dependen de otro nodo.
                if (nodePadre is null)
                {
                    TreeView1.Nodes.Add(nuevoNodo);
                }
                else
                {
                    // se añade el nuevo nodo al nodo padre.
                    nodePadre.ChildNodes.Add(nuevoNodo);
                }
                // Llamada recurrente al mismo método para agregar los Hijos del Nodo recién agregado.
                CrearNodosDelPadre(int.Parse(dataRowCurrent["IdentificadorNodo"].ToString()), nuevoNodo);
            }
        }
        private void CrearDataSet()
        {
            var sql = new Clases.sqlMetodos();
            string consulta;
            consulta = @"select descripcion as NombreNodo,id as IdentificadorNodo,
                CASE WHEN LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/historialdevueltas.aspx'
                     THEN 0 ELSE padrearbol END as IdentificadorPadre,id from menu order by id";
            dataSetArbol = sql.EjecutarConsulta(consulta,null);
        }
        public void llena_usuarios(int nhcl)
        {
            var sql = new Clases.sqlMetodos();
            string consulta;
            System.Data.DataSet dsdatos;
            string condicion = "";
            if (nhcl > 0)
            {
                condicion = " and usu_secuencial = " + nhcl + "";
            }
            consulta = "select usu_secuencial,usu_nombre from usuario where usu_estado='A' " + condicion + " order by usu_nombre";
            dsdatos = sql.EjecutarConsulta(consulta,null);
            if (dsdatos != null)
    {
                if (dsdatos.Tables[0].Rows.Count > 0)
                {
                    this.ListBox1.DataTextField = "usu_nombre";
                    this.ListBox1.DataValueField = "usu_secuencial";
                    this.ListBox1.DataSource = dsdatos.Tables[0];
                    this.ListBox1.DataBind();
                }
            }
        }

        protected void grabar_Click(object sender, EventArgs e)
        {
            string envio = "";
            string scriptext = "";
            int resultado;

            int i;
            var sql = new Clases.sqlMetodos();
            TreeNodeCollection activos = TreeView1.CheckedNodes;
            if (this.ListBox1.SelectedValue == "")
            {
                scriptext = "alert('Escoja Usuario');";
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
                return;
            }

            envio = "delete from menuacceso where  mac_iduser = " + this.ListBox1.SelectedValue + "";
            resultado = sql.EjecutarComando(envio,null);
            if (resultado != -1)
            {
                var loopTo = activos.Count - 1;
                for (i = 0; i <= loopTo; i++)
                {
                    envio = "insert into menuacceso values (" + activos[i].Value + "," + this.ListBox1.SelectedValue + ")";
                    resultado = sql.EjecutarComando(envio,null);
                    if (resultado < 0)
                    {
                        scriptext = "alert('" + sql.MensajeError.Replace("'", "-") + "');";
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
                        break;
                    }
                }

                if (resultado != -1)
                {
                    scriptext = "alert('Transacción Exitosa');";
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
                    limpiar();
                    return;
                }
            }
            else
            {
                scriptext = "alert('" + sql.MensajeError.Replace("'", "-") + "');";
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
            }
        }

        protected void TreeView1_SelectedNodeChanged(object sender, EventArgs e)
        {
            string consulta = "";
                 var sql = new Clases.sqlMetodos();
            limpiar();

            TreeNodeCollection nodes = TreeView1.Nodes;


            foreach (TreeNode n in nodes)
            {
                System.Data.DataSet dsdatos;
                consulta = "select mac_idMenu from menuacceso where mac_idmenu=" + n.Value + " and mac_iduser = " + ListBox1.SelectedValue + "";
                dsdatos = sql.EjecutarConsulta(consulta,null);
                if (dsdatos.Tables[0].Rows.Count > 0)
                {
                    n.Checked = true;
                }
                RecorrerNodos(n);
            }
        }
        private void RecorrerNodos(TreeNode treeNode)
        {
            try
            {
                foreach (TreeNode tn in treeNode.ChildNodes)
                {
                    System.Data.DataSet dsdatos;
                    consulta = "select mac_idMenu from menuacceso where mac_idMenu=" + tn.Value + " and mac_iduser = " + ListBox1.SelectedValue + "";
                    dsdatos = sql.EjecutarConsulta(consulta,null);
                    if (dsdatos.Tables[0].Rows.Count > 0)
                    {
                        tn.Checked = true;
                    }
                    RecorrerNodos(tn);
                }
            }
            catch (Exception ex)
            {
                // error
            }
        }
        public void limpiar()
        {

            TreeNodeCollection nodes = TreeView1.Nodes;
            foreach (TreeNode n in nodes)
            {
                n.Checked = false;
                RecorrerNodoslimpiar(n);
            }

        }
        private void RecorrerNodoslimpiar(TreeNode treeNode)
        {
            try
            {
                foreach (TreeNode tn in treeNode.ChildNodes)
                {
                    tn.Checked = false;
                    RecorrerNodoslimpiar(tn);
                }
            }
            catch (Exception ex)
            {
                // error
            }
        }

        protected void RadAutoCompleteBox1_EntryAdded(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            llena_usuarios(int.Parse(RadAutoCompleteBox1.Entries[0].Value));
        }

        protected void RadAutoCompleteBox1_EntryRemoved(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            llena_usuarios(0);
        }

        protected void ListBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            limpiar();
            DataSet dsdatos;
            try
            {
                TreeNodeCollection nodes = TreeView1.Nodes;
                foreach (TreeNode n in nodes)
                {
                    consulta = "select mac_idMenu from menuacceso where mac_idMenu=" + n.Value + " and mac_iduser = " + ListBox1.SelectedValue + "";
                    dsdatos = sql.EjecutarConsulta(consulta, null);
                    if (dsdatos.Tables[0].Rows.Count > 0)
                    {
                        n.Checked = true;
                    }
                    RecorrerNodos(n);
                }
            }
            catch (Exception ex)
            {
                // error
            }
        }
    }
}
