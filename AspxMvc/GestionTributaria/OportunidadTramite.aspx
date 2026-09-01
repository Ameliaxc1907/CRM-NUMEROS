<%@ Page Title="Crear oportunidad de trámite" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="OportunidadTramite.aspx.cs" Inherits="AspxMvc.GestionTributaria.OportunidadTramite" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="OportunidadTramiteHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .ot-page{max-width:1280px;margin:0 auto;padding:24px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.ot-header{display:flex;align-items:flex-start;justify-content:space-between;gap:18px;margin-bottom:20px}.ot-kicker{display:block;color:#1d5fd1;font-size:11px;font-weight:800;letter-spacing:.08em;text-transform:uppercase}.ot-header h1{margin:5px 0 6px;color:#123d67;font-size:27px}.ot-header p{margin:0;color:#5d748d;font-size:14px}.ot-btn{border:0;border-radius:8px;padding:11px 16px;font-size:13px;font-weight:800;cursor:pointer;text-decoration:none}.ot-btn-primary,.ot-btn-send{background:#1d5fd1;color:#fff;box-shadow:0 6px 14px rgba(29,95,209,.18)}.ot-btn-primary:hover,.ot-btn-send:hover{background:#174da9}.ot-btn-secondary{background:#eff5fb;color:#1b548d;border:1px solid #c6d9eb}.ot-form,.ot-list{border:1px solid #d6e3f0;border-radius:14px;background:#fff;box-shadow:0 9px 24px rgba(23,71,127,.06);overflow:hidden}.ot-list{margin-top:20px}.ot-form-head,.ot-list-head{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:16px 20px;border-bottom:1px solid #e2ecf5;background:#f8fbff}.ot-form-head-icon{display:flex;align-items:center;justify-content:center;width:36px;height:36px;border-radius:10px;background:#e8f1ff;color:#1d5fd1}.ot-form-head-icon svg{width:20px;height:20px}.ot-form-head h2,.ot-list-head h2{margin:0;color:#17477f;font-size:16px}.ot-form-head p,.ot-list-head p{margin:3px 0 0;color:#617c9e;font-size:12px}.ot-form-body{padding:20px}.ot-grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:16px 18px}.ot-field{min-width:0}.ot-field-wide{grid-column:span 2}.ot-field-full{grid-column:1/-1}.ot-field label,.ot-filter label{display:block;margin-bottom:6px;color:#405e7b;font-size:12px;font-weight:800;text-transform:uppercase;letter-spacing:.03em}.ot-required{color:#dc2626}.ot-input,.ot-select{width:100%;box-sizing:border-box;border:1px solid #bfd2e5;border-radius:8px;background:#fff;color:#17324d;font:inherit;font-size:13px;height:42px;padding:0 11px}.ot-input:focus,.ot-select:focus{border-color:#1d5fd1;box-shadow:0 0 0 3px rgba(29,95,209,.12);outline:0}.ot-readonly{display:flex;align-items:center;min-height:42px;box-sizing:border-box;padding:0 11px;border:1px solid #d7e3ef;border-radius:8px;background:#f5f8fb;color:#5b7189;font-size:13px;font-weight:700}.ot-readonly-empty{color:#9aabbc;font-weight:500}.ot-client-search{display:flex;gap:8px}.ot-client-search .ot-input{flex:1}.ot-client-result{margin-top:9px;color:#51708d;font-size:12px}.ot-client-results{margin-top:10px;border:1px solid #d5e3f0;border-radius:8px;overflow:hidden}.ot-note{display:flex;align-items:flex-start;gap:9px;margin-top:18px;padding:12px 14px;border:1px solid #d5e5f8;border-radius:9px;background:#f4f8ff;color:#45678a;font-size:12px;line-height:1.45}.ot-note svg{width:18px;height:18px;flex:0 0 auto;color:#1d5fd1}.ot-actions{display:flex;justify-content:flex-end;gap:10px;margin-top:20px;padding-top:16px;border-top:1px solid #e4edf5}.ot-message{display:block;margin:0 0 16px;padding:11px 13px;border-radius:8px;font-size:13px}.ot-message.ok{background:#ecfdf3;color:#167044;border:1px solid #b7e7ca}.ot-message.error{background:#fff4f4;color:#b42318;border:1px solid #fecaca}.ot-filter{padding:16px 20px 10px;background:#fff}.ot-filter-row{display:flex;gap:8px;align-items:center}.ot-filter .ot-input{max-width:680px}.ot-filter-results{display:block;margin-top:10px;color:#617c9e;font-size:12px}.ot-table{width:100%;border-collapse:collapse;font-size:12px}.ot-table th{padding:11px 10px;background:#f1f6fb;color:#486785;text-align:left;font-size:11px;text-transform:uppercase;letter-spacing:.03em}.ot-table td{padding:10px;border-top:1px solid #e2ecf5;vertical-align:middle}.ot-table .ot-input{min-width:100px;height:35px}.ot-table .ot-btn{padding:8px 10px;font-size:11px;white-space:nowrap}.ot-table-wrap{overflow:auto}.ot-link-danger{color:#c2272d;background:transparent;border:0;font-weight:800;cursor:pointer;padding:6px}.ot-empty{padding:25px;text-align:center;color:#6d839c}.ot-period{display:grid;grid-template-columns:1fr 1fr;gap:8px}.ot-period-caption{margin:0 0 7px;color:#6d839c;font-size:11px;font-weight:700}@media(max-width:850px){.ot-grid{grid-template-columns:1fr 1fr}.ot-field-wide{grid-column:span 2}}@media(max-width:620px){.ot-page{padding:14px}.ot-header{display:block}.ot-header .ot-btn{margin-top:12px}.ot-grid{grid-template-columns:1fr}.ot-field-wide,.ot-field-full{grid-column:auto}.ot-form-body{padding:15px}.ot-client-search,.ot-filter-row{display:block}.ot-client-search .ot-btn,.ot-filter-row .ot-btn{margin-top:8px}.ot-filter .ot-input{max-width:none}}
        .ot-page{max-width:1360px;padding:32px;background:linear-gradient(135deg,#f7fbff 0,#eaf4fc 100%);border-radius:20px}.ot-header{position:relative;align-items:center;min-height:128px;padding:25px 28px;margin:0 0 26px;border:1px solid #d8e8f6;border-radius:18px;background:linear-gradient(110deg,#fff 0,#f6fbff 62%,#e8f3ff 100%);box-shadow:0 12px 28px rgba(29,78,124,.07)}.ot-header:after{position:absolute;right:22%;top:0;width:135px;height:5px;border-radius:0 0 8px 8px;background:#2471e5;content:""}.ot-header-copy{position:relative;padding-left:18px}.ot-header-copy:before{position:absolute;left:0;top:6px;bottom:7px;width:4px;border-radius:4px;background:#2471e5;content:""}.ot-header-action{display:flex;align-items:flex-end;flex-direction:column;gap:7px}.ot-header-caption,.ot-form-chip{color:#3971b4;font-size:10px;font-weight:800;letter-spacing:.08em;text-transform:uppercase}.ot-kicker{color:#1c64d8}.ot-header h1{font-size:32px;letter-spacing:-.03em}.ot-header p{font-size:15px}.ot-btn{border-radius:10px;transition:transform .18s ease,box-shadow .18s ease}.ot-btn:hover{transform:translateY(-1px)}.ot-header .ot-btn-primary{padding:14px 20px;border:1px solid #1459c5;background:#1f69df;box-shadow:0 10px 19px rgba(31,105,223,.2)}.ot-form,.ot-list{border-color:#d8e7f5;box-shadow:0 16px 34px rgba(29,78,124,.09)}.ot-form-head{justify-content:flex-start;padding:20px 26px;background:linear-gradient(90deg,#f8fbff,#eef6ff)}.ot-form-head-icon{width:42px;height:42px;flex:0 0 42px;background:#dcecff}.ot-form-head h2,.ot-list-head h2{font-size:19px}.ot-form-body{padding:27px}.ot-grid{grid-template-columns:repeat(12,minmax(0,1fr));gap:22px}.ot-process,.ot-ingreso,.ot-entrega{grid-column:span 4}.ot-client-field{grid-column:1/-1}.ot-linea,.ot-servicio{grid-column:span 6}.ot-tasa{grid-column:span 5}.ot-rango{grid-column:span 7}.ot-field label{color:#345676}.ot-input,.ot-select{height:46px;border-color:#bed7ed;border-radius:10px;background:#fcfeff}.ot-readonly{min-height:46px;border-radius:10px;background:#f4f8fc}.ot-client-field{padding:18px;border:1px solid #cfe1f3;border-radius:14px;background:linear-gradient(135deg,#fff,#eff7ff)}.ot-client-guide{display:flex;gap:11px;align-items:flex-start;margin:0 0 13px;color:#476b8f;font-size:12px;line-height:1.5}.ot-client-step{display:flex;align-items:center;justify-content:center;width:25px;height:25px;flex:0 0 25px;border-radius:50%;background:#dcecff;color:#1760c8;font-weight:800}.ot-client-actions{display:flex;align-items:center;gap:10px;margin-top:11px}.ot-client-actions .ot-btn{padding:10px 14px}.ot-client-hint{color:#69819a;font-size:12px}.ot-client-result{display:block;padding:10px 12px;border-radius:8px;background:#eaf5ff;color:#1c5c91;font-weight:700}.ot-client-result:empty{display:none}.ot-client-results{margin-top:13px;box-shadow:0 9px 20px rgba(29,78,124,.09)}.ot-client-results .ot-table th:last-child,.ot-client-results .ot-table td:last-child{width:72px;text-align:center}.ot-period{gap:14px}.ot-period>div{padding:13px;border:1px solid #dbe8f4;border-radius:11px;background:#fbfdff}.ot-note{margin-top:24px;border-radius:11px;background:#f0f7ff}.ot-actions{margin-top:24px}.ot-btn-send{min-width:156px;padding:13px 21px}.ot-list{margin-top:28px}.ot-list-head{padding:21px 26px;background:linear-gradient(90deg,#f8fbff,#f1f7ff)}.ot-filter{padding:19px 26px 15px;background:#fff}.ot-filter-row{gap:10px}.ot-filter .ot-input{max-width:none;flex:1}.ot-filter-results{font-weight:600}.ot-table th{padding:14px 12px;background:#edf5fc;color:#385d7d}.ot-table td{padding:13px 12px}.ot-table tbody tr{transition:background .15s ease}.ot-table tbody tr:hover{background:#f8fbff}.ot-table .ot-input{border-radius:8px;background:#fcfeff}.ot-link-danger{border-radius:7px}.ot-link-danger:hover{background:#fff0f0}@media(max-width:980px){.ot-grid{grid-template-columns:repeat(2,minmax(0,1fr))}.ot-process,.ot-ingreso,.ot-entrega,.ot-client-field,.ot-linea,.ot-servicio,.ot-tasa,.ot-rango{grid-column:span 1}.ot-client-field,.ot-servicio,.ot-rango{grid-column:span 2}}@media(max-width:620px){.ot-page{padding:14px;border-radius:0}.ot-header{display:block;min-height:0;padding:21px 18px}.ot-header-action{align-items:flex-start;margin-top:17px}.ot-header .ot-btn{margin-top:0}.ot-header:after{right:18px}.ot-form-head,.ot-list-head,.ot-form-body,.ot-filter{padding-left:16px;padding-right:16px}.ot-grid{grid-template-columns:1fr}.ot-process,.ot-ingreso,.ot-entrega,.ot-client-field,.ot-linea,.ot-servicio,.ot-tasa,.ot-rango{grid-column:span 1}.ot-client-actions{align-items:flex-start;flex-direction:column}.ot-header h1{font-size:27px}}
    </style>
</asp:Content>

<asp:Content ID="OportunidadTramiteBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="ot-page">
        <div class="ot-header">
            <div class="ot-header-copy">
                <span class="ot-kicker">Análisis · Gestión de trámites</span>
                <h1>Oportunidad de trámite</h1>
                <p>Registre la información inicial para una nueva oportunidad de trámite.</p>
            </div>
            <div class="ot-header-action"><span class="ot-header-caption">Nueva solicitud</span><asp:Button ID="btnIngresarOportunidad" runat="server" Text="Ingresar oportunidad de trámite" CssClass="ot-btn ot-btn-primary" OnClick="btnIngresarOportunidad_Click" CausesValidation="false" /></div>
        </div>

        <asp:Panel ID="pnlFormulario" runat="server" Visible="false" CssClass="ot-form">
            <div class="ot-form-head">
                <span class="ot-form-head-icon" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="4" y="5" width="16" height="15" rx="2"></rect><path d="M8 3v4m8-4v4M4 10h16M8 15h4"></path></svg></span>
                <div><span class="ot-form-chip">Registro inicial</span><h2>Ingresar oportunidad de trámite</h2><p>Complete los datos básicos; el proceso y la fecha de ingreso se generan automáticamente.</p></div>
            </div>
            <div class="ot-form-body">
                <div class="ot-grid">
                    <div class="ot-field ot-process">
                        <label>Número de proceso</label>
                        <div class="ot-readonly"><asp:Label ID="lblNumeroProceso" runat="server" /></div>
                    </div>
                    <div class="ot-field ot-ingreso">
                        <label>Fecha de ingreso</label>
                        <asp:TextBox ID="txtFechaIngreso" runat="server" CssClass="ot-input" ReadOnly="true" />
                    </div>
                    <div class="ot-field ot-entrega">
                        <label>Fecha de entrega</label>
                        <asp:TextBox ID="txtFechaEntrega" runat="server" CssClass="ot-input" TextMode="Date" />
                    </div>
                    <div class="ot-field ot-client-field">
                        <label>Razón social <span class="ot-required">*</span></label>
                        <asp:HiddenField ID="hdnClienteId" runat="server" />
                        <div class="ot-client-guide"><span class="ot-client-step">1</span><span>Escriba la razón social. Si el cliente ya existe, busque y selecciónelo; si no aparece, podrá continuar y se registrará como cliente provisional.</span></div>
                        <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="ot-input" MaxLength="150" placeholder="Ej.: Empresa Ejemplo S.A." />
                        <div class="ot-client-actions">
                            <asp:Button ID="btnBuscarCliente" runat="server" Text="Buscar coincidencias" CssClass="ot-btn ot-btn-secondary" CausesValidation="false" OnClick="btnBuscarCliente_Click" />
                            <asp:Button ID="btnCambiarCliente" runat="server" Text="Cambiar selección" CssClass="ot-btn ot-btn-secondary" CausesValidation="false" OnClick="btnCambiarCliente_Click" Visible="false" />
                            <span class="ot-client-hint">La búsqueda es opcional; no hay duplicación si selecciona un cliente existente.</span>
                        </div>
                        <asp:Label ID="lblClienteSeleccionado" runat="server" CssClass="ot-client-result" />
                        <asp:Panel ID="pnlClientesEncontrados" runat="server" Visible="false" CssClass="ot-client-results">
                            <asp:GridView ID="gvClientesEncontrados" runat="server" CssClass="ot-table" AutoGenerateColumns="false" DataKeyNames="codCliente" OnRowCommand="gvClientesEncontrados_RowCommand" EmptyDataText="No hay clientes activos con ese dato; al guardar se creará un cliente provisional.">
                                <Columns>
                                    <asp:BoundField DataField="nombreRazonSocial" HeaderText="Cliente" />
                                    <asp:BoundField DataField="numeroIdentificacion" HeaderText="Identificación" />
                                    <asp:TemplateField><ItemTemplate><asp:LinkButton ID="btnSeleccionarCliente" runat="server" Text="Usar" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("codCliente") %>' CssClass="ot-btn ot-btn-secondary" CausesValidation="false" /></ItemTemplate></asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </asp:Panel>
                    </div>
                    <div class="ot-field ot-linea">
                        <label>Línea de servicio <span class="ot-required">*</span></label>
                        <asp:DropDownList ID="ddlLineaServicio" runat="server" CssClass="ot-select" AutoPostBack="true" OnSelectedIndexChanged="ddlLineaServicio_SelectedIndexChanged" />
                    </div>
                    <div class="ot-field ot-servicio">
                        <label>Servicio <span class="ot-required">*</span></label>
                        <asp:DropDownList ID="ddlServicio" runat="server" CssClass="ot-select" />
                    </div>
                    <div class="ot-field ot-tasa">
                        <label>Tasa</label>
                        <div class="ot-readonly ot-readonly-empty"></div>
                    </div>
                    <div class="ot-field ot-rango">
                        <label>Rango del trámite <span class="ot-required">*</span></label>
                        <div class="ot-period">
                            <div><p class="ot-period-caption">Desde</p><asp:DropDownList ID="ddlMesDesde" runat="server" CssClass="ot-select" /><asp:DropDownList ID="ddlAnioDesde" runat="server" CssClass="ot-select" style="margin-top:8px" /></div>
                            <div><p class="ot-period-caption">Hasta</p><asp:DropDownList ID="ddlMesHasta" runat="server" CssClass="ot-select" /><asp:DropDownList ID="ddlAnioHasta" runat="server" CssClass="ot-select" style="margin-top:8px" /></div>
                        </div>
                    </div>
                </div>
                <div class="ot-note"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 10v5M12 7h.01"></path></svg><span>Al enviar, se guardará la oportunidad. Si no eligió una coincidencia, se creará un cliente provisional solo con la razón social indicada.</span></div>
                <div class="ot-actions"><asp:Button ID="btnEnviar" runat="server" Text="Guardar oportunidad" CssClass="ot-btn ot-btn-send" OnClick="btnEnviar_Click" /></div>
            </div>
        </asp:Panel>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" />
        <section class="ot-list">
            <div class="ot-list-head"><div><h2>Trámites registrados</h2><p>Los datos del cliente, servicio y período quedan como consulta. Número de trámite y valor solicitado se actualizan aquí.</p></div></div>
            <div class="ot-filter"><label>Buscar</label><div class="ot-filter-row"><asp:TextBox ID="txtBuscar" runat="server" CssClass="ot-input" placeholder="Cliente, servicio, proceso o período" /><asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="ot-btn ot-btn-primary" CausesValidation="false" OnClick="btnBuscar_Click" /><asp:Button ID="btnLimpiarBusqueda" runat="server" Text="Limpiar" CssClass="ot-btn ot-btn-secondary" CausesValidation="false" OnClick="btnLimpiarBusqueda_Click" /></div><asp:Label ID="lblResultados" runat="server" CssClass="ot-filter-results" /></div>
            <div class="ot-table-wrap"><asp:GridView ID="gvTramites" runat="server" CssClass="ot-table" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTramites_RowCommand" EmptyDataText="Aún no hay oportunidades de trámite registradas."><Columns>
                <asp:BoundField DataField="NumeroProceso" HeaderText="Proceso" />
                <asp:BoundField DataField="Cliente" HeaderText="Razón social" />
                <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                <asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" />
                <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" />
                <asp:TemplateField HeaderText="Número de trámite"><ItemTemplate><asp:TextBox ID="txtNumeroTramite" runat="server" CssClass="ot-input" MaxLength="100" Text='<%# Bind("NumeroTramite") %>' /></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Valor solicitado"><ItemTemplate><asp:TextBox ID="txtValorSolicitado" runat="server" CssClass="ot-input" MaxLength="18" Text='<%# Bind("ValorSolicitado") %>' /></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Acciones"><ItemTemplate><asp:Button ID="btnActualizar" runat="server" Text="Guardar datos" CssClass="ot-btn ot-btn-secondary" CommandName="ActualizarDatos" CommandArgument='<%# Eval("Id") %>' /><asp:LinkButton ID="btnEliminar" runat="server" Text="Eliminar" CssClass="ot-link-danger" CommandName="EliminarTramite" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" OnClientClick="return confirm('¿Eliminar esta oportunidad de trámite?');" /></ItemTemplate></asp:TemplateField>
            </Columns></asp:GridView></div>
        </section>
    </div>
</asp:Content>
