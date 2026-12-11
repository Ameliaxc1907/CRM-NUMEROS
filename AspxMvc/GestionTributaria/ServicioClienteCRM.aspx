<%@ Page Title="CRM" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ServicioClienteCRM.aspx.cs" Inherits="AspxMvc.GestionTributaria.ServicioClienteCRM" Culture="es-EC" UICulture="es-EC" Async="true" %>

<asp:Content ID="ServicioClienteCRMHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .op-page{max-width:1600px;margin:0 auto;padding:24px;color:#172235;font-family:Inter,Segoe UI,sans-serif}.op-header{display:flex;justify-content:space-between;align-items:flex-start;gap:18px;margin-bottom:18px}.op-kicker{color:#0e6687;font-size:.72rem;font-weight:800;letter-spacing:.1em;text-transform:uppercase}.op-header h1{margin:3px 0;font-size:1.65rem}.op-header p{margin:0;color:#66788a;font-size:.88rem}.op-btn{border:0;border-radius:8px;padding:10px 15px;font-weight:750;cursor:pointer;text-decoration:none;display:inline-block}.op-btn-primary{background:#0e6687;color:#fff}.op-btn-light{background:#edf5f8;color:#0a526e}.op-btn-danger{background:#fff1f2;color:#be123c;border:1px solid #fecdd3}.op-filter{background:#fff;border:1px solid #d7e3ec;border-radius:12px;padding:12px;display:flex;gap:10px;align-items:center;flex-wrap:wrap;margin-bottom:16px;box-shadow:0 6px 16px rgba(10,53,77,.05)}.op-input,.op-select,.op-textarea{width:100%;box-sizing:border-box;border:1px solid #cbdbe4;border-radius:7px;padding:9px;background:#fff;color:#172235;font:inherit}.op-input:focus,.op-select:focus,.op-textarea:focus{outline:2px solid rgba(14,102,135,.16);border-color:#0e6687}.op-filter .op-input{max-width:270px}.op-metric-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px;margin-bottom:18px}.op-metric{background:#fff;border:1px solid #dce8ee;border-radius:11px;padding:14px}.op-metric small{display:block;color:#66788a;font-weight:700}.op-metric strong{display:block;margin-top:5px;font-size:1.28rem;color:#0a354d}.op-board{display:grid;grid-template-columns:repeat(5,minmax(220px,1fr));gap:12px;overflow-x:auto;padding-bottom:6px}.op-stage{background:#f5f9fb;border:1px solid #dce8ee;border-radius:11px;min-height:300px;padding:10px}.op-stage-head{border-bottom:3px solid var(--stage);padding-bottom:8px;margin-bottom:9px}.op-stage-head strong{font-size:.84rem}.op-stage-head span{float:right;background:#fff;border-radius:999px;padding:2px 7px;font-size:.72rem;font-weight:800}.op-stage-head small{display:block;color:#66788a;margin-top:4px}.op-card{display:block;text-decoration:none;color:inherit;background:#fff;border:1px solid #dbe7ed;border-left:3px solid var(--stage);border-radius:8px;padding:10px;margin-bottom:8px;box-shadow:0 3px 8px rgba(10,53,77,.05);transition:.16s}.op-card:hover{transform:translateY(-1px);box-shadow:0 7px 16px rgba(10,53,77,.1);color:inherit}.op-card h4{margin:0 0 5px;font-size:.84rem}.op-card p{margin:0 0 6px;color:#64748b;font-size:.74rem;line-height:1.35}.op-card-value{font-size:.9rem;font-weight:850}.op-card-meta{display:flex;justify-content:space-between;color:#66788a;font-size:.68rem}.op-priority{border-radius:999px;padding:2px 6px;font-size:.64rem;font-weight:800}.op-priority.ALTA{background:#fee2e2;color:#b91c1c}.op-priority.MEDIA{background:#fef3c7;color:#a16207}.op-priority.BAJA{background:#dcfce7;color:#15803d}.op-analytics{display:grid;grid-template-columns:1.2fr 1fr 1.2fr;gap:14px;margin-top:18px}.op-analytics-card{background:#fff;border:1px solid #dce8ee;border-radius:12px;padding:15px}.op-analytics-card h3{margin:0 0 13px;font-size:.95rem}.op-funnel-row{display:flex;align-items:center;gap:10px;margin:7px 0;font-size:.74rem}.op-funnel-bar{height:20px;min-width:26px;border-radius:4px;background:linear-gradient(90deg,#0e6687,#21a1a9)}.op-funnel-row small{margin-left:auto;color:#486174;font-weight:700}.op-origin{display:flex;align-items:center;gap:14px}.op-donut{width:122px;height:122px;border-radius:50%;flex:0 0 auto;position:relative}.op-donut:after{content:'';position:absolute;inset:28px;background:#fff;border-radius:50%}.op-origin-list{margin:0;padding:0;list-style:none;width:100%;font-size:.76rem}.op-origin-list li{display:flex;justify-content:space-between;border-bottom:1px solid #edf2f5;padding:5px 0}.op-origin-list i{display:inline-block;width:8px;height:8px;border-radius:50%;margin-right:5px}.op-conv-row{margin:10px 0}.op-conv-label{display:flex;justify-content:space-between;font-size:.74rem;color:#486174;margin-bottom:4px}.op-progress{height:8px;background:#e8f0f4;border-radius:99px;overflow:hidden}.op-progress b{height:100%;display:block;background:#16a34a;border-radius:99px}.op-form{background:#fff;border:1px solid #cfe0e8;border-radius:13px;margin:0 0 18px;box-shadow:0 12px 30px rgba(10,53,77,.08)}.op-form-head{display:flex;justify-content:space-between;align-items:center;padding:15px 18px;border-bottom:1px solid #e3edf1}.op-form-head h2{margin:0;font-size:1.05rem}.op-form-body{padding:18px}.op-section-title{font-size:.78rem;text-transform:uppercase;letter-spacing:.06em;color:#0e6687;font-weight:850;margin:0 0 12px}.op-form-grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:12px 15px}.op-field label{display:block;font-size:.76rem;font-weight:750;color:#486174;margin-bottom:5px}.op-field-wide{grid-column:span 2}.op-field-full{grid-column:1/-1}.op-readonly{padding:9px;border-radius:7px;background:#f3f7f9;color:#486174;font-size:.85rem}.op-form-actions{display:flex;gap:9px;justify-content:flex-end;border-top:1px solid #e3edf1;padding:14px 18px;flex-wrap:wrap}.op-activity-list{margin-top:12px;padding:0;list-style:none}.op-activity-list li{padding:7px 0;border-bottom:1px solid #edf2f5;font-size:.76rem;color:#526878}.op-empty{color:#738799;font-size:.82rem;padding:12px 2px}.op-message{display:block;margin-bottom:10px;padding:10px;border-radius:8px;background:#eaf8ef;color:#166534;font-size:.82rem}.op-error{background:#fff1f2;color:#be123c}.op-search-action{position:relative}.op-client-suggestions{position:absolute;z-index:30;top:100%;left:0;right:0;background:#fff;border:1px solid #cbdbe4;border-radius:7px;box-shadow:0 10px 20px rgba(10,53,77,.15);overflow:hidden}.op-client-suggestion{display:block;width:100%;padding:9px 10px;text-align:left;border:0;border-bottom:1px solid #edf2f5;background:#fff;color:#172235;cursor:pointer;font:inherit;font-size:.8rem}.op-client-suggestion:hover{background:#eef8fb}.op-selected-client{display:block;margin-top:5px;color:#166534;font-size:.74rem;font-weight:700}.op-multi-help{display:block;margin-top:4px;color:#66788a;font-size:.7rem}.op-multi-select option{padding:5px 7px;border-bottom:1px solid #edf2f5;cursor:pointer}.op-multi-select option:checked{background:#d9f1f3 linear-gradient(0deg,#d9f1f3,#d9f1f3);color:#0a526e;font-weight:750}#opClientePotencial>.op-field:nth-child(n+7){display:none!important}@media(max-width:1000px){.op-board{grid-template-columns:repeat(5,240px)}.op-analytics{grid-template-columns:1fr}.op-metric-grid{grid-template-columns:repeat(2,1fr)}}@media(max-width:700px){.op-page{padding:14px}.op-header{display:block}.op-header .op-btn{margin-top:10px}.op-form-grid{grid-template-columns:1fr}.op-field-wide{grid-column:auto}.op-metric-grid{grid-template-columns:1fr}.op-form-actions{justify-content:stretch}.op-form-actions .op-btn{flex:1;text-align:center}}
    </style>
    <style>
        .op-metric-grid{grid-template-columns:repeat(6,minmax(150px,1fr));gap:10px;margin-bottom:12px;overflow-x:auto;padding-bottom:3px}.op-source-card{min-height:78px;box-sizing:border-box;display:flex;align-items:center;gap:10px;padding:12px;background:#fff;border:1px solid #dce8ee;border-radius:10px;box-shadow:0 4px 12px rgba(10,53,77,.05)}.op-source-icon{width:34px;height:34px;display:flex;align-items:center;justify-content:center;border-radius:50%;font-size:1rem;flex:0 0 auto}.op-source-card small{display:block;color:#60748a;font-size:.68rem;font-weight:750;line-height:1.22}.op-source-card strong{display:block;margin-top:3px;color:#0a354d;font-size:1.2rem}.op-source-new .op-source-icon{background:#e7f0ff;color:#2563eb}.op-source-whatsapp .op-source-icon{background:#ddf8e8;color:#16a34a}.op-source-instagram .op-source-icon{background:#fce7f3;color:#db2777}.op-source-facebook .op-source-icon{background:#e6f0ff;color:#2563eb}.op-source-manual .op-source-icon{background:#fff0dd;color:#ea580c}.op-source-won .op-source-icon{background:#e8f8ef;color:#15803d}.op-new-leads{background:#fff;border:1px solid #dce8ee;border-radius:12px;overflow:hidden;margin:0 0 18px;box-shadow:0 5px 14px rgba(10,53,77,.04)}.op-new-leads-head{display:flex;align-items:center;justify-content:space-between;gap:10px;padding:11px 14px;border-bottom:1px solid #e3edf1}.op-new-leads-head h3{margin:0;color:#0e6687;font-size:.84rem;text-transform:uppercase}.op-new-leads-head span{color:#6b7f90;font-size:.72rem;font-weight:700}.op-new-table-wrap{overflow-x:auto}.op-new-table{width:100%;min-width:850px;border-collapse:collapse;font-size:.73rem}.op-new-table th{padding:8px 10px;background:#f1f7f9;color:#527084;text-align:left;font-size:.65rem;letter-spacing:.02em;text-transform:uppercase}.op-new-table td{padding:9px 10px;border-top:1px solid #edf2f5;color:#344d61;vertical-align:middle}.op-new-table tr:hover td{background:#f8fbfc}.op-source-tag,.op-stage-tag{display:inline-block;border-radius:999px;padding:3px 7px;font-weight:750;font-size:.65rem;background:#edf5f8;color:#0e6687}.op-stage-tag{background:#eaf8ef;color:#16803c}.op-new-view{display:inline-block;border:1px solid #b9d2de;border-radius:6px;padding:4px 8px;color:#0e6687;text-decoration:none;font-weight:750}.op-new-view:hover{background:#eef8fb;color:#0a526e}@media(max-width:1000px){.op-metric-grid{grid-template-columns:repeat(3,minmax(150px,1fr))}}@media(max-width:700px){.op-metric-grid{grid-template-columns:1fr 1fr}.op-source-card{min-height:70px}.op-new-leads-head{align-items:flex-start;flex-direction:column}}
    </style>
    <style>
        .op-metric-grid{gap:7px;margin-bottom:8px;overflow:visible}.op-source-card{position:relative;min-height:82px;padding:10px 11px 22px;gap:9px;border-radius:6px;border-color:#e5edf3;box-shadow:0 2px 7px rgba(18,65,96,.045);transition:transform .16s,box-shadow .16s}.op-source-card:hover{transform:translateY(-2px);box-shadow:0 7px 16px rgba(18,65,96,.12)}.op-source-icon{width:31px;height:31px;box-shadow:inset 0 0 0 1px rgba(255,255,255,.5)}.op-source-icon svg{width:18px;height:18px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}.op-source-facebook .op-source-icon{background:#1669e8;color:#fff}.op-source-instagram .op-source-icon{background:linear-gradient(135deg,#f8a136,#ef267d 50%,#6c45d6);color:#fff}.op-source-whatsapp .op-source-icon{background:#1fc866;color:#fff}.op-source-new .op-source-icon{background:#e9f0ff;color:#2563eb}.op-source-manual .op-source-icon{background:#ff9f43;color:#fff}.op-source-won .op-source-icon{background:#e9f8ed;color:#17a34a}.op-source-copy{min-width:0}.op-source-card strong{margin:0;color:#0b2853;font-size:1.13rem;line-height:1}.op-source-card small{margin-top:3px;color:#183b70;font-size:.59rem;line-height:1.15;white-space:nowrap}.op-source-period{position:absolute;left:11px;bottom:7px;color:#71839a;font-size:.54rem;font-style:normal}.op-source-link{position:absolute;right:10px;bottom:7px;color:#1458d4;font-size:.57rem;font-weight:800}.op-new-leads{border-radius:7px;margin-bottom:18px}.op-new-leads-head{padding:10px 12px;background:linear-gradient(90deg,#fff,#f5f9ff)}.op-new-leads-head h3{font-size:.7rem}.op-new-table th{background:#eff8f6;color:#294a78;font-size:.6rem}.op-new-table td{font-size:.69rem}@media(max-width:1180px){.op-metric-grid{grid-template-columns:repeat(3,minmax(150px,1fr));overflow:visible}}@media(max-width:700px){.op-metric-grid{grid-template-columns:repeat(2,minmax(0,1fr));gap:8px}.op-source-card small{white-space:normal}.op-source-link{display:none}}
    </style>
    <style>
        .op-filter{display:grid;grid-template-columns:minmax(260px,1fr) minmax(190px,230px) auto;align-items:end}.op-filter .op-input{max-width:none!important;min-width:0}.op-filter .op-select{width:100%!important;max-width:none!important}.op-filter .op-btn{white-space:nowrap;height:39px}.op-metric-grid{grid-template-columns:repeat(auto-fit,minmax(185px,1fr));gap:9px}.op-source-card{min-height:80px;padding:10px 12px 21px}.op-source-card strong{font-family:Segoe UI,Arial,sans-serif;font-size:1.14rem;font-weight:800}.op-source-card small{font-family:Segoe UI,Arial,sans-serif;font-size:.64rem;font-weight:700;letter-spacing:0}.op-source-period,.op-source-link{font-family:Segoe UI,Arial,sans-serif;font-size:.58rem;letter-spacing:0}.op-new-table{font-family:Segoe UI,Arial,sans-serif}.op-new-table th{font-size:.62rem}.op-new-table td{font-size:.72rem}@media(max-width:820px){.op-filter{grid-template-columns:1fr 1fr}.op-filter .op-input{grid-column:1/-1}.op-filter .op-btn{justify-self:start}}@media(max-width:520px){.op-filter{grid-template-columns:1fr}.op-filter .op-input{grid-column:auto}.op-metric-grid{grid-template-columns:1fr}.op-source-card{min-height:74px}.op-source-link{display:block}}
    </style>
    <style>
        .op-stage-detail{margin-top:22px;padding:16px;border:1px solid #dbe7ed;border-left:4px solid #0e6687;border-radius:9px;background:#f8fbfc}.op-stage-detail .op-section-title{margin-bottom:4px}.op-stage-help{display:block;margin-bottom:13px;color:#66788a;font-size:.72rem}.op-stage-detail-cita{border-left-color:#0e7490}.op-stage-detail-Reunión{border-left-color:#2563eb}.op-stage-detail-propuesta{border-left-color:#ea580c}.op-stage-detail-Cotización{border-left-color:#7c3aed}.op-stage-detail-ganada{border-left-color:#16a34a}.op-required{color:#be123c}.op-flow-note{width:100%;margin:0;color:#66788a;font-size:.72rem;text-align:right}
    </style>
    <script type="text/javascript">
        (function () {
            function iniciarSeleccionMultiple() {
                var adicionales = document.getElementById('<%= lstServiciosAdicionales.ClientID %>');
                if (!adicionales) return;
                adicionales.addEventListener('mousedown', function (evento) {
                    var opcion = evento.target;
                    if (opcion && opcion.tagName === 'OPTION') {
                        evento.preventDefault();
                        opcion.selected = !opcion.selected;
                        adicionales.focus();
                    }
                });
            }
            if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', iniciarSeleccionMultiple);
            else iniciarSeleccionMultiple();
        }());
    </script>
</asp:Content>

<asp:Content ID="ServicioClienteCRMBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="op-page">
        <div class="op-header">
            <div><div class="op-kicker">ATENCIóN AL CLIENTE &rsaquo; SEGUIMIENTO</div><h1>CRM</h1><p>Gestione el seguimiento y atención de los requerimientos de clientes.</p></div>
            <asp:Button ID="btnNueva" runat="server" Text="+ Nuevo registro" CssClass="op-btn op-btn-primary" OnClick="btnNueva_Click" CausesValidation="false" />
        </div>
                <asp:Panel ID="pnlFormulario" runat="server" Visible="false" CssClass="op-form">
            <div class="op-form-head" style="display:flex; justify-content:space-between; align-items:center; background:#fff; padding:15px 20px; border-bottom:1px solid #e2e8f0; border-radius:8px 8px 0 0;">
                <h2 style="margin:0; font-size:1.25rem; color:#0f172a; font-weight:600;"><asp:Literal ID="litTituloFormulario" runat="server" Text="Nuevo caso / seguimiento" /></h2>
                <div style="display:flex; gap:10px; align-items:center;">
                    <asp:HyperLink ID="lnkCliente360" runat="server" Text="Ver en Cliente 360" CssClass="op-btn op-btn-light" Target="_blank" Visible="false" />
                    <asp:Button ID="btnAvanzar" runat="server" Text="Avanzar etapa" CssClass="op-btn op-btn-light" OnClick="btnAvanzar_Click" CausesValidation="false" Visible="false" />
                    <asp:Button ID="btnResolverCaso" runat="server" Text="Generar resolución" CssClass="op-btn op-btn-light" OnClick="btnResolverCaso_Click" CausesValidation="false" Visible="false" />
                    <asp:Button ID="btnCerrarCaso" runat="server" Text="Cerrar caso" CssClass="op-btn op-btn-primary" OnClick="btnCerrarCaso_Click" CausesValidation="false" Visible="false" />
                    
                    <asp:Button ID="btnEliminar" runat="server" Text="Eliminar" CssClass="op-btn op-btn-danger" OnClick="btnEliminar_Click" CausesValidation="false" Visible="false" OnClientClick="return confirm('&iquest;Eliminar este caso?');" />
                    <asp:Button ID="btnCerrarFormulario" runat="server" Text="&times;" CssClass="op-btn op-btn-light" OnClick="btnCerrarFormulario_Click" CausesValidation="false" style="padding: 6px 14px; font-size: 18px; line-height:1;" />
                </div>
            </div>
            
            <div class="op-layout">
                <!-- COLUMNA IZQUIERDA: INFORMACIóN &#128241; CONTEXTO -->
                <div class="op-left">
                    <asp:Label ID="lblMensaje" runat="server" Visible="false" CssClass="op-message" />
                    
                    <details class="crm-details">
                        <summary class="op-section-title" title="Clic para expandir/contraer">1. Cliente y origen (Clic para expandir)</summary>
                        <div id="opClientePotencial" class="op-form-grid" style="padding-top:10px;">
                              <div class="op-field" style="grid-column: span 1 !important;"><label>Buscar Cliente (Base de datos)</label><br/><telerik:RadAutoCompleteBox ID="acbCliente" runat="server" Width="100%" DropDownWidth="400" DataSourceID="SqlClientesOportunidad" DataTextField="nombreRazonSocial" DataValueField="codCliente" OnDataSourceSelect="acbCliente_DataSourceSelect" OnEntryAdded="acbCliente_EntryAdded" /><asp:SqlDataSource ID="SqlClientesOportunidad" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT TOP 20 codCliente,nombreRazonSocial FROM CLIENTES WHERE estado='A' AND (nombreRazonSocial LIKE @filtro OR numeroIdentificacion LIKE @filtro)"><SelectParameters><asp:Parameter Name="filtro" DefaultValue="%" /></SelectParameters></asp:SqlDataSource><asp:HiddenField ID="hdnClienteId" runat="server" /><asp:Label ID="lblClienteSeleccionado" runat="server" /><asp:DropDownList ID="ddlCliente" runat="server" /></div>
                            <div class="op-field"><label>Origen</label><asp:DropDownList ID="ddlOrigen" runat="server" CssClass="op-select"><asp:ListItem>Referido</asp:ListItem><asp:ListItem>TikTok</asp:ListItem><asp:ListItem>Instagram</asp:ListItem><asp:ListItem>Facebook</asp:ListItem><asp:ListItem>Web</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>Otro</asp:ListItem></asp:DropDownList></div>
                            <div class="op-field"><label>Nombre</label><asp:TextBox ID="txtClientePotencialNombre" runat="server" CssClass="op-input" ReadOnly="true" /></div>
                            <div class="op-field"><label>Tel&eacute;fono</label><telerik:RadComboBox ID="ddlClienteTelefonos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" /></div>
                            <div class="op-field"><label>Correo</label><telerik:RadComboBox ID="ddlClienteCorreos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" OnClientTextChange="onCorreoChanged" OnClientSelectedIndexChanged="onCorreoChanged" /></div>
                            
                            <div style="display:flex; gap:10px; font-size:11px; color:#64748b; margin-top:5px;">
                                <div><b>Creado:</b> <asp:Label ID="lblFechaCreacion" runat="server" /></div>
                                <div><b>Resp:</b> <asp:Label ID="lblResponsable" runat="server" /></div>
                            </div>
                            
                        </div>
                    </details>
                    
                    <details class="crm-details">
                        <summary class="op-section-title" title="Clic para expandir/contraer">2. Información del Negocio</summary>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Servicio principal</label><asp:DropDownList ID="ddlServicioPrincipal" runat="server" CssClass="op-select" /></div>
                            <div class="op-field"><label>Adicionales</label><asp:ListBox ID="lstServiciosAdicionales" runat="server" SelectionMode="Multiple" CssClass="op-select op-multi-select" style="height:60px" /></div>
                            <div class="op-field" style="display:flex; gap:10px;">
                                <div style="flex:1;"><label>Valor est.</label><asp:TextBox ID="txtValorEstimado" runat="server" CssClass="op-input" TextMode="Number" /></div>
                                <div style="flex:1;"><label>Moneda</label><asp:DropDownList ID="ddlMoneda" runat="server" CssClass="op-select"><asp:ListItem Value="USD">USD ($)</asp:ListItem><asp:ListItem Value="EUR">EUR (&euro;)</asp:ListItem></asp:DropDownList></div>
                            </div>
                            <div class="op-field" style="display:flex; gap:10px;">
                                <div style="flex:1;"><label>Etapa</label><asp:DropDownList ID="ddlEtapa" runat="server" CssClass="op-select"><asp:ListItem Value="NUEVO">Nuevo</asp:ListItem><asp:ListItem Value="EN_ATENCION">En Atención</asp:ListItem><asp:ListItem Value="REUNION">Reunión / Gestión</asp:ListItem><asp:ListItem Value="RESUELTO">Resuelto / Cerrado</asp:ListItem></asp:DropDownList></div>
                                <div style="flex:1;"><label>Prob (%)</label><asp:TextBox ID="txtProbabilidad" runat="server" CssClass="op-input" TextMode="Number" /></div>
                            </div>
                            <div class="op-field" style="display:flex; gap:10px;">
                                <div style="flex:1;"><label>Cierre est.</label><asp:TextBox ID="txtFechaCierre" runat="server" CssClass="op-input" TextMode="Date" /></div>
                                <div style="flex:1;"><label>Prioridad</label><asp:DropDownList ID="ddlPrioridad" runat="server" CssClass="op-select"><asp:ListItem Value="ALTA">Alta</asp:ListItem><asp:ListItem Value="MEDIA" Selected="True">Media</asp:ListItem><asp:ListItem Value="BAJA">Baja</asp:ListItem></asp:DropDownList></div>
                            </div>
                            <div class="op-field"><label>Descripción</label><asp:TextBox ID="txtDescripcion" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                    </details>
                        <div style="display:flex; justify-content:flex-end; margin-top:12px; padding: 12px 16px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px;">
                            <asp:Button ID="btnGuardar" runat="server" Text="Grabar" CssClass="op-btn op-btn-primary" OnClick="btnGuardar_Click" style="min-width:160px; font-size:0.92rem; padding:10px 20px; background:#1e40af;" />
                        </div>


                    <asp:Panel ID="pnlDetalleNuevo" runat="server" CssClass="op-stage-detail" Visible="false">
                        <div class="op-section-title" style="background:#e0f2fe; color:#0369a1;">Etapa Actual: Nuevo</div>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Fecha y hora</label><asp:TextBox ID="txtNuevoFecha" runat="server" CssClass="op-input" TextMode="DateTimeLocal" /></div>
                            <div class="op-field"><label>Modalidad</label><asp:DropDownList ID="ddlCitaModalidad" runat="server" CssClass="op-select"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem>Presencial</asp:ListItem><asp:ListItem>Videollamada</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem></asp:DropDownList></div>
                            <div class="op-field"><label>Lugar</label><asp:TextBox ID="txtNuevoDetalle" runat="server" CssClass="op-input" /></div>
                            <div class="op-field"><label>Objetivo</label><asp:TextBox ID="txtCitaObjetivo" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlDetalleEnAtencion" runat="server" CssClass="op-stage-detail" Visible="false">
                        <div class="op-section-title" style="background:#e0f2fe; color:#0369a1;">Etapa Actual: En Atención</div>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Fecha</label><asp:TextBox ID="txtReunionFecha" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>Hora</label><asp:TextBox ID="txtReunionHora" runat="server" CssClass="op-input" TextMode="Time" /></div>
                            <div class="op-field"><label>Acuerdos</label><asp:TextBox ID="txtReunionAcuerdos" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                            <div class="op-field"><label>Siguientes pasos</label><asp:TextBox ID="txtReunionSiguientesPasos" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlDetalleReunion" runat="server" CssClass="op-stage-detail" Visible="false">
                        <div class="op-section-title" style="background:#e0f2fe; color:#0369a1;">Etapa Actual: Reunión / Gestión</div>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Fecha enviada</label><asp:TextBox ID="txtReunionFecha2" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>M&eacute;todo</label><asp:DropDownList ID="ddlPropuestaMetodo" runat="server" CssClass="op-select"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem>Correo</asp:ListItem><asp:ListItem>WhatsApp</asp:ListItem><asp:ListItem>Reunión</asp:ListItem></asp:DropDownList></div>
                            <div class="op-field"><label>Resp. esperada</label><asp:TextBox ID="txtPropuestaRespuesta" runat="server" CssClass="op-input" TextMode="Date" /></div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlDetalleResuelto" runat="server" CssClass="op-stage-detail" Visible="false">
                        <div class="op-section-title" style="background:#e0f2fe; color:#0369a1;">Etapa Actual: Resuelto</div>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Fecha</label><asp:TextBox ID="txtResueltoFecha" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>Valor</label><asp:TextBox ID="txtResueltoValor" runat="server" CssClass="op-input" TextMode="Number" /></div>
                            <div class="op-field"><label>Comentarios</label><asp:TextBox ID="txtCotizacionComentarios" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlDetalleResueltoOculto" runat="server" CssClass="op-stage-detail" Visible="false">
                        <div class="op-section-title" style="background:#dcfce7; color:#166534;">Etapa Actual: Resuelto</div>
                        <div class="op-form-grid" style="padding-top:10px;">
                            <div class="op-field"><label>Fecha cierre</label><asp:TextBox ID="txtGanadaFecha" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>Forma pago</label><asp:TextBox ID="txtGanadaFormaPago" runat="server" CssClass="op-input" /></div>
                            <div class="op-field"><label>Inicio</label><asp:TextBox ID="txtGanadaInicio" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>Motivo</label><asp:TextBox ID="txtGanadaMotivo" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                            <div class="op-field"><label>Observaciones</label><asp:TextBox ID="txtGanadaObservaciones" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                    </asp:Panel>
                </div>

                <!-- COLUMNA CENTRAL: HUB DE GESTIóN &#128241; TIMELINE -->
                <asp:Panel ID="pnlInteracciones" runat="server" CssClass="op-center" Visible="false">
                    <div class="sc-estado-bar">
                        <span style="font-weight:700; color:#0f172a; font-size:13px;">Estado General:</span>
                        <asp:DropDownList ID="ddlEstadoTimeline" runat="server" CssClass="op-select" style="max-width:220px; padding: 6px 10px; font-weight:600;" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoTimeline_SelectedIndexChanged">
                            <asp:ListItem Value="NUEVO">Nuevo</asp:ListItem>
                            <asp:ListItem Value="EN_ATENCION">En Atención</asp:ListItem>
                            <asp:ListItem Value="REUNION">Reunión / Gestión</asp:ListItem>
                            <asp:ListItem Value="RESUELTO">Resuelto / Cerrado</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <ul class="hub-tabs">
                        <li class="hub-tab active" onclick="openHubTab('tabWhatsapp', this)">
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z"></path></svg>
                            <span>WhatsApp</span>
                        </li>
                        <li class="hub-tab" onclick="openHubTab('tabCorreo', this)">
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="2" y="4" width="20" height="16" rx="2"></rect><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"></path></svg>
                            <span>Correo</span>
                        </li>
                        <li class="hub-tab" onclick="openHubTab('tabNota', this)">
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line></svg>
                            <span>Nota</span>
                        </li>
                        <li class="hub-tab" onclick="openHubTab('tabLlamada', this)">
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72 12.84 12.84 0 0 0 .7 2.81 2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45 12.84 12.84 0 0 0 2.81.7A2 2 0 0 1 22 16.92z"></path></svg>
                            <span>Llamada</span>
                        </li>
                        <li class="hub-tab" onclick="openHubTab('tabActividad', this)">
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect><line x1="16" y1="2" x2="16" y2="6"></line><line x1="8" y1="2" x2="8" y2="6"></line><line x1="3" y1="10" x2="21" y2="10"></line></svg>
                            <span>Actividad</span>
                        </li>
                    </ul>
                    
                    <div id="tabWhatsapp" class="hub-content active">
                        <div class="sc-wa-grid">
                            <div class="sc-wa-col">
                                <div class="crm-section-header" style="font-size:11px; color:#475569; font-weight:700; text-transform:uppercase; letter-spacing:0.04em; margin-bottom:6px;">Enviar mensaje</div>
                                <div class="op-field" style="margin-bottom:8px;"><asp:TextBox ID="txtCrmMensajeWA" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" placeholder="Escribe tu mensaje para WhatsApp..." style="min-height:60px; font-size:13px;" /></div>
                                <div style="display:flex; justify-content:space-between; margin-top:6px; align-items:center; gap:8px; flex-wrap:wrap;">
                                    <asp:FileUpload ID="fuCrmEnviadoWA" runat="server" style="font-size:12px; max-width:190px;" />
                                    <div style="display:flex; gap:6px;">
                                        <asp:Button ID="btnRegistrarWAEnviado" runat="server" Text="Confirmar" CssClass="op-btn op-btn-light" style="font-size:12px; padding:6px 12px;" OnClick="btnRegistrarWAEnviado_Click" CausesValidation="false" />
                                        <button type="button" class="op-btn op-btn-primary" onclick="sendWhatsApp()" style="background:#1e40af; font-size:12px; padding:6px 12px; color:#fff;">Abrir Web</button>
                                    </div>
                                </div>
                            </div>
                            <div class="sc-wa-col">
                                <div class="crm-section-header" style="font-size:11px; color:#475569; font-weight:700; text-transform:uppercase; letter-spacing:0.04em; margin-bottom:6px;">Registrar respuesta</div>
                                <div class="op-field" style="margin-bottom:8px;"><asp:TextBox ID="txtCrmRespuestaWA" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" placeholder="Pega aquí la respuesta del cliente..." style="min-height:60px; font-size:13px;" /></div>
                                <div style="display:flex; justify-content:space-between; align-items:center; gap:8px; flex-wrap:wrap;">
                                    <asp:FileUpload ID="fuCrmRecibidoWA" runat="server" style="font-size:12px; max-width:190px;" />
                                    <asp:Button ID="btnCrmGuardarRespuestaWA" runat="server" Text="Guardar" CssClass="op-btn op-btn-light" style="font-size:12px; padding:6px 12px;" OnClick="btnCrmGuardarRespuestaWA_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>
                    </div>

                    <div id="tabCorreo" class="hub-content">
                        <asp:Panel ID="pnlCrmComunicaciones" runat="server">
                            <div class="op-form-grid" style="grid-template-columns: 1fr 1fr !important;">
                                <div class="op-field"><label>Destinatario (Selec. arriba)</label><asp:TextBox ID="txtCrmDestinatario" runat="server" CssClass="op-input" /></div><div class="op-field"><label>CC (Con copia a)</label><telerik:RadComboBox ID="ddlCrmCC" runat="server" AllowCustomText="true" MarkFirstMatch="true" Filter="Contains" Width="100%" EmptyMessage="Seleccione o escriba..." /></div><div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>
                                <div class="op-field op-field-wide" style="grid-column: span 2 !important;"><label>Mensaje</label><asp:TextBox ID="txtCrmMensaje" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="4" /></div>
                                <div class="op-field op-field-wide" style="grid-column: span 2 !important;"><label>Adjunto</label><asp:FileUpload ID="fuCrmAdjunto" runat="server" CssClass="op-input" /></div>
                            </div>
                            <div style="text-align:right; margin-top:10px;">
                                <asp:Button ID="btnCrmCancelar" runat="server" Text="Limpiar" CssClass="op-btn op-btn-light" OnClick="btnCrmCancelar_Click" CausesValidation="false" />
                                <asp:Button ID="btnCrmEnviarMensaje" runat="server" Text="Enviar Correo" CssClass="op-btn op-btn-primary" OnClick="btnCrmEnviarMensaje_Click" CausesValidation="false" />
                            </div>
                        </asp:Panel>
                    </div>
                    
                    <div id="tabNota" class="hub-content">
                        <div class="op-field"><asp:TextBox ID="txtCrmNota" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="3" placeholder="Escribe un comentario interno..." /></div>
                        <div style="text-align:right; margin-top:10px">
                            <asp:Button ID="btnCrmGuardarNota" runat="server" Text="Guardar Nota" CssClass="op-btn op-btn-primary" OnClick="btnCrmGuardarNota_Click" CausesValidation="false" style="background:#8b5cf6;" />
                        </div>
                    </div>
                    
                    <div id="tabLlamada" class="hub-content">
                        <div class="op-form-grid">
                            <div class="op-field">
                                <label>Resultado de Llamada</label>
                                <asp:DropDownList ID="ddlCrmIndicadorLlamada" runat="server" CssClass="op-select">
                                    <asp:ListItem Value="">Seleccione...</asp:ListItem>
                                    <asp:ListItem Value="No Contesta">No Contesta</asp:ListItem>
                                    <asp:ListItem Value="Volver a Llamar">Volver a Llamar</asp:ListItem>
                                    <asp:ListItem Value="Interesado">Interesado</asp:ListItem>
                                    <asp:ListItem Value="Rechazado">Rechazado</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="op-field"><label>Observaciones</label><asp:TextBox ID="txtCrmLlamadaObservacion" runat="server" CssClass="op-textarea" TextMode="MultiLine" Rows="2" /></div>
                        </div>
                        <div style="text-align:right; margin-top:10px">
                            <asp:Button ID="btnCrmGuardarLlamada" runat="server" Text="Registrar Llamada" CssClass="op-btn op-btn-primary" OnClick="btnCrmGuardarLlamada_Click" CausesValidation="false" style="background:#d97706;" />
                        </div>
                    </div>

                    <div id="tabActividad" class="hub-content">
                        <div class="op-form-grid" style="grid-template-columns: 1fr 1fr !important;">
                            <div class="op-field"><label>Fecha</label><asp:TextBox ID="txtFechaActividad" runat="server" CssClass="op-input" TextMode="Date" /></div>
                            <div class="op-field"><label>Hora</label><asp:TextBox ID="txtHoraActividad" runat="server" CssClass="op-input" TextMode="Time" /></div>
                            <div class="op-field"><label>Tipo</label><asp:DropDownList ID="ddlTipoActividad" runat="server" CssClass="op-select"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>Reunión</asp:ListItem><asp:ListItem>Correo</asp:ListItem><asp:ListItem>Seguimiento</asp:ListItem></asp:DropDownList></div>
                            <div class="op-field"><label>Asignar a</label><asp:DropDownList ID="ddlResponsableActividad" runat="server" CssClass="op-select" /></div>
                            <div class="op-field op-field-wide" style="grid-column: span 2 !important;"><label>Nota</label><asp:TextBox ID="txtNotaActividad" runat="server" CssClass="op-input" /></div>
                        </div>
                        <div style="text-align:right; margin-top:10px">
                             <asp:Button ID="btnCrmGuardarActividad" runat="server" Text="Programar Actividad" CssClass="op-btn op-btn-primary" OnClick="btnCrmGuardarActividad_Click" CausesValidation="false" style="background:#4f46e5;" />
                             <asp:Literal ID="litActividades" runat="server" />
                        </div>
                    </div>

                    <div class="crm-timeline-container">
                        <div class="crm-timeline-header">
                            <span class="crm-section-header" style="margin:0; padding:0;">L&iacute;nea de Tiempo</span>
                            <div style="display:flex; align-items:center; gap: 15px;">
                                <label style="font-size:12px; cursor:pointer; color:#475569;"><input type="checkbox" id="chkTimelineShowAll" checked="checked" onchange="filterTimeline()" style="vertical-align:middle; margin:0;" /> Mostrar todo</label>
                                <asp:LinkButton ID="btnSincronizarCorreos" runat="server" CssClass="op-btn op-btn-light" style="font-size:12px; padding:6px 12px; display:inline-flex; align-items:center; gap:6px;" OnClick="btnSincronizarCorreos_Click" CausesValidation="false">
                                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="23 4 23 10 17 10"></polyline><polyline points="1 20 1 14 7 14"></polyline><path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15"></path></svg>
                                    <span>Sincronizar Correos</span>
                                </asp:LinkButton>
                            </div>
                        </div>
                        <div id="timelineContainer">
                            <asp:Literal ID="litCrmTimeline" runat="server" />
                        </div>
                    </div>
                </asp:Panel>
            </div>
        </div>
</asp:Panel><asp:Panel ID="pnlTablero" runat="server">
            <div class="op-filter" data-filtros-auto="1">
                <asp:TextBox ID="txtFiltro" runat="server" CssClass="op-input" placeholder="Buscar por cliente, servicio o responsable" />
                <asp:DropDownList ID="ddlFiltroOrigen" runat="server" CssClass="op-select" style="max-width:180px"><asp:ListItem Value="">Todos los or&iacute;genes</asp:ListItem></asp:DropDownList>
                <asp:Button ID="btnFiltrar" runat="server" Text="Filtrar" CssClass="op-btn op-btn-light" OnClick="btnFiltrar_Click" CausesValidation="false" data-consultar-auto="1" />
            </div>
            <div class="op-metric-grid"><asp:Literal ID="litMetricas" runat="server" /></div>
            <div class="op-new-leads"><asp:Literal ID="litNuevosRegistros" runat="server" /></div>
            <div class="op-board"><asp:Literal ID="litTablero" runat="server" /></div>
            <div class="op-analytics"><div class="op-analytics-card"><h3>Casos por etapa</h3><asp:Literal ID="litForecast" runat="server" /></div><div class="op-analytics-card"><h3>Origen de seguimientos</h3><asp:Literal ID="litOrigenGrafico" runat="server" /></div><div class="op-analytics-card"><h3>Conversión del progreso</h3><asp:Literal ID="litConversion" runat="server" /></div></div>
        </asp:Panel>
    </div>
    
    <style>
            .op-layout { display: flex; flex-direction: column; gap: 20px; min-height: 85vh; background: #f8fafc; padding: 15px; border-radius: 0 0 8px 8px; border: 1px solid #e2e8f0; border-top: none; align-items: stretch; }
    .op-left { width: 100%; background: #fff; padding: 15px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }
    .op-center { width: 100%; background: #fff; display: flex; flex-direction: column; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); overflow:hidden; }
    
    @media (max-width: 1024px) {
        .op-left { max-width: 100%; max-height: none; flex: 1 1 100%; }
        .op-center { max-width: 100%; max-height: none; flex: 1 1 100%; }
        .op-layout { min-height: auto; }
    }
    
    .crm-details { border: 1px solid #e2e8f0; border-radius: 10px; background: #fff; margin-bottom: 12px; overflow: hidden; }
    .crm-details summary { padding: 12px 16px; background: #f8fafc; cursor: pointer; list-style: none; }
    .crm-details[open] summary { border-bottom: 1px solid #e2e8f0; }
    .crm-details > div { padding: 14px 16px !important; }
    .sc-estado-bar { padding: 12px 18px; border-bottom: 1px solid #e2e8f0; display: flex; gap: 12px; align-items: center; background: #f8fafc; flex-wrap: wrap; }
    .sc-wa-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; align-items: start; }
    .sc-wa-col { min-width: 0; }
    .sc-wa-col:first-child { border-right: 1px solid #e2e8f0; padding-right: 16px; }
    @media (max-width: 768px) {
        .sc-wa-grid { grid-template-columns: 1fr; }
        .sc-wa-col:first-child { border-right: none; border-bottom: 1px solid #e2e8f0; padding-right: 0; padding-bottom: 14px; }
    }
    .hub-tabs { display: flex; flex-wrap: wrap; border-bottom: 1px solid #e2e8f0; margin: 0; padding: 0 8px; list-style: none; background: #f8fafc; gap: 4px; }
    .hub-tab { display: inline-flex; align-items: center; gap: 7px; padding: 12px 16px; cursor: pointer; border-bottom: 2px solid transparent; color: #64748b; font-weight: 600; font-size: 13px; transition: all 0.15s ease; white-space: nowrap; }
    .hub-tab:hover { color: #0f172a; background: #eef2f6; }
    .hub-tab.active { border-bottom-color: #1e40af; color: #1e40af; background: #ffffff; }
    .hub-content { padding: 18px; background: #fff; border-bottom: 1px solid #e2e8f0; display: none; }
    .hub-content.active { display: block; }
    .crm-timeline-container { flex: 1; padding: 0 18px 18px 18px; background: #f8fafc; overflow-y: auto; min-height: 360px; }
    .crm-timeline-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 14px; position: sticky; top: 0; background: #f8fafc; padding: 16px 0 10px 0; border-bottom: 1px solid #e2e8f0; z-index: 10; flex-wrap: wrap; gap: 10px; }
    .crm-section-header { font-weight: 700; color: #0f172a; font-size: 15px; }
    #timelineContainer > div { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px; padding: 12px 14px; margin-bottom: 10px; box-shadow: 0 2px 6px rgba(15, 23, 42, 0.03); }
    
    
    .op-field-full, .op-field-wide { grid-column: span 1 !important; }
    .op-section-title { font-size: 13px !important; padding: 6px 10px !important; margin-top: 10px !important; background: #e2e8f0; border-radius: 4px; font-weight:bold; }
    .op-stage-detail { margin-top: 15px; border-top: 1px dashed #cbd5e1; padding-top:10px; }
    
    details.crm-details summary::marker { content: ""; display:none; }
    details.crm-details summary::-webkit-details-marker { display:none; }
    details.crm-details summary:after { content: "\25BC"; font-size:10px; float:right; margin-top:2px; }
    details.crm-details[open] summary:after { content: "\25B2"; }
    </style>
    
        <script>
        function onCorreoChanged(sender, args) {
            var dest = document.querySelector('[id$=txtCrmDestinatario]');
            if (dest) dest.value = sender.get_text();
        }
        
        var currentTimelineTab = 'WHATSAPP';
        function filterTimeline() {
            var showAll = document.getElementById('chkTimelineShowAll');
            if (!showAll) return;
            
            var items = document.querySelectorAll('#timelineContainer li');
            for (var i = 0; i < items.length; i++) {
                if (showAll.checked) {
                    items[i].style.display = 'block';
                } else {
                    var type = items[i].getAttribute('data-type') || '';
                    if (currentTimelineTab && type.indexOf(currentTimelineTab) !== -1) {
                        items[i].style.display = 'block';
                    } else {
                        items[i].style.display = 'none';
                    }
                }
            }
        }

        function openHubTab(tabName, elmnt) {
            var i, tabcontent, tablinks;
            tabcontent = document.getElementsByClassName('hub-content');
            for (i = 0; i < tabcontent.length; i++) {
                tabcontent[i].style.display = 'none';
            }
            tablinks = document.getElementsByClassName('hub-tab');
            for (i = 0; i < tablinks.length; i++) {
                tablinks[i].className = tablinks[i].className.replace(' active', '');
            }
            document.getElementById(tabName).style.display = 'block';
            elmnt.className += ' active';
            
            if (tabName === 'tabWhatsapp') currentTimelineTab = 'WHATSAPP';
            else if (tabName === 'tabCorreo') currentTimelineTab = 'EMAIL';
            else if (tabName === 'tabNota') currentTimelineTab = 'NOTA';
            else if (tabName === 'tabLlamada') currentTimelineTab = 'LLAMADA';
            else if (tabName === 'tabActividad') currentTimelineTab = 'ACTIVIDAD';
            
            filterTimeline();
        }
        
        function sendWhatsApp() {
            var phone = document.querySelector('[id$=txtClientePotencialTelefono]');
            var msg = document.querySelector('[id$=txtCrmMensajeWA]');
            
            if(phone && phone.value && msg && msg.value) {
                var num = phone.value.replace(/[^0-9]/g, '');
                if(num.startsWith('0') && num.length === 10) num = '593' + num.substring(1);
                var url = 'https://api.whatsapp.com/send?phone=' + num + '&text=' + encodeURIComponent(msg.value);
                window.open(url, '_blank');
            } else {
                alert('Ingrese el tel&eacute;fono del cliente (columna izquierda) y el mensaje a enviar.');
            }
        }
    </script>
</asp:Content>
