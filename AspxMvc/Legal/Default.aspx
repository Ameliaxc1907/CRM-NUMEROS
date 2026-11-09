<%@ Page Language="C#" %>
<script runat="server">
    protected void Page_Load(object sender, EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        var routeData = new System.Web.Routing.RouteData();
        routeData.Values["controller"] = "Comercial";
        routeData.Values["action"] = "Index";
        System.Web.Mvc.IController controller = new AspxMvc.Controllers.ComercialController();
        var requestContext = new System.Web.Routing.RequestContext(new System.Web.HttpContextWrapper(Context), routeData);
        controller.Execute(requestContext);
    }
</script>
