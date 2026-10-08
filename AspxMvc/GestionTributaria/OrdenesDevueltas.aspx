<%@ Page Title="Órdenes de devoluciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Register Src="~/GestionTributaria/OrdenesDevolucionesGestion.ascx" TagPrefix="od" TagName="Gestion" %>
<script runat="server">
    protected void Page_Init(object sender, System.EventArgs e)
    {
        string bandeja = (Request.QueryString["bandeja"] ?? "DEVUELTAS").ToUpperInvariant();
        string area = (Request.QueryString["area"] ?? "COMERCIAL").ToUpperInvariant();
        if (bandeja != "DEVUELTAS" && bandeja != "ACEPTADAS" && bandeja != "COBRANZA") throw new System.InvalidOperationException("Bandeja no válida.");
        if ((bandeja == "ACEPTADAS" && area != "ANALISIS") || (bandeja == "COBRANZA" && area != "COBRANZA")
            || (bandeja == "DEVUELTAS" && area != "COMERCIAL" && area != "SERVICIO_CLIENTE")) throw new System.InvalidOperationException("Departamento no válido.");
        gestion.Bandeja = bandeja;
        gestion.Area = area;
    }
</script>
<asp:Content ID="OrdenesBody" ContentPlaceHolderID="MainContent" runat="server"><div style="padding:16px"><od:Gestion ID="gestion" runat="server" /></div></asp:Content>
