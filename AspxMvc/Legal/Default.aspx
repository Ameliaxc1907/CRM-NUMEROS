<%@ Page Language="C#" %>
<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        Response.Redirect("~/Comercial/Legal", false);
    }
</script>
