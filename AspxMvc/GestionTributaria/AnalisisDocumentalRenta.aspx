<%@ Page Title="Preanálisis de Reclamo de Renta Empresas" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisDocumentalRenta.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisDocumentalRenta" Culture="es-EC" UICulture="es-EC" %>
<%@ Register Src="~/GestionTributaria/AnalisisDocumentalRentaControl.ascx" TagPrefix="uc" TagName="AnalisisDocumentalRenta" %>

<asp:Content ID="HeadAnalisisRenta" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .adr-page-shell { max-width: 1440px; margin: 0 auto; padding: 14px 18px 28px; display: grid; gap: 14px; }
        .adr-page-topbar { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; background: #ffffff; border: 1px solid #cbd5e1; border-radius: 10px; padding: 12px 16px; box-shadow: 0 2px 8px rgba(15, 23, 42, 0.05); }
        .adr-page-topbar-title { margin: 0; font-size: 18px; font-weight: 800; color: #0c4a6e; }
        .adr-page-topbar-sub { font-size: 12px; color: #475569; margin-top: 2px; }
        .adr-back-btn { display: inline-flex; align-items: center; gap: 6px; padding: 8px 14px; border-radius: 8px; border: 1px solid #0284c7; background: #ffffff; color: #0369a1; font-size: 12.5px; font-weight: 700; text-decoration: none; }
        .adr-back-btn:hover { background: #f0f9ff; color: #075985; }
        .adr-error-card { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; border-radius: 10px; padding: 14px 16px; font-size: 13px; font-weight: 600; }
        .adr-ok-card { background: #ecfdf5; border: 1px solid #86efac; color: #166534; border-radius: 10px; padding: 14px 16px; font-size: 13px; font-weight: 600; }
        .adr-grid-panels { display: grid; grid-template-columns: repeat(auto-fit, minmax(290px, 1fr)); gap: 12px; }
        .adr-card { background: #ffffff; border: 1px solid #cbd5e1; border-radius: 10px; padding: 14px 16px; display: grid; gap: 8px; }
        .adr-card-title { margin: 0; font-size: 12px; font-weight: 800; text-transform: uppercase; letter-spacing: 0.04em; color: #075985; border-bottom: 1px solid #e2e8f0; padding-bottom: 6px; }
        .adr-kv { font-size: 12.5px; color: #334155; line-height: 1.5; }
        .adr-kv strong { color: #0f172a; }
        .adr-dest-box { padding: 10px 12px; border: 1px solid #93c5fd; border-radius: 8px; background: #eff6ff; color: #1e3a8a; font-size: 12.5px; font-weight: 700; }
        .adr-form-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 12px; }
        .adr-field label { display: block; font-size: 11.5px; font-weight: 700; color: #334155; text-transform: uppercase; margin-bottom: 4px; }
        .adr-control { width: 100%; padding: 8px 10px; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 13px; box-sizing: border-box; }
        .adr-inline-tools { display: grid; gap: 6px; border-top: 1px solid #e2e8f0; padding-top: 6px; }
        .adr-inline-row { display: grid; grid-template-columns: 94px minmax(0, 1fr); gap: 6px 8px; align-items: start; }
        .adr-inline-row > .adr-inline-caption { margin: 0; padding-block: 5px; font-size: 12px; font-weight: 800; color: #075985; }
        .adr-inline-fields, .adr-credentials { min-width: 0; display: flex; align-items: center; flex-wrap: wrap; gap: 4px 8px; overflow-wrap: anywhere; }
        .adr-inline-select { flex: 0 1 196px; min-width: min(145px, 100%); max-width: 100%; }
        .adr-inline-tools select.adr-control { width: 100% !important; min-width: 0 !important; box-sizing: border-box; }
        .app-content .adr-page-shell .adr-inline-tools .adr-inline-fields :is(select.adr-control, input[type=submit].adr-inline-button) {
            box-sizing: border-box; height: 30px !important; min-height: 30px !important;
            padding: 4px 8px !important; border: 1px solid #b8c9d8 !important;
            border-radius: 6px !important; background: #fff !important; box-shadow: none !important;
            color: #16486d !important; font-size: 12px !important; line-height: 1.2 !important;
        }
        .app-content .adr-page-shell .adr-inline-tools .adr-inline-fields input[type=submit].adr-inline-button {
            flex: 0 0 auto; width: auto !important; max-width: 100%; font-weight: 700 !important; cursor: pointer;
        }
        .app-content .adr-page-shell .adr-inline-tools .adr-inline-fields input[type=submit].adr-btn-pri {
            background: #125c94 !important; border-color: #125c94 !important; color: #fff !important;
        }
        .adr-inline-tools :is(select, input):focus-visible { outline: 2px solid #1264bc !important; outline-offset: 2px; }
        .adr-credentials { grid-column: 2; column-gap: 12px; }
        .adr-actions-bar { display: flex; justify-content: flex-end; align-items: center; gap: 10px; flex-wrap: wrap; padding-top: 8px; border-top: 1px solid #e2e8f0; }
        .adr-btn-sec { padding: 9px 16px; border-radius: 8px; border: 1px solid #cbd5e1; background: #ffffff; color: #0f172a; font-size: 13px; font-weight: 700; cursor: pointer; }
        .adr-btn-pri { padding: 9px 18px; border-radius: 8px; border: 1px solid #1264bc; background: #1264bc; color: #ffffff; font-size: 13px; font-weight: 700; cursor: pointer; }
        .adr-hist-table { width: 100%; border-collapse: collapse; font-size: 12px; }
        .adr-hist-table th { background: #edf6fc; color: #075985; padding: 8px; text-align: left; border-bottom: 1px solid #cbd5e1; font-size: 11px; text-transform: uppercase; }
        .adr-hist-table td { padding: 7px 8px; border-bottom: 1px solid #e2e8f0; vertical-align: top; }
    </style>
</asp:Content>

<asp:Content ID="MainAnalisisRenta" ContentPlaceHolderID="MainContent" runat="server">
    <div class="adr-page-shell">
        <div class="adr-page-topbar">
            <div>
                <h1 class="adr-page-topbar-title"><asp:Literal ID="litTituloPagina" runat="server" Mode="Encode" Text="Preanálisis de Reclamo de Renta" /></h1>
                <div class="adr-page-topbar-sub">
                    <asp:Literal ID="litOrigenResumen" runat="server" Mode="Encode" />
                </div>
            </div>
            <div>
                <asp:HyperLink ID="hlRegresarSolicitud" runat="server" CssClass="adr-back-btn" Text="← Regresar a solicitudes" />
            </div>
        </div>

        <asp:Panel ID="pnlErrorAcceso" runat="server" Visible="false" CssClass="adr-error-card">
            <asp:Literal ID="litErrorAcceso" runat="server" Mode="Encode" />
        </asp:Panel>
        <asp:Panel ID="pnlMensajeOk" runat="server" Visible="false" CssClass="adr-ok-card">
            <asp:Literal ID="litMensajeOk" runat="server" Mode="Encode" />
        </asp:Panel>

        <asp:Panel ID="pnlInfoOrdenCompleta" runat="server" Visible="false" CssClass="adr-grid-panels">
            <div class="adr-card">
                <h3 class="adr-card-title">Datos de la orden / solicitud</h3>
                <div class="adr-kv">
                    <strong>Contribuyente:</strong> <asp:Literal ID="litContribuyente" runat="server" Mode="Encode" /><br />
                    <strong>RUC / Identificación:</strong> <asp:Literal ID="litRucInfo" runat="server" Mode="Encode" /><br />
                    <strong>N° Proceso / Origen:</strong> <asp:Literal ID="litProcesoInfo" runat="server" Mode="Encode" /><br />
                    <strong>Período / Ejercicios:</strong> <asp:Literal ID="litPeriodosInfo" runat="server" Mode="Encode" /><br />
                    <strong>Servicio:</strong> <asp:Literal ID="litServicioInfo" runat="server" Mode="Encode" /><br />
                    <strong>Responsable:</strong> <asp:Literal ID="litResponsableInfo" runat="server" Mode="Encode" /><br />
                    <strong>Contacto:</strong> <asp:Literal ID="litContactoInfo" runat="server" Mode="Encode" />
                </div>
            </div>

            <div class="adr-card">
                <h3 class="adr-card-title">Resumen de valores</h3>
                <div class="adr-kv">
                    <strong>Estimado por Comercial:</strong> <asp:Literal ID="litValorComercial" runat="server" Mode="Encode" /><br />
                    <strong>Recuperable según Análisis:</strong> <asp:Literal ID="litValorRecuperable" runat="server" Mode="Encode" /><br />
                    <strong>Diferencia:</strong> <asp:Literal ID="litValorDiferencia" runat="server" Mode="Encode" />
                </div>
                <asp:Panel ID="pnlDestinoPre" runat="server" Visible="false" CssClass="adr-dest-box">
                    <div style="font-size:10.5px;text-transform:uppercase;color:#1d4ed8;margin-bottom:2px;">Destino del preanálisis</div>
                    <asp:Literal ID="litDestinoPre" runat="server" Mode="Encode" />
                </asp:Panel>
                <div>
                    <asp:HyperLink ID="hlMovimientos" runat="server" Visible="false" Target="_blank"
                        style="font-size:12px;font-weight:700;color:#0284c7;text-decoration:underline;"
                        Text="Ver movimientos entre departamentos →" />
                    <asp:Panel ID="pnlSriOportunidad" runat="server" Visible="false" CssClass="adr-inline-tools rfdIgnore">
                        <asp:Panel ID="pnlAsignacionOportunidad" runat="server" Visible="false" CssClass="adr-inline-row">
                            <asp:Label runat="server" AssociatedControlID="ddlAnalistaOportunidad" CssClass="adr-inline-caption" Text="Asignación" />
                            <div class="adr-inline-fields">
                                <div class="adr-inline-select">
                                    <asp:DropDownList ID="ddlAnalistaOportunidad" runat="server" CssClass="adr-control rfdIgnore"
                                        DataValueField="usu_secuencial" DataTextField="usu_nombre" AppendDataBoundItems="true">
                                        <asp:ListItem Value="">Seleccione un analista</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <asp:Button ID="btnAsignarOportunidad" runat="server" Text="Asignar" CssClass="adr-inline-button adr-btn-pri rfdIgnore"
                                    CausesValidation="false" OnClick="btnAsignarOportunidad_Click" />
                                <asp:Button ID="btnTomarOportunidad" runat="server" Text="Tomar solicitud" CssClass="adr-inline-button rfdIgnore"
                                    CausesValidation="false" OnClick="btnTomarOportunidad_Click" />
                            </div>
                        </asp:Panel>
                        <div class="adr-inline-row">
                            <span class="adr-inline-caption">Acceso al SRI</span>
                            <div class="adr-inline-fields adr-kv">
                                <span><asp:Literal ID="litEstadoSriOportunidad" runat="server" Mode="Encode" /></span>
                                <asp:Button ID="btnVerSriOportunidad" runat="server" Text="Ver credenciales" CssClass="adr-inline-button rfdIgnore"
                                    CausesValidation="false" OnClick="btnVerSriOportunidad_Click" />
                            </div>
                            <asp:Panel ID="pnlDatosSriOportunidad" runat="server" EnableViewState="false" Visible="false" CssClass="adr-credentials adr-kv">
                                <div><strong>Usuario</strong> <asp:Literal ID="litUsuarioSriOportunidad" runat="server" Mode="Encode" /></div>
                                <div><strong>Contraseña</strong> <asp:Literal ID="litClaveSriOportunidad" runat="server" Mode="Encode" /></div>
                            </asp:Panel>
                        </div>
                    </asp:Panel>
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlAdjuntosOportunidad" runat="server" Visible="false" CssClass="adr-card">
            <h3 class="adr-card-title">Documentos adjuntos a la solicitud</h3>
            <asp:Repeater ID="rptAdjuntosOportunidad" runat="server">
                <ItemTemplate>
                    <div class="adr-kv">
                        <strong><%#: Eval("Nombre") %></strong>
                        <span> · <%# (bool)Eval("Declaracion") ? "Declaración" : "Documento adicional" %></span>
                        <asp:HyperLink runat="server" Visible='<%# AspxMvc.GestionTributaria.PreanalisisIvaProspectos.EsPrevisualizable(Eval("Nombre")) %>'
                            NavigateUrl='<%# Eval("Id", "~/GestionTributaria/PreanalisisIvaProspectos.aspx?archivo={0}&ver=1") %>'
                            Target="_blank" rel="noopener noreferrer" Text="Ver" />
                        <asp:HyperLink runat="server"
                            NavigateUrl='<%# Eval("Id", "~/GestionTributaria/PreanalisisIvaProspectos.aspx?archivo={0}") %>' Text="Descargar" />
                    </div>
                </ItemTemplate>
            </asp:Repeater>
        </asp:Panel>

        <uc:AnalisisDocumentalRenta ID="ucAnalisisRenta" runat="server" />

        <asp:Panel ID="pnlPrepararPreanalisisOrden" runat="server" Visible="false" CssClass="adr-card">
            <h3 class="adr-card-title">Preparar y enviar preanálisis</h3>
            <p style="margin:0;font-size:12px;color:#475569;">Ingresa el valor recuperable estimado y las observaciones antes de enviar el preanálisis.</p>
            <div class="adr-form-grid">
                <div class="adr-field">
                    <label for="<%= txtValorRecuperablePre.ClientID %>">Valor recuperable estimado (USD)</label>
                    <asp:TextBox ID="txtValorRecuperablePre" runat="server" CssClass="adr-control" inputmode="decimal" MaxLength="19" />
                </div>
                <div class="adr-field">
                    <label for="<%= fuEvidenciaPre.ClientID %>">Adjuntar evidencia (opcional · PDF, PNG o JPG máx. 4 MB)</label>
                    <asp:FileUpload ID="fuEvidenciaPre" runat="server" accept=".pdf,.png,.jpg,.jpeg" CssClass="adr-control" />
                    <asp:HyperLink ID="hlEvidenciaPre" runat="server" Visible="false" Target="_blank" Text="Ver evidencia guardada →"
                        style="display:inline-block;margin-top:4px;font-size:12px;font-weight:700;color:#0284c7;" />
                </div>
            </div>
            <div class="adr-field">
                <label for="<%= txtObservacionPre.ClientID %>">Observaciones</label>
                <asp:TextBox ID="txtObservacionPre" runat="server" CssClass="adr-control" TextMode="MultiLine" Rows="3" MaxLength="2000" />
            </div>
            <div class="adr-actions-bar">
                <asp:Button ID="btnGuardarBorradorPre" runat="server" Text="Guardar borrador" CssClass="adr-btn-sec"
                    CausesValidation="false" OnClick="btnGuardarBorradorPre_Click" />
                <asp:Button ID="btnEnviarPreanalisis" runat="server" Text="Enviar preanálisis" CssClass="adr-btn-pri"
                    CausesValidation="false" OnClick="btnEnviarPreanalisis_Click" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlResultadoPreanalisisOportunidad" runat="server" Visible="false" CssClass="adr-card">
            <h3 class="adr-card-title">Registrar resultado del preanálisis (Oportunidad)</h3>
            <div class="adr-form-grid">
                <div class="adr-field">
                    <label for="<%= ddlResultadoPre.ClientID %>">Resultado *</label>
                    <asp:DropDownList ID="ddlResultadoPre" runat="server" CssClass="adr-control">
                        <asp:ListItem Value="">Seleccione el resultado</asp:ListItem>
                        <asp:ListItem Value="FAVORABLE">Preanálisis favorable</asp:ListItem>
                        <asp:ListItem Value="INCOMPLETO">Información incompleta</asp:ListItem>
                        <asp:ListItem Value="SIN_CREDITO">Sin crédito tributario identificado</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="adr-field">
                    <label for="<%= txtValorPreOportunidad.ClientID %>">Valor tentativo recuperable (USD)</label>
                    <asp:TextBox ID="txtValorPreOportunidad" runat="server" CssClass="adr-control" inputmode="decimal" MaxLength="19" />
                </div>
            </div>
            <div class="adr-field">
                <label for="<%= txtObsPreOportunidad.ClientID %>">Observaciones *</label>
                <asp:TextBox ID="txtObsPreOportunidad" runat="server" CssClass="adr-control" TextMode="MultiLine" Rows="3" MaxLength="2000" />
            </div>
            <div class="adr-actions-bar">
                <asp:Button ID="btnGuardarResultadoOportunidad" runat="server" Text="Guardar y notificar a Comercial"
                    CssClass="adr-btn-pri" CausesValidation="false" OnClick="btnGuardarResultadoOportunidad_Click" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlHistorialOrden" runat="server" Visible="false" CssClass="adr-card">
            <h3 class="adr-card-title">Historial de valores y decisiones</h3>
            <div style="overflow-x:auto;">
                <asp:GridView ID="gvHistorialOrden" runat="server" AutoGenerateColumns="false" GridLines="None" CssClass="adr-hist-table" EmptyDataText="Sin movimientos registrados.">
                    <Columns>
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="Departamento" HeaderText="Área" />
                        <asp:BoundField DataField="Etapa" HeaderText="Etapa" />
                        <asp:BoundField DataField="ValorRecuperable" HeaderText="Recuperable (USD)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="Observaciones" HeaderText="Observaciones" />
                        <asp:BoundField DataField="Usuario" HeaderText="Usuario" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
