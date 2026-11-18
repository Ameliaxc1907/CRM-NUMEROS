<%@ Page Title="Recordatorios de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Recordatorios.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.Recordatorios" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
        .cob-full { grid-column: 1 / -1; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #176087; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-message { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #eaf8ef; color: #1d5d35; border: 1px solid #95d0a8; }
        .cob-help { margin-top: 4px; color: #607180; font-size: 11px; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        @media (max-width: 900px) { .cob-form-grid { grid-template-columns: 1fr; } }
    </style>
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 7.5V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h3.5" fill="none"></path><path d="M16 2v4" fill="none"></path><path d="M8 2v4" fill="none"></path><path d="M3 10h5" fill="none"></path><circle cx="17.5" cy="17.5" r="4.5" fill="none"></circle><path d="M17.5 15.5v2l1.5 1" fill="none"></path></svg></div>
            <div><div class="cob-breadcrumb">Cobranzas / Seguimiento</div><h1>Recordatorios</h1><p class="cob-page-subtitle">Programa seguimientos, administra alertas y mantén la cartera en movimiento.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblAutoWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-accent-blue">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Nuevo recordatorio</h2><p class="cob-card-subtitle">Programa una gestión manual para un cliente y documento.</p></div><span class="cob-card-tag">Manual</span></div>
            <div class="cob-form-grid">
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= ddlDocumento.ClientID %>">Documento</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="cob-input"></asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtFechaRecordatorio.ClientID %>">Fecha recordatorio</label>
                    <asp:TextBox ID="txtFechaRecordatorio" runat="server" TextMode="DateTimeLocal" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-input"></asp:DropDownList>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtAsunto.ClientID %>">Asunto</label>
                    <asp:TextBox ID="txtAsunto" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtDescripcion.ClientID %>">Descripcion</label>
                    <asp:TextBox ID="txtDescripcion" runat="server" TextMode="MultiLine" Rows="3" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar recordatorio" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                </div>
                <div>
                    <asp:Button ID="btnActualizarAlertas" runat="server" Text="Actualizar alertas automaticas" CssClass="cob-btn cob-btn-secondary" OnClick="btnActualizarAlertas_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-purple">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Configuracion de alertas automaticas</h2><p class="cob-card-subtitle">Define reglas y plantillas para generar seguimientos oportunos.</p></div><span class="cob-card-tag">Automatizacion</span></div>
            <div class="cob-form-grid">
                <div>
                    <label class="cob-label" for="<%= ddlReglaConfiguracion.ClientID %>">Regla</label>
                    <asp:DropDownList ID="ddlReglaConfiguracion" runat="server" CssClass="cob-input" AutoPostBack="true" OnSelectedIndexChanged="ddlReglaConfiguracion_SelectedIndexChanged"></asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtDescripcionRegla.ClientID %>">Descripcion</label>
                    <asp:TextBox ID="txtDescripcionRegla" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtDiasReferencia.ClientID %>">Dias de referencia</label>
                    <asp:TextBox ID="txtDiasReferencia" runat="server" TextMode="Number" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtHoraRecordatorioConfiguracion.ClientID %>">Hora</label>
                    <asp:TextBox ID="txtHoraRecordatorioConfiguracion" runat="server" TextMode="Time" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= ddlPrioridadRegla.ClientID %>">Prioridad</label>
                    <asp:DropDownList ID="ddlPrioridadRegla" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="MEDIA">Media</asp:ListItem>
                        <asp:ListItem Value="ALTA">Alta</asp:ListItem>
                        <asp:ListItem Value="CRITICA">Critica</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div style="padding-top:24px;">
                    <asp:CheckBox ID="chkReglaActiva" runat="server" Text="Regla activa" Checked="true" />
                </div>
                <div style="padding-top:18px;">
                    <asp:Button ID="btnGuardarConfiguracion" runat="server" Text="Guardar regla" CssClass="cob-btn" OnClick="btnGuardarConfiguracion_Click" />
                </div>
            </div>

            <div class="cob-form-grid" style="margin-top:18px; padding-top:16px; border-top:1px solid #e8eff4;">
                <div>
                    <label class="cob-label" for="<%= ddlPlantilla.ClientID %>">Plantilla</label>
                    <asp:DropDownList ID="ddlPlantilla" runat="server" CssClass="cob-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPlantilla_SelectedIndexChanged"></asp:DropDownList>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtAsuntoPlantilla.ClientID %>">Asunto</label>
                    <asp:TextBox ID="txtAsuntoPlantilla" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtCuerpoPlantilla.ClientID %>">Contenido</label>
                    <asp:TextBox ID="txtCuerpoPlantilla" runat="server" TextMode="MultiLine" Rows="4" CssClass="cob-input"></asp:TextBox>
                    <div class="cob-help">Variables disponibles: {CLIENTE}, {DOCUMENTO}, {MONTO}, {SALDO}, {FECHA}.</div>
                </div>
                <div style="padding-top:18px;">
                    <asp:Button ID="btnGuardarPlantilla" runat="server" Text="Guardar plantilla" CssClass="cob-btn cob-btn-secondary" OnClick="btnGuardarPlantilla_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Recordatorios manuales</h2><p class="cob-card-subtitle">Seguimientos creados directamente por el equipo de cobranza.</p></div><span class="cob-card-tag">Pendientes</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvRecordatorios" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatorios_RowCommand" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvRecordatorios_PageIndexChanging">
                <Columns>
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaRecordatorio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                    <asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="Completar" Text="Completar" />
                </Columns>
            </asp:GridView></div>
        </div>

        <div class="cob-simple-card cob-accent-orange">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Alertas automaticas</h2><p class="cob-card-subtitle"><asp:Label ID="lblResumenAutomatico" runat="server" CssClass="cob-help"></asp:Label></p></div><span class="cob-card-tag">Sistema</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvRecordatoriosAutomaticos" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatoriosAutomaticos_RowCommand" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvRecordatoriosAutomaticos_PageIndexChanging">
                <Columns>
                    <asp:BoundField DataField="Prioridad" HeaderText="Prioridad" />
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaRecordatorio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="CodigoRegla" HeaderText="Regla" />
                    <asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="CompletarAutomatico" Text="Completar" />
                </Columns>
            </asp:GridView></div>
        </div>
    </div>
</asp:Content>
