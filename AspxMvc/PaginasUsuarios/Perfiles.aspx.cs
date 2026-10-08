using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.PaginasUsuarios
{
    public partial class Perfiles : System.Web.UI.Page
    {
        protected HyperLink OrdenSidebarLink;
        DataSet dataSetArbol;
        DataSet dataSetArbolVertical;
        string consulta;
        Clases.sqlMetodos sql = new Clases.sqlMetodos();
        protected void Page_Load(object sender, EventArgs e)
        {
            OrdenSidebarLink.Visible = Convert.ToString(Session["tipouser"]) == "1";

            if (Session["userName"] == null)
                Response.Redirect("IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                CrearDataSet();
                CrearNodosDelPadre(0, default);
                ddlTIpoUsuario.DataBind();
                cargaPerfil();
            }
        }
        private void cargaPerfil()
        {
            
            DataSet dsdatos;
            try
            {
                TreeNodeCollection nodes = TreeView1.Nodes;
                foreach (TreeNode n in nodes)
                {
                    consulta = "select idMenu from PERFILES where idMenu=" + n.Value + " and idPerfil = " + ddlTIpoUsuario.SelectedValue + "";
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
            Clases.SidebarAdministrativo.RegistrarMenus();
            var sql = new Clases.sqlMetodos();
            string consulta;
            consulta = @"select descripcion as NombreNodo,id as IdentificadorNodo,
                CASE WHEN LOWER(REPLACE(LTRIM(RTRIM(url)),'~/',''))='gestiontributaria/historialdevueltas.aspx'
                     THEN 0 ELSE padrearbol END as IdentificadorPadre,id from menu order by id";
            dataSetArbol = sql.EjecutarConsulta(consulta, null);
        }
        private void RecorrerNodos(TreeNode treeNode)
        {
            if (treeNode is null)
            {
                limpiar();
                return;
            }
            try
            {
                foreach (TreeNode tn in treeNode.ChildNodes)
                {
                    System.Data.DataSet dsdatos;
                    consulta = "select idMenu from PERFILES where idMenu=" + tn.Value + " and idPerfil = " + ddlTIpoUsuario.SelectedValue + "";
                    dsdatos = sql.EjecutarConsulta(consulta, null);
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
        protected void grabar_Click(object sender, EventArgs e)
        {
            string envio = "";
            string scriptext = "";
            int resultado;

            int i;
            var sql = new Clases.sqlMetodos();
            TreeNodeCollection activos = TreeView1.CheckedNodes;
           

            envio = "delete from perfiles where idPerfil = " + this.ddlTIpoUsuario.SelectedValue + "";
            resultado = sql.EjecutarComando(envio, null);
            if (resultado != -1)
            {
                var loopTo = activos.Count - 1;
                for (i = 0; i <= loopTo; i++)
                {
                    envio = "insert into perfiles values (" + activos[i].Value + "," + this.ddlTIpoUsuario.SelectedValue + ")";
                    resultado = sql.EjecutarComando(envio, null);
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
                    //limpiar();
                    return;
                }
            }
            else
            {
                scriptext = "alert('" + sql.MensajeError.Replace("'", "-") + "');";
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
            }
        }

        protected void ddlTIpoUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            limpiar();
            cargaPerfil();
        }
    }
}
