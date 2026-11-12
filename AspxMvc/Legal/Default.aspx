<%@ Page Language="C#" %>
<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        Response.Redirect("~/Legal/DashboardLegal.aspx", false);
    }
</script>
