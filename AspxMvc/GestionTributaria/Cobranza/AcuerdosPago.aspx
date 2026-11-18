<%@ Page Title="Acuerdos de pago" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AcuerdosPago.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.AcuerdosPago" %>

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
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" fill="none"></path><polyline points="14 2 14 8 20 8" fill="none"></polyline><path d="m9 15 2 2 4-4" fill="none"></path></svg></div>
            <div><div class="cob-breadcrumb">Cobranzas / Compromisos</div><h1>Acuerdos de pago</h1><p class="cob-page-subtitle">Organiza convenios, cuotas y condiciones de pago con cada cliente.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-accent-purple">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Crear acuerdo</h2><p class="cob-card-subtitle">Define las condiciones del convenio y su calendario de cuotas.</p></div><span class="cob-card-tag">Convenio</span></div>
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
                    <div class="cob-help">El documento muestra saldo pendiente, vencimiento y estado de cobranza.</div>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtMontoTotal.ClientID %>">Monto total</label>
                    <asp:TextBox ID="txtMontoTotal" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtMontoInicial.ClientID %>">Monto inicial</label>
                    <asp:TextBox ID="txtMontoInicial" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtNumeroCuotas.ClientID %>">Numero cuotas</label>
                    <asp:TextBox ID="txtNumeroCuotas" runat="server" CssClass="cob-input" Text="3"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtFechaInicio.ClientID %>">Fecha inicio</label>
                    <asp:TextBox ID="txtFechaInicio" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observacion</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="3"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar acuerdo" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Acuerdos registrados</h2><p class="cob-card-subtitle">Consulta el estado de cada convenio y revisa sus cuotas.</p></div><span class="cob-card-tag">Seguimiento</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvAcuerdos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdAcuerdo" CssClass="cob-grid" OnRowCommand="gvAcuerdos_RowCommand">
                <Columns>
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="MontoTotal" HeaderText="Monto total" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="MontoInicial" HeaderText="Inicial" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="NumeroCuotas" HeaderText="Cuotas" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="VerCuotas" Text="Ver cuotas" />
                </Columns>
            </asp:GridView></div>
        </div>

        <div class="cob-simple-card cob-accent-orange">
            <div class="cob-card-head"><div><h2 class="cob-card-title"><asp:Label ID="lblCuotasTitulo" runat="server" Text="Cuotas del acuerdo seleccionado"></asp:Label></h2><p class="cob-card-subtitle">Detalle de vencimientos, valores y pagos recibidos.</p></div><span class="cob-card-tag">Cuotas</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvCuotas" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView></div>
        </div>
    </div>
</asp:Content>
