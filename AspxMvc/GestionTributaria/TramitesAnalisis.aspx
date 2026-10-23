<%@ Page Title="Órdenes en Análisis" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="TramitesAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.TramitesAnalisis" Culture="es-EC" UICulture="es-EC" %>
<%@ Register Src="~/GestionTributaria/OrdenesDevolucionesGestion.ascx" TagPrefix="od" TagName="Gestion" %>

<asp:Content ID="TramitesAnalisisHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .ta-page{max-width:1360px;margin:0 auto;padding:30px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.ta-header{padding:25px 28px;border:1px solid #d8e8f6;border-radius:18px;background:linear-gradient(110deg,#fff,#eef7ff);box-shadow:0 12px 28px rgba(29,78,124,.07)}.ta-kicker{display:block;color:#1c64d8;font-size:11px;font-weight:800;letter-spacing:.09em;text-transform:uppercase}.ta-header h1{margin:6px 0;color:#083b68;font-size:30px}.ta-header p{margin:0;color:#52708f}.ta-card{margin-top:25px;border:1px solid #d8e7f5;border-radius:15px;background:#fff;box-shadow:0 14px 30px rgba(29,78,124,.08);overflow:hidden}.ta-card-head{padding:21px 25px;border-bottom:1px solid #dfebf6;background:#f7fbff}.ta-card-head h2{margin:0;color:#0c477c;font-size:19px}.ta-card-head p{margin:6px 0 0;color:#5e7893;font-size:13px}.ta-filter{padding:18px 25px}.ta-filter label{display:block;margin-bottom:6px;color:#355b7d;font-size:12px;font-weight:800;letter-spacing:.04em;text-transform:uppercase}.ta-filter-row{display:flex;gap:10px}.ta-input,.ta-observacion{width:100%;box-sizing:border-box;padding:11px 13px;border:1px solid #c6d9eb;border-radius:11px;background:#fbfdff;color:#17324d;font:inherit;transition:border-color .18s ease,box-shadow .18s ease,background .18s ease}.ta-input{height:44px}.ta-observacion{min-height:98px;resize:vertical;line-height:1.5}.ta-input:hover,.ta-observacion:hover{border-color:#9fc0df;background:#fff}.ta-input:focus,.ta-observacion:focus{border-color:#2a72d4;box-shadow:0 0 0 4px rgba(42,114,212,.11);background:#fff;outline:0}.ta-btn{border:1px solid #1d61bc;border-radius:10px;padding:10px 15px;background:linear-gradient(180deg,#2a78e6,#1b63c9);color:#fff;font-weight:800;cursor:pointer;white-space:nowrap;box-shadow:0 4px 10px rgba(27,99,201,.15);transition:transform .15s ease,box-shadow .15s ease,background .15s ease,border-color .15s ease}.ta-btn:hover{background:linear-gradient(180deg,#236ed9,#1758b8);box-shadow:0 7px 16px rgba(27,99,201,.22);transform:translateY(-1px)}.ta-btn:active{transform:translateY(0)}.ta-btn-secondary{border-color:#b7cde1;background:#fff;color:#164f84;box-shadow:0 2px 6px rgba(31,72,111,.08)}.ta-btn-secondary:hover{border-color:#75a6d4;background:#f4f9ff;color:#0e4a82;box-shadow:0 5px 12px rgba(31,72,111,.12)}.ta-btn-small{padding:7px 11px;font-size:12px}.ta-count{display:block;margin-top:10px;color:#5c7897;font-size:12px;font-weight:600}.ta-table-wrap{overflow:auto}.ta-table{width:100%;border-collapse:collapse;font-size:13px}.ta-table th{padding:14px 12px;background:#edf5fc;color:#385d7d;font-size:11px;text-align:left;letter-spacing:.04em;text-transform:uppercase}.ta-table td{padding:14px 12px;border-top:1px solid #e0ebf5;vertical-align:middle}.ta-table tbody tr:hover{background:#f8fbff}.ta-message{display:block;margin-top:18px;padding:12px 14px;border-radius:9px;font-size:13px}.ta-message.ok{border:1px solid #bce5ca;background:#edfcf3;color:#157447}.ta-message.error{border:1px solid #fecaca;background:#fff4f4;color:#b42318}

        .ta-modal-backdrop{position:fixed;z-index:10000;inset:0;display:flex;align-items:center;justify-content:center;padding:22px;background:rgba(5,23,45,.66);backdrop-filter:blur(8px);-webkit-backdrop-filter:blur(8px)}
        .ta-modal{position:relative;width:min(980px,96vw);max-height:92vh;border:1px solid rgba(180,207,232,.9);border-radius:26px;background:#f8fbff;box-shadow:0 38px 110px rgba(2,22,48,.42),0 12px 34px rgba(20,79,132,.14);overflow:hidden;display:flex;flex-direction:column;animation:taModalIn .22s ease-out}
        @keyframes taModalIn{from{opacity:0;transform:translateY(12px) scale(.985)}to{opacity:1;transform:translateY(0) scale(1)}}
        .ta-modal-head{position:relative;display:grid;grid-template-columns:auto minmax(0,1fr) auto;gap:18px;align-items:center;padding:24px 28px;background:linear-gradient(125deg,#0b3d70 0%,#125a9d 50%,#2278c9 100%);overflow:hidden;border-bottom:0}
        .ta-modal-head:before,.ta-modal-head:after{content:"";position:absolute;border-radius:50%;pointer-events:none}.ta-modal-head:before{width:250px;height:250px;right:-80px;top:-145px;background:rgba(255,255,255,.10)}.ta-modal-head:after{width:150px;height:150px;right:90px;bottom:-120px;border:22px solid rgba(255,255,255,.06)}
        .ta-modal-icon{position:relative;z-index:1;display:grid;place-items:center;width:58px;height:58px;border-radius:18px;background:rgba(255,255,255,.14);border:1px solid rgba(255,255,255,.3);box-shadow:inset 0 1px 0 rgba(255,255,255,.35),0 10px 25px rgba(0,31,68,.22);color:#fff}.ta-modal-icon svg{width:28px;height:28px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}
        .ta-modal-title{position:relative;z-index:1;min-width:0}.ta-modal-eyebrow{display:inline-flex;align-items:center;gap:7px;margin-bottom:5px;color:#cfe8ff;font-size:10px;font-weight:900;letter-spacing:.14em;text-transform:uppercase}.ta-modal-eyebrow:before{content:"";width:18px;height:2px;border-radius:2px;background:#7fc2ff}.ta-modal-head h2{margin:0;color:#fff;font-size:25px;line-height:1.15;letter-spacing:-.025em}.ta-modal-case{display:block;margin-top:8px;color:#d9ebfb;font-size:12.5px;line-height:1.45;white-space:normal}.ta-modal-state{position:relative;z-index:1;display:inline-flex;align-items:center;gap:8px;padding:8px 12px;border:1px solid rgba(255,255,255,.26);border-radius:999px;background:rgba(255,255,255,.11);color:#fff;font-size:11px;font-weight:800;white-space:nowrap}.ta-modal-state:before{content:"";width:8px;height:8px;border-radius:50%;background:#ffd36a;box-shadow:0 0 0 4px rgba(255,211,106,.16)}
        .ta-modal-body{padding:20px 22px 24px;overflow:auto;scrollbar-width:thin;scrollbar-color:#91b7d8 transparent;background:linear-gradient(180deg,#f4f9fe 0,#f8fbff 100%)}
        .ta-section{margin-top:16px;border:1px solid #d5e3ef;border-radius:18px;background:#fff;overflow:hidden;box-shadow:0 9px 24px rgba(31,76,116,.07)}.ta-section:first-of-type{margin-top:0}.ta-section-head{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:15px 17px;background:linear-gradient(180deg,#ffffff,#f5f9fd);border-bottom:1px solid #e0ebf5}.ta-section-title{display:flex;align-items:center;gap:11px}.ta-section-icon{display:grid;place-items:center;width:32px;height:32px;border-radius:10px;background:#e9f3ff;color:#1767c5}.ta-section-icon svg{width:17px;height:17px;fill:none;stroke:currentColor;stroke-width:2;stroke-linecap:round;stroke-linejoin:round}.ta-section-head h3{margin:0;color:#123f68;font-size:16px}.ta-section-head span{color:#6b8298;font-size:11.5px}.ta-section-body{padding:17px}.ta-add-row{display:grid;grid-template-columns:minmax(0,1fr) auto;gap:13px;align-items:end}.ta-add-row>.ta-btn{min-height:44px;padding-left:20px;padding-right:20px}.ta-modal-label{display:block;margin:2px 0 7px;color:#294f72;font-size:11px;font-weight:900;letter-spacing:.045em;text-transform:uppercase}.ta-field-help{display:block;margin:7px 0 0;color:#748ba0;font-size:11.5px;line-height:1.45}
        .ta-obs-wrap{margin-top:16px;border:1px solid #dce8f3;border-radius:14px;overflow:hidden;background:#fff}.ta-obs-grid{width:100%;border:0!important;border-collapse:separate!important;border-spacing:0;font-size:12px}.ta-obs-grid th{padding:11px;background:#edf5fc;color:#3e607e;text-align:left;font-size:10px;font-weight:900;text-transform:uppercase;letter-spacing:.055em;border:0!important}.ta-obs-grid td{padding:13px 11px;border:0!important;border-top:1px solid #e4edf5!important;vertical-align:middle;background:#fff}.ta-obs-grid tbody tr:hover td{background:#f8fbff}.ta-obs-text{white-space:pre-wrap;line-height:1.45;min-width:280px;color:#26465f}.ta-status{display:inline-flex;align-items:center;gap:6px;padding:6px 10px;border-radius:999px;font-size:10px;font-weight:900;letter-spacing:.035em;text-transform:uppercase;white-space:nowrap}.ta-status:before{display:grid;place-items:center;width:15px;height:15px;border-radius:50%;font-size:9px;font-weight:900}.ta-status.pending{border:1px solid #f1d38d;background:#fff7dc;color:#855300}.ta-status.pending:before{content:"!";background:#eab13d;color:#fff}.ta-status.done{border:1px solid #badfc9;background:#eefaf3;color:#247248}.ta-status.done:before{content:"✓";background:#45a76f;color:#fff}
        .ta-final-box{padding:18px;border:1px solid #d8e6f2;border-radius:15px;background:#fff;box-shadow:0 4px 14px rgba(31,76,116,.04)}
        .ta-check-line{position:relative;display:flex;align-items:flex-start;gap:11px;padding:0;cursor:pointer;color:#244863}.ta-check-native,.ta-check-native input[type=checkbox]{position:absolute!important;width:1px!important;height:1px!important;margin:0!important;padding:0!important;opacity:0!important;overflow:hidden!important;pointer-events:none!important}.ta-check-box{display:grid;place-items:center;flex:0 0 22px;width:22px;height:22px;margin-top:1px;border:1.5px solid #a8bdcf;border-radius:6px;background:#fff;color:#fff;box-shadow:0 1px 2px rgba(27,58,88,.05);transition:background .16s ease,border-color .16s ease,box-shadow .16s ease}.ta-check-box svg{width:13px;height:13px;fill:none;stroke:currentColor;stroke-width:2.5;stroke-linecap:round;stroke-linejoin:round;opacity:0;transform:scale(.7);transition:opacity .14s ease,transform .14s ease}.ta-check-line:hover .ta-check-box{border-color:#6f9fc8}.ta-check-line:has(input[type=checkbox]:checked) .ta-check-box{border-color:#236fca;background:#236fca;box-shadow:0 0 0 3px rgba(35,111,202,.10)}.ta-check-line:has(input[type=checkbox]:checked) .ta-check-box svg{opacity:1;transform:scale(1)}.ta-check-copy{display:block;min-width:0}.ta-check-copy strong{display:block;color:#264a69;font-size:12.5px;font-weight:800;line-height:1.35}.ta-check-copy small{display:block;margin-top:3px;color:#75899b;font-size:11.5px;font-weight:400;line-height:1.4}.ta-check-line--secondary{padding-top:14px;border-top:1px solid #e6edf4}.ta-check-line--secondary .ta-check-copy strong{font-size:12px}
        .ta-modal-number{margin-top:18px;padding:0;border:0;background:transparent}.ta-modal-number.is-hidden{display:none}.ta-sri-field{max-width:560px;margin:0}.ta-sri-field .ta-modal-label{margin-bottom:6px;color:#385a75;font-size:10.5px;letter-spacing:.035em}.ta-sri-input{display:block!important;width:100%!important;max-width:560px!important;height:42px!important;padding:0 12px!important;border:1px solid #c8d6e3!important;border-radius:9px!important;background:#fff!important;color:#18344d!important;font-size:13px!important;font-weight:500!important;line-height:42px!important;box-shadow:0 1px 2px rgba(27,58,88,.03)!important;outline:0!important;transition:border-color .16s ease,box-shadow .16s ease!important}.ta-sri-input::placeholder{color:#92a4b4!important;font-weight:400!important}.ta-sri-input:hover{border-color:#9eb9d0!important;background:#fff!important}.ta-sri-input:focus{border-color:#347bc4!important;background:#fff!important;box-shadow:0 0 0 3px rgba(52,123,196,.10)!important}.ta-online-block{max-width:560px;margin-top:15px}
        .ta-modal-actions{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:16px 22px;border-top:1px solid #dbe7f2;background:#fff;box-shadow:0 -6px 18px rgba(31,76,116,.04)}.ta-modal-actions-note{display:flex;align-items:center;gap:8px;color:#688198;font-size:11.5px;line-height:1.4}.ta-modal-actions-note:before{content:"";width:6px;height:6px;border-radius:50%;background:#7ba9cf}.ta-modal-action-group{display:flex;gap:10px}.ta-btn-primary{min-width:150px;box-shadow:0 7px 18px rgba(31,105,223,.24)}
        @media(max-width:700px){.ta-page{padding:14px}.ta-header,.ta-card-head,.ta-filter{padding-left:17px;padding-right:17px}.ta-filter-row,.ta-add-row{display:block}.ta-btn{margin-top:8px}.ta-modal-backdrop{padding:10px}.ta-modal{border-radius:20px}.ta-modal-head{grid-template-columns:auto 1fr;padding:18px}.ta-modal-state{display:none}.ta-modal-icon{width:48px;height:48px;border-radius:15px}.ta-modal-body,.ta-modal-actions{padding-left:14px;padding-right:14px}.ta-modal-actions{align-items:stretch;flex-direction:column}.ta-modal-action-group{width:100%;flex-direction:column-reverse}.ta-modal-actions .ta-btn{width:100%}.ta-section-head{align-items:flex-start}.ta-section-head>span{text-align:right}.ta-obs-text{min-width:220px}.ta-sri-field,.ta-online-block{max-width:none}}
    </style>
</asp:Content>

<asp:Content ID="TramitesAnalisisBody" ContentPlaceHolderID="MainContent" runat="server">
    <od:Gestion ID="gestionDevoluciones" runat="server" Bandeja="ANALISIS" Area="ANALISIS" />
    <div class="ta-page">
        <header class="ta-header"><span class="ta-kicker">Análisis · Gestión de trámites</span><h1>Órdenes en Análisis</h1><p>Casos tomados desde el repositorio para revisar requisitos, resolver pendientes y preparar el ingreso al SRI.</p></header>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" />
        <div style="margin-top:14px;padding:12px 14px;border:1px solid #cfe2f3;border-radius:10px;background:#f7fbff;color:#355b7d;font-size:12.5px;">
            Las órdenes de devolución gestionadas se atienden en
            <asp:HyperLink ID="lnkIrOrdenesAceptadas" runat="server" NavigateUrl="~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas">Órdenes Aceptadas</asp:HyperLink>.
        </div>
        <section class="ta-card">
            <div class="ta-card-head"><h2>Casos asignados a análisis</h2><p>Abra un caso para registrar y resolver observaciones antes de enviarlo a Seguimiento.</p></div>
            <div class="ta-filter"><label>Buscar</label><div class="ta-filter-row" data-filtros-auto="1"><asp:TextBox ID="txtBuscar" runat="server" CssClass="ta-input" placeholder="Cliente, servicio, proceso o período" /><asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="ta-btn" CausesValidation="false" OnClick="btnBuscar_Click"  data-consultar-auto="1"/><asp:Button ID="btnLimpiarBusqueda" runat="server" Text="Limpiar" CssClass="ta-btn ta-btn-secondary" CausesValidation="false" OnClick="btnLimpiarBusqueda_Click" /></div><asp:Label ID="lblResultados" runat="server" CssClass="ta-count" /></div>
            <div class="ta-table-wrap"><asp:GridView ID="gvTramites" runat="server" CssClass="ta-table" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay órdenes en análisis."><Columns>
                <asp:BoundField DataField="NumeroProceso" HeaderText="Proceso" />
                <asp:BoundField DataField="Cliente" HeaderText="Razón social" />
                <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                <asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" />
                <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" />
                <asp:BoundField DataField="ValorSolicitado" HeaderText="Valor a solicitar" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Tasa" HeaderText="Tasa" DataFormatString="{0:N2}%" />
                <asp:BoundField DataField="Pendientes" HeaderText="Pendientes" />
                <asp:TemplateField HeaderText="Gestión"><ItemTemplate><asp:Button ID="btnGestionar" runat="server" Text="Gestionar" CssClass="ta-btn" CommandName="AbrirGestion" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /></ItemTemplate></asp:TemplateField>
            </Columns></asp:GridView></div>
        </section>
    </div>

    <asp:Panel ID="pnlGestion" runat="server" Visible="false" CssClass="ta-modal-backdrop">
        <div class="ta-modal" role="dialog" aria-modal="true" aria-labelledby="taGestionTitulo">
            <div class="ta-modal-head">
                <div class="ta-modal-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M6 4h12a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2Z"/><path d="M8 9h8M8 13h5M8 17h3"/></svg></div>
                <div class="ta-modal-title"><span class="ta-modal-eyebrow">Gestión del caso</span><h2 id="taGestionTitulo">Gestionar trámite</h2><asp:Label ID="lblCasoGestion" runat="server" CssClass="ta-modal-case" /></div>
                <div class="ta-modal-state">Caso en revisión</div>
            </div>
            <div class="ta-modal-body">
                <asp:HiddenField ID="hdnTramiteGestionId" runat="server" />

                <section class="ta-section">
                    <div class="ta-section-head">
                        <div class="ta-section-title"><div class="ta-section-icon"><svg viewBox="0 0 24 24"><path d="M5 4h14v16H5z"/><path d="M8 8h8M8 12h8M8 16h5"/></svg></div><h3>Observaciones y pendientes</h3></div>
                        <asp:Label ID="lblResumenObservaciones" runat="server" />
                    </div>
                    <div class="ta-section-body">
                        <div class="ta-add-row">
                            <div><label class="ta-modal-label">Nueva observación</label><asp:TextBox ID="txtObservacion" runat="server" CssClass="ta-observacion" TextMode="MultiLine" MaxLength="2000" placeholder="Ej.: Falta copia legible de la cédula del cliente." /></div>
                            <asp:Button ID="btnGuardarObservacion" runat="server" Text="Guardar observación" CssClass="ta-btn" CausesValidation="false" OnClick="btnGuardarObservacion_Click" />
                        </div>
                        <div class="ta-table-wrap ta-obs-wrap"><asp:GridView ID="gvObservaciones" runat="server" CssClass="ta-obs-grid" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvObservaciones_RowCommand" EmptyDataText="Todavía no hay observaciones registradas."><Columns>
                            <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class='ta-status <%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "done" : "pending" %>'><%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "Completada" : "Pendiente" %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Observación"><ItemTemplate><div class="ta-obs-text"><%# Server.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></div></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="FechaRegistro" HeaderText="Registrada" />
                            <asp:BoundField DataField="FechaCompletada" HeaderText="Completada" />
                            <asp:TemplateField HeaderText="Acción"><ItemTemplate><asp:Button ID="btnEstadoObservacion" runat="server" Text='<%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "Reabrir" : "Marcar completa" %>' CssClass="ta-btn ta-btn-secondary ta-btn-small" CommandName='<%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "ReabrirObservacion" : "CompletarObservacion" %>' CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /></ItemTemplate></asp:TemplateField>
                        </Columns></asp:GridView></div>
                    </div>
                </section>

                <section class="ta-section">
                    <div class="ta-section-head">
                        <div class="ta-section-title"><div class="ta-section-icon"><svg viewBox="0 0 24 24"><path d="m4 12 15-8-5 16-3-6-7-2Z"/><path d="m11 14 3-3"/></svg></div><h3>Enviar a Seguimiento de trámites</h3></div>
                        <span>Solo cuando la revisión esté completa</span>
                    </div>
                    <div class="ta-section-body">
                        <div class="ta-final-box">
                            <asp:Label ID="lblEstadoCierre" runat="server" Visible="false" />
                            <label class="ta-check-line">
                                <asp:CheckBox ID="chkTieneNumeroTramite" runat="server" CssClass="ta-check-native" onclick="taAlternarNumeroTramite(this)" />
                                <span class="ta-check-box" aria-hidden="true"><svg viewBox="0 0 16 16"><path d="m3.5 8.5 3 3 6-7" /></svg></span>
                                <span class="ta-check-copy"><strong>El caso ya cuenta con número de trámite SRI</strong></span>
                            </label>
                            <asp:Panel ID="pnlNumeroTramite" runat="server" ClientIDMode="Static" CssClass="ta-modal-number is-hidden">
                                <div class="ta-sri-field">
                                    <label class="ta-modal-label">Número de trámite SRI <span style="color:#c2272d">*</span></label>
                                    <asp:TextBox ID="txtNumeroTramite" runat="server" CssClass="ta-sri-input" MaxLength="100" placeholder="Ej.: 123456789" />
                                </div>
                                <div class="ta-online-block">
                                    <label class="ta-check-line ta-check-line--secondary">
                                        <asp:CheckBox ID="chkTramiteEnLinea" runat="server" CssClass="ta-check-native" />
                                        <span class="ta-check-box" aria-hidden="true"><svg viewBox="0 0 16 16"><path d="m3.5 8.5 3 3 6-7" /></svg></span>
                                        <span class="ta-check-copy"><strong>Trámite ingresado en línea</strong></span>
                                    </label>
                                </div>
                            </asp:Panel>
                        </div>
                    </div>
                </section>
            </div>
            <div class="ta-modal-actions"><span class="ta-modal-actions-note">Cerrar conserva toda la gestión. Finalizar mueve el caso a Seguimiento.</span><div class="ta-modal-action-group"><asp:Button ID="btnCancelarGestion" runat="server" Text="×" CssClass="ta-btn ta-btn-secondary app-dialog-close" CausesValidation="false" OnClick="btnCancelarGestion_Click" aria-label="Cerrar" ToolTip="Cerrar" /><asp:Button ID="btnConfirmarGestion" runat="server" Text="Finalizar y enviar" CssClass="ta-btn ta-btn-primary" CausesValidation="false" OnClick="btnConfirmarGestion_Click" /></div></div>
        </div>
    </asp:Panel>
    <script type="text/javascript">function taAlternarNumeroTramite(c){var p=document.getElementById('pnlNumeroTramite');if(!p)return;p.className='ta-modal-number'+(c.checked?'':' is-hidden');if(c.checked){var i=p.querySelector("input[type='text']");if(i)i.focus();}}</script>
</asp:Content>
