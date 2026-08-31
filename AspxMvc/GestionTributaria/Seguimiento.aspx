<%@ Page Language="C#" AutoEventWireup="true" %>

<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        Response.Redirect("~/GestionTributaria/PrincipalFlujoDev.aspx", false);
        Context.ApplicationInstance.CompleteRequest();
    }
</script>
