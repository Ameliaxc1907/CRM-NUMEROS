<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AccionesCobranza.ascx.cs" Inherits="AspxMvc.Controls.AccionesCobranza" %>

<style>
    .cob-actions-box {
        border: 1px solid #d6e2ea;
        border-radius: 10px;
        background: #ffffff;
        padding: 16px;
        box-shadow: 0 8px 20px rgba(15, 23, 42, 0.05);
    }

    .cob-actions-box h3 {
        margin: 0 0 12px;
        color: #163447;
        font-size: 16px;
        font-weight: 800;
    }

    .cob-actions-grid {
        display: grid;
        grid-template-columns: repeat(2, minmax(0, 1fr));
        gap: 12px;
    }

    .cob-actions-full {
        grid-column: 1 / -1;
    }

    .cob-actions-label {
        display: block;
        margin-bottom: 4px;
        color: #4e6473;
        font-size: 12px;
        font-weight: 700;
        text-transform: uppercase;
    }

    .cob-actions-input {
        width: 100%;
        min-height: 34px;
        border: 1px solid #cfdce5;
        border-radius: 6px;
        padding: 7px 9px;
        box-sizing: border-box;
    }

    .cob-actions-textarea {
        min-height: 80px;
        resize: vertical;
    }

    @media (max-width: 900px) {
        .cob-actions-grid {
            grid-template-columns: 1fr;
        }
    }
</style>

<div class="cob-actions-box">
    <h3>Panel de acciones de cobranza</h3>
    <div class="cob-actions-grid">
        <div>
            <label class="cob-actions-label" for="<%= ddlTipoGestion.ClientID %>">Accion</label>
            <asp:DropDownList ID="ddlTipoGestion" runat="server" CssClass="cob-actions-input">
                <asp:ListItem Value="LLAMADA">Llamar</asp:ListItem>
                <asp:ListItem Value="WHATSAPP">Mensaje WhatsApp</asp:ListItem>
                <asp:ListItem Value="CORREO">Enviar correo</asp:ListItem>
                <asp:ListItem Value="SUSPENSION">Suspender / cancelar servicio</asp:ListItem>
                <asp:ListItem Value="ACUERDO">Acuerdo de pago</asp:ListItem>
                <asp:ListItem Value="RECORDATORIO">Generar recordatorio</asp:ListItem>
                <asp:ListItem Value="ESTADO_CUENTA">Enviar estado de cuenta</asp:ListItem>
                <asp:ListItem Value="REGISTRAR_PAGO">Registrar pago</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= ddlResultado.ClientID %>">Resultado</label>
            <asp:DropDownList ID="ddlResultado" runat="server" CssClass="cob-actions-input">
                <asp:ListItem Value="NO_CONTESTA">NO_CONTESTA</asp:ListItem>
                <asp:ListItem Value="NUMERO_INVALIDO">NUMERO_INVALIDO</asp:ListItem>
                <asp:ListItem Value="CONTACTADO">CONTACTADO</asp:ListItem>
                <asp:ListItem Value="PROMESA_REGISTRADA">PROMESA_REGISTRADA</asp:ListItem>
                <asp:ListItem Value="RECONTACTAR">RECONTACTAR</asp:ListItem>
                <asp:ListItem Value="DISPUTA">DISPUTA</asp:ListItem>
                <asp:ListItem Value="ESCALADO">ESCALADO</asp:ListItem>
                <asp:ListItem Value="PAGO_CONFIRMADO">PAGO_CONFIRMADO</asp:ListItem>
                <asp:ListItem Value="SUSPENDIDO_SERVICIO">SUSPENDIDO_SERVICIO</asp:ListItem>
                <asp:ListItem Value="CANCELADO_SERVICIO">CANCELADO_SERVICIO</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtProximaFecha.ClientID %>">Proxima gestion</label>
            <asp:TextBox ID="txtProximaFecha" runat="server" TextMode="DateTimeLocal" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtEvidenciaUrl.ClientID %>">Evidencia / enlace</label>
            <asp:TextBox ID="txtEvidenciaUrl" runat="server" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div class="cob-actions-full">
            <label class="cob-actions-label" for="<%= txtObservacion.ClientID %>">Observacion</label>
            <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-actions-input cob-actions-textarea"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtFechaPromesa.ClientID %>">Fecha promesa</label>
            <asp:TextBox ID="txtFechaPromesa" runat="server" TextMode="Date" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtMontoPrometido.ClientID %>">Monto prometido</label>
            <asp:TextBox ID="txtMontoPrometido" runat="server" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtMontoAcuerdo.ClientID %>">Monto acuerdo</label>
            <asp:TextBox ID="txtMontoAcuerdo" runat="server" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtMontoInicial.ClientID %>">Inicial acuerdo</label>
            <asp:TextBox ID="txtMontoInicial" runat="server" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtNumeroCuotas.ClientID %>">Numero cuotas</label>
            <asp:TextBox ID="txtNumeroCuotas" runat="server" CssClass="cob-actions-input" Text="1"></asp:TextBox>
        </div>
        <div>
            <label class="cob-actions-label" for="<%= txtFechaRecordatorio.ClientID %>">Fecha recordatorio</label>
            <asp:TextBox ID="txtFechaRecordatorio" runat="server" TextMode="DateTimeLocal" CssClass="cob-actions-input"></asp:TextBox>
        </div>
        <div class="cob-actions-full">
            <label class="cob-actions-label" for="<%= txtAsuntoRecordatorio.ClientID %>">Asunto recordatorio</label>
            <asp:TextBox ID="txtAsuntoRecordatorio" runat="server" CssClass="cob-actions-input"></asp:TextBox>
        </div>
    </div>
</div>
