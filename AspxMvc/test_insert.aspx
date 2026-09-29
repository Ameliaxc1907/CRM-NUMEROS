<%@ Page Language="C#" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.GestionTributaria" %>
<!DOCTYPE html>
<html>
<body>
    <form id="form1" runat="server">
        <%
            try {
                CrmComunicaciones crm = new CrmComunicaciones();
                crm.RegistrarInteraccionPublica(2, 2, "NOTA", "", "Nota de Prueba de Sistema", "Esto es una prueba de sistema", "COMPLETADO", esServicioCliente: true);
                Response.Write("<h3>Insercion exitosa.</h3>");
            } catch (Exception ex) {
                Response.Write("<h3 style='color:red;'>Error:</h3><pre>" + ex.ToString() + "</pre>");
            }
        %>
    </form>
</body>
</html>