<%@ Page Title="Crear oportunidad de trámite" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="OportunidadTramite.aspx.cs" Inherits="AspxMvc.GestionTributaria.OportunidadTramite" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="OportunidadTramiteHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .ot-page{max-width:1280px;margin:0 auto;padding:24px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.ot-header{display:flex;align-items:flex-start;justify-content:space-between;gap:18px;margin-bottom:20px}.ot-kicker{display:block;color:#1d5fd1;font-size:11px;font-weight:800;letter-spacing:.08em;text-transform:uppercase}.ot-header h1{margin:5px 0 6px;color:#123d67;font-size:27px}.ot-header p{margin:0;color:#5d748d;font-size:14px}.ot-btn{border:0;border-radius:8px;padding:11px 16px;font-size:13px;font-weight:800;cursor:pointer}.ot-btn-primary{background:#1d5fd1;color:#fff;box-shadow:0 6px 14px rgba(29,95,209,.18)}.ot-btn-primary:hover{background:#174da9}.ot-form{border:1px solid #d6e3f0;border-radius:14px;background:#fff;box-shadow:0 9px 24px rgba(23,71,127,.06);overflow:hidden}.ot-form-head{display:flex;align-items:center;gap:12px;padding:16px 20px;border-bottom:1px solid #e2ecf5;background:#f8fbff}.ot-form-head-icon{display:flex;align-items:center;justify-content:center;width:36px;height:36px;border-radius:10px;background:#e8f1ff;color:#1d5fd1}.ot-form-head-icon svg{width:20px;height:20px}.ot-form-head h2{margin:0;color:#17477f;font-size:16px}.ot-form-head p{margin:3px 0 0;color:#617c9e;font-size:12px}.ot-form-body{padding:20px}.ot-grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:16px 18px}.ot-field{min-width:0}.ot-field-wide{grid-column:span 2}.ot-field-full{grid-column:1/-1}.ot-field label{display:block;margin-bottom:6px;color:#405e7b;font-size:12px;font-weight:800;text-transform:uppercase;letter-spacing:.03em}.ot-required{color:#dc2626}.ot-input,.ot-select,.ot-textarea{width:100%;box-sizing:border-box;border:1px solid #bfd2e5;border-radius:8px;background:#fff;color:#17324d;font:inherit;font-size:13px}.ot-input,.ot-select{height:42px;padding:0 11px}.ot-textarea{min-height:94px;padding:10px 11px;resize:vertical}.ot-input:focus,.ot-select:focus,.ot-textarea:focus{border-color:#1d5fd1;box-shadow:0 0 0 3px rgba(29,95,209,.12);outline:0}.ot-readonly{display:flex;align-items:center;min-height:42px;box-sizing:border-box;padding:0 11px;border:1px solid #d7e3ef;border-radius:8px;background:#f5f8fb;color:#5b7189;font-size:13px;font-weight:700}.ot-readonly-empty{color:#9aabbc;font-weight:500}.ot-client .racTokenList{min-height:42px!important;border:1px solid #bfd2e5!important;border-radius:8px!important;background:#fff!important;padding:4px 8px!important;box-sizing:border-box}.ot-client .racInput{font-size:13px!important}.ot-client .racToken{background:#eaf3ff!important;border-color:#b8d1f0!important;color:#17477f!important}.ot-note{display:flex;align-items:flex-start;gap:9px;margin-top:18px;padding:12px 14px;border:1px solid #d5e5f8;border-radius:9px;background:#f4f8ff;color:#45678a;font-size:12px;line-height:1.45}.ot-note svg{width:18px;height:18px;flex:0 0 auto;color:#1d5fd1}.ot-actions{display:flex;justify-content:flex-end;gap:10px;margin-top:20px;padding-top:16px;border-top:1px solid #e4edf5}.ot-btn-send{background:#1d5fd1;color:#fff}.ot-btn-send:hover{background:#174da9}@media(max-width:850px){.ot-grid{grid-template-columns:1fr 1fr}.ot-field-wide{grid-column:span 2}}@media(max-width:620px){.ot-page{padding:14px}.ot-header{display:block}.ot-header .ot-btn{margin-top:12px}.ot-grid{grid-template-columns:1fr}.ot-field-wide,.ot-field-full{grid-column:auto}.ot-form-body{padding:15px}}
    </style>
</asp:Content>

<asp:Content ID="OportunidadTramiteBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="ot-page">
        <div class="ot-header">
            <div>
                <span class="ot-kicker">Análisis · Gestión de trámites</span>
                <h1>Oportunidad de trámite</h1>
                <p>Registre la información inicial para una nueva oportunidad de trámite.</p>
            </div>
            <asp:Button ID="btnIngresarOportunidad" runat="server" Text="Ingresar oportunidad de trámite" CssClass="ot-btn ot-btn-primary" OnClick="btnIngresarOportunidad_Click" CausesValidation="false" />
        </div>

        <asp:Panel ID="pnlFormulario" runat="server" Visible="false" CssClass="ot-form">
            <div class="ot-form-head">
                <span class="ot-form-head-icon" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="4" y="5" width="16" height="15" rx="2"></rect><path d="M8 3v4m8-4v4M4 10h16M8 15h4"></path></svg></span>
                <div><h2>Ingresar oportunidad de trámite</h2><p>Los campos de fecha y proceso se preparan automáticamente.</p></div>
            </div>
            <div class="ot-form-body">
                <div class="ot-grid">
                    <div class="ot-field">
                        <label>Número de proceso</label>
                        <div class="ot-readonly">Pendiente de envío</div>
                    </div>
                    <div class="ot-field">
                        <label>Fecha de ingreso</label>
                        <asp:TextBox ID="txtFechaIngreso" runat="server" CssClass="ot-input" ReadOnly="true" />
                    </div>
                    <div class="ot-field">
                        <label>Fecha de entrega</label>
                        <asp:TextBox ID="txtFechaEntrega" runat="server" CssClass="ot-input" TextMode="Date" />
                    </div>
                    <div class="ot-field ot-field-wide">
                        <label>Razón social <span class="ot-required">*</span></label>
                        <telerik:RadAutoCompleteBox ID="acbCliente" runat="server" Width="100%" CssClass="ot-client" AllowCustomEntry="False" InputType="Token" DataSourceID="SqlClientes" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Busque y seleccione un cliente" OnDataSourceSelect="acbCliente_DataSourceSelect"></telerik:RadAutoCompleteBox>
                        <asp:SqlDataSource ID="SqlClientes" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT TOP 80 codCliente, nombreRazonSocial FROM CLIENTES WHERE estado = 'A' AND (nombreRazonSocial LIKE @filtro OR numeroIdentificacion LIKE @filtro) ORDER BY nombreRazonSocial"><SelectParameters><asp:Parameter Name="filtro" DefaultValue="%" /></SelectParameters></asp:SqlDataSource>
                    </div>
                    <div class="ot-field">
                        <label>Línea de servicio <span class="ot-required">*</span></label>
                        <asp:DropDownList ID="ddlLineaServicio" runat="server" CssClass="ot-select" AutoPostBack="true" OnSelectedIndexChanged="ddlLineaServicio_SelectedIndexChanged" />
                    </div>
                    <div class="ot-field ot-field-wide">
                        <label>Servicio <span class="ot-required">*</span></label>
                        <asp:DropDownList ID="ddlServicio" runat="server" CssClass="ot-select" />
                    </div>
                    <div class="ot-field">
                        <label>Tasa</label>
                        <div class="ot-readonly ot-readonly-empty"></div>
                    </div>
                    <div class="ot-field">
                        <label>Número de trámite</label>
                        <asp:TextBox ID="txtNumeroTramite" runat="server" CssClass="ot-input" placeholder="Ingrese el número de trámite" />
                    </div>
                    <div class="ot-field ot-field-full">
                        <label>Detalle <span class="ot-required">*</span></label>
                        <asp:TextBox ID="txtDetalle" runat="server" CssClass="ot-textarea" TextMode="MultiLine" Rows="4" placeholder="Describa el detalle de la oportunidad de trámite" />
                    </div>
                </div>
                <div class="ot-note"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 10v5M12 7h.01"></path></svg><span>Enviar está disponible como vista previa; todavía no crea ni modifica registros.</span></div>
                <div class="ot-actions"><button type="button" class="ot-btn ot-btn-send">Enviar</button></div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
