<%@ Page Title="Trámites en análisis" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="TramitesAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.TramitesAnalisis" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="TramitesAnalisisHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .ta-page{max-width:1360px;margin:0 auto;padding:30px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.ta-header{padding:25px 28px;border:1px solid #d8e8f6;border-radius:18px;background:linear-gradient(110deg,#fff,#eef7ff);box-shadow:0 12px 28px rgba(29,78,124,.07)}.ta-kicker{display:block;color:#1c64d8;font-size:11px;font-weight:800;letter-spacing:.09em;text-transform:uppercase}.ta-header h1{margin:6px 0;color:#083b68;font-size:30px}.ta-header p{margin:0;color:#52708f}.ta-card{margin-top:25px;border:1px solid #d8e7f5;border-radius:15px;background:#fff;box-shadow:0 14px 30px rgba(29,78,124,.08);overflow:hidden}.ta-card-head{padding:21px 25px;border-bottom:1px solid #dfebf6;background:#f7fbff}.ta-card-head h2{margin:0;color:#0c477c;font-size:19px}.ta-card-head p{margin:6px 0 0;color:#5e7893;font-size:13px}.ta-filter{padding:18px 25px}.ta-filter label{display:block;margin-bottom:6px;color:#355b7d;font-size:12px;font-weight:800;letter-spacing:.04em;text-transform:uppercase}.ta-filter-row{display:flex;gap:10px}.ta-input,.ta-observacion{width:100%;box-sizing:border-box;padding:10px 12px;border:1px solid #bdd4e9;border-radius:9px;background:#fcfeff;color:#17324d;font:inherit}.ta-input{height:44px}.ta-observacion{min-height:92px;resize:vertical}.ta-input:focus,.ta-observacion:focus{border-color:#1d69d8;box-shadow:0 0 0 3px rgba(29,105,216,.12);outline:0}.ta-btn{border:1px solid #1d61bc;border-radius:9px;padding:10px 15px;background:#1f69df;color:#fff;font-weight:800;cursor:pointer;white-space:nowrap}.ta-btn:hover{background:#1759bd}.ta-btn-secondary{border-color:#bed1e4;background:#fff;color:#1b568f}.ta-btn-small{padding:7px 10px;font-size:12px}.ta-count{display:block;margin-top:10px;color:#5c7897;font-size:12px;font-weight:600}.ta-table-wrap{overflow:auto}.ta-table{width:100%;border-collapse:collapse;font-size:13px}.ta-table th{padding:14px 12px;background:#edf5fc;color:#385d7d;font-size:11px;text-align:left;letter-spacing:.04em;text-transform:uppercase}.ta-table td{padding:14px 12px;border-top:1px solid #e0ebf5;vertical-align:middle}.ta-table tbody tr:hover{background:#f8fbff}.ta-message{display:block;margin-top:18px;padding:12px 14px;border-radius:9px;font-size:13px}.ta-message.ok{border:1px solid #bce5ca;background:#edfcf3;color:#157447}.ta-message.error{border:1px solid #fecaca;background:#fff4f4;color:#b42318}.ta-modal-backdrop{position:fixed;z-index:10000;inset:0;display:flex;align-items:center;justify-content:center;padding:22px;background:rgba(7,28,54,.62);backdrop-filter:blur(3px)}.ta-modal{width:min(920px,96vw);max-height:92vh;border:1px solid #c9def1;border-radius:20px;background:#fff;box-shadow:0 28px 75px rgba(3,28,58,.36);overflow:hidden;display:flex;flex-direction:column}.ta-modal-head{display:flex;gap:15px;align-items:flex-start;padding:22px 26px 18px;background:linear-gradient(120deg,#f8fbff 0,#e7f3ff 100%);border-bottom:1px solid #dceaf6}.ta-modal-icon{display:flex;align-items:center;justify-content:center;flex:0 0 42px;width:42px;height:42px;border-radius:13px;background:#dcecff;color:#0e64c9;font-size:21px;font-weight:900}.ta-modal-eyebrow{display:block;margin-bottom:3px;color:#1b67c9;font-size:10px;font-weight:900;letter-spacing:.11em;text-transform:uppercase}.ta-modal-head h2{margin:0;color:#083f70;font-size:22px}.ta-modal-head p{display:block;margin:6px 0 0;color:#587795;font-size:13px;line-height:1.45}.ta-modal-body{padding:20px 26px 24px;overflow:auto}.ta-modal-intro{margin:0 0 18px;padding:11px 13px;border:1px solid #d5e6f7;border-radius:10px;background:#f5faff;color:#47708f;font-size:12px;line-height:1.45}.ta-section{margin-top:18px;border:1px solid #d9e7f4;border-radius:13px;background:#fff;overflow:hidden}.ta-section-head{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:13px 15px;background:#f7fbff;border-bottom:1px solid #e2edf7}.ta-section-head h3{margin:0;color:#164d7e;font-size:15px}.ta-section-head span{color:#6a839a;font-size:12px}.ta-section-body{padding:15px}.ta-add-row{display:grid;grid-template-columns:1fr auto;gap:10px;align-items:end}.ta-obs-grid{width:100%;border-collapse:collapse;font-size:12px}.ta-obs-grid th{padding:10px;background:#eef6fd;color:#315a7c;text-align:left;font-size:10px;text-transform:uppercase;letter-spacing:.04em}.ta-obs-grid td{padding:11px 10px;border-top:1px solid #e3edf6;vertical-align:top}.ta-obs-text{white-space:pre-wrap;line-height:1.45;min-width:280px}.ta-status{display:inline-block;padding:4px 8px;border-radius:999px;font-size:10px;font-weight:900;letter-spacing:.03em}.ta-status.pending{background:#fff3d9;color:#8a5a00}.ta-status.done{background:#e8f7ef;color:#247248}.ta-final-box{padding:15px;border:1px solid #cfe0f0;border-radius:12px;background:#f8fbff}.ta-final-summary{display:flex;gap:9px;align-items:center;margin-bottom:12px;color:#466b8b;font-size:12px}.ta-modal-check{display:flex;align-items:flex-start;gap:10px;margin:3px 0 0;padding:13px 14px;border:1px solid #cddfec;border-radius:11px;background:#fff;color:#17477f;font-weight:800;cursor:pointer;line-height:1.35}.ta-modal-check input{width:18px;height:18px;margin:0;accent-color:#1769d3}.ta-modal-number{margin-top:11px;padding:13px 14px;border-left:3px solid #1d70d6;border-radius:0 10px 10px 0;background:#f4f9ff}.ta-modal-number.is-hidden{display:none}.ta-modal-label{display:block;margin:3px 0 7px;color:#294f72;font-size:12px;font-weight:900;letter-spacing:.025em;text-transform:uppercase}.ta-field-help{display:block;margin:7px 0 0;color:#6a839a;font-size:12px;line-height:1.4}.ta-modal-actions{display:flex;align-items:center;justify-content:space-between;gap:12px;padding:16px 26px;border-top:1px solid #e0ebf5;background:#fafcff}.ta-modal-actions-note{color:#67829b;font-size:12px;line-height:1.35}.ta-modal-action-group{display:flex;gap:9px}.ta-btn-primary{box-shadow:0 5px 12px rgba(31,105,223,.22)}@media(max-width:700px){.ta-page{padding:14px}.ta-header,.ta-card-head,.ta-filter{padding-left:17px;padding-right:17px}.ta-filter-row,.ta-add-row{display:block}.ta-btn{margin-top:8px}.ta-modal-backdrop{padding:10px}.ta-modal-head,.ta-modal-body,.ta-modal-actions{padding-left:16px;padding-right:16px}.ta-modal-actions{align-items:stretch;flex-direction:column}.ta-modal-action-group{width:100%;flex-direction:column-reverse}.ta-modal-actions .ta-btn{width:100%}}
    </style>
</asp:Content>

<asp:Content ID="TramitesAnalisisBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="ta-page">
        <header class="ta-header"><span class="ta-kicker">Análisis · Gestión de trámites</span><h1>Trámites en análisis</h1><p>Casos tomados desde el repositorio para revisar requisitos, resolver pendientes y preparar el ingreso al SRI.</p></header>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" />
        <section class="ta-card">
            <div class="ta-card-head"><h2>Casos asignados a análisis</h2><p>Abra un caso para registrar y resolver observaciones antes de enviarlo a Seguimiento.</p></div>
            <div class="ta-filter"><label>Buscar</label><div class="ta-filter-row"><asp:TextBox ID="txtBuscar" runat="server" CssClass="ta-input" placeholder="Cliente, servicio, proceso o período" /><asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="ta-btn" CausesValidation="false" OnClick="btnBuscar_Click" /><asp:Button ID="btnLimpiarBusqueda" runat="server" Text="Limpiar" CssClass="ta-btn ta-btn-secondary" CausesValidation="false" OnClick="btnLimpiarBusqueda_Click" /></div><asp:Label ID="lblResultados" runat="server" CssClass="ta-count" /></div>
            <div class="ta-table-wrap"><asp:GridView ID="gvTramites" runat="server" CssClass="ta-table" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites en análisis."><Columns>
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
            <div class="ta-modal-head"><div class="ta-modal-icon">✓</div><div><span class="ta-modal-eyebrow">Gestión del caso</span><h2 id="taGestionTitulo">Gestionar trámite</h2><asp:Label ID="lblCasoGestion" runat="server" /></div></div>
            <div class="ta-modal-body">
                <asp:HiddenField ID="hdnTramiteGestionId" runat="server" />
                <p class="ta-modal-intro">Use este espacio durante toda la revisión. Puede registrar varios pendientes, cerrarlos cuando el cliente complete lo solicitado y volver al caso cuantas veces sea necesario.</p>

                <section class="ta-section">
                    <div class="ta-section-head"><h3>Observaciones y pendientes</h3><asp:Label ID="lblResumenObservaciones" runat="server" /></div>
                    <div class="ta-section-body">
                        <div class="ta-add-row">
                            <div><label class="ta-modal-label">Nueva observación</label><asp:TextBox ID="txtObservacion" runat="server" CssClass="ta-observacion" TextMode="MultiLine" MaxLength="2000" placeholder="Ej.: Falta copia legible de la cédula del cliente." /><span class="ta-field-help">Cada observación se guarda por separado y permanece en el historial del caso.</span></div>
                            <asp:Button ID="btnGuardarObservacion" runat="server" Text="Guardar observación" CssClass="ta-btn" CausesValidation="false" OnClick="btnGuardarObservacion_Click" />
                        </div>
                        <div class="ta-table-wrap" style="margin-top:15px"><asp:GridView ID="gvObservaciones" runat="server" CssClass="ta-obs-grid" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvObservaciones_RowCommand" EmptyDataText="Todavía no hay observaciones registradas."><Columns>
                            <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class='ta-status <%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "done" : "pending" %>'><%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "Completada" : "Pendiente" %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Observación"><ItemTemplate><div class="ta-obs-text"><%# Server.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></div></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="FechaRegistro" HeaderText="Registrada" />
                            <asp:BoundField DataField="FechaCompletada" HeaderText="Completada" />
                            <asp:TemplateField HeaderText="Acción"><ItemTemplate><asp:Button ID="btnEstadoObservacion" runat="server" Text='<%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "Reabrir" : "Marcar completa" %>' CssClass="ta-btn ta-btn-secondary ta-btn-small" CommandName='<%# Convert.ToString(Eval("Estado")) == "COMPLETADA" ? "ReabrirObservacion" : "CompletarObservacion" %>' CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /></ItemTemplate></asp:TemplateField>
                        </Columns></asp:GridView></div>
                    </div>
                </section>

                <section class="ta-section">
                    <div class="ta-section-head"><h3>Enviar a Seguimiento de trámites</h3><span>Solo cuando la revisión esté completa</span></div>
                    <div class="ta-section-body">
                        <div class="ta-final-box">
                            <div class="ta-final-summary"><strong>Condición de salida:</strong><asp:Label ID="lblEstadoCierre" runat="server" /></div>
                            <label class="ta-modal-check"><asp:CheckBox ID="chkTieneNumeroTramite" runat="server" onclick="taAlternarNumeroTramite(this)" />El caso ya cuenta con número de trámite SRI</label>
                            <span class="ta-field-help">El envío se bloqueará mientras exista al menos una observación pendiente.</span>
                            <asp:Panel ID="pnlNumeroTramite" runat="server" ClientIDMode="Static" CssClass="ta-modal-number is-hidden">
                                <label class="ta-modal-label">Número de trámite SRI <span style="color:#c2272d">*</span></label>
                                <asp:TextBox ID="txtNumeroTramite" runat="server" CssClass="ta-input" MaxLength="100" placeholder="Ej.: 123456789" />
                                <label class="ta-modal-check" style="margin-top:12px"><asp:CheckBox ID="chkTramiteEnLinea" runat="server" />Trámite ingresado en línea</label>
                                <span class="ta-field-help">Márquelo únicamente cuando el trámite fue ingresado desde SRI en Línea.</span>
                            </asp:Panel>
                        </div>
                    </div>
                </section>
            </div>
            <div class="ta-modal-actions"><span class="ta-modal-actions-note">Cerrar conserva toda la gestión. Finalizar mueve el caso a Seguimiento.</span><div class="ta-modal-action-group"><asp:Button ID="btnCancelarGestion" runat="server" Text="Cerrar" CssClass="ta-btn ta-btn-secondary" CausesValidation="false" OnClick="btnCancelarGestion_Click" /><asp:Button ID="btnConfirmarGestion" runat="server" Text="Finalizar y enviar" CssClass="ta-btn ta-btn-primary" CausesValidation="false" OnClick="btnConfirmarGestion_Click" /></div></div>
        </div>
    </asp:Panel>
    <script type="text/javascript">function taAlternarNumeroTramite(c){var p=document.getElementById('pnlNumeroTramite');if(!p)return;p.className='ta-modal-number'+(c.checked?'':' is-hidden');if(c.checked){var i=p.querySelector("input[type='text']");if(i)i.focus();}}</script>
</asp:Content>
