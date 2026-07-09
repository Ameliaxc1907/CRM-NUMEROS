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
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <h1>Recordatorios</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblAutoWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card">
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
                    <asp:Button ID="btnActualizarAlertas" runat="server" Text="Actualizar alertas automaticas" CssClass="cob-btn" OnClick="btnActualizarAlertas_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card">
            <h2 style="margin:0 0 12px; color:#163447; font-size:16px; font-weight:800;">Recordatorios manuales</h2>
            <asp:GridView ID="gvRecordatorios" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatorios_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaRecordatorio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                    <asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="Completar" Text="Completar" />
                </Columns>
            </asp:GridView>
        </div>

        <div class="cob-simple-card">
            <h2 style="margin:0 0 6px; color:#163447; font-size:16px; font-weight:800;">Alertas automaticas</h2>
            <asp:Label ID="lblResumenAutomatico" runat="server" CssClass="cob-help"></asp:Label>
            <asp:GridView ID="gvRecordatoriosAutomaticos" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatoriosAutomaticos_RowCommand">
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
            </asp:GridView>
        </div>
    </div>
</asp:Content>
