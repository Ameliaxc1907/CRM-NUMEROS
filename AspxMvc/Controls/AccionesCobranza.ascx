<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AccionesCobranza.ascx.cs" Inherits="AspxMvc.Controls.AccionesCobranza" %>

<style>
    .gestion-form { padding:19px; border:1px solid #d6e2f0; border-radius:11px; background:#fbfcfe; }
    .gestion-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:16px; }
    .gestion-full { grid-column:1 / -1; } .gestion-hidden { display:none; }
    .gestion-conditional { display:none; }
    .gestion-label { display:block; margin-bottom:6px; color:#516782; font-size:12px; line-height:1.3; font-weight:900; text-transform:uppercase; }
    .gestion-input { width:100%; min-height:44px; border:1px solid #c4d3e5; border-radius:8px; padding:10px 12px; background:#fff; box-sizing:border-box; color:#20344e; font-size:14px; }
    .gestion-input:focus { outline:0; border-color:#6ca4ed; box-shadow:0 0 0 3px rgba(7,92,207,.09); }
    .gestion-textarea { min-height:118px; line-height:1.5; resize:vertical; }
    .gestion-help { margin:0 0 15px; color:#657993; font-size:13px; line-height:1.5; }
    @media(max-width:620px){.gestion-grid{grid-template-columns:1fr}.gestion-full{grid-column:span 1}}
</style>

<div class="gestion-form">
    <p class="gestion-help">Registra el resultado real del contacto y define la siguiente acción. Los campos especiales aparecen según la gestión elegida.</p>
    <div class="gestion-grid">
        <div class="gestion-hidden">
            <label class="gestion-label" for="<%= ddlTipoGestion.ClientID %>">Acción</label>
            <asp:DropDownList ID="ddlTipoGestion" runat="server" CssClass="gestion-input">
                <asp:ListItem Value="LLAMADA">Llamar</asp:ListItem><asp:ListItem Value="WHATSAPP">Mensaje WhatsApp</asp:ListItem><asp:ListItem Value="CORREO">Enviar correo</asp:ListItem><asp:ListItem Value="SUSPENSION">Suspender servicio</asp:ListItem><asp:ListItem Value="ACUERDO">Acuerdo de pago</asp:ListItem><asp:ListItem Value="RECORDATORIO">Generar recordatorio</asp:ListItem><asp:ListItem Value="ESTADO_CUENTA">Enviar estado de cuenta</asp:ListItem><asp:ListItem Value="REGISTRAR_PAGO">Facturar cobro / registrar pago</asp:ListItem><asp:ListItem Value="NOTA_INTERNA">Nota interna</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div class="js-hide-on-note">
            <label class="gestion-label" for="<%= ddlResultado.ClientID %>">Resultado / ¿respondió?</label>
            <asp:DropDownList ID="ddlResultado" runat="server" CssClass="gestion-input" onchange="actualizarCamposGestionCobranza()">
                <asp:ListItem Value="CONTACTADO">Respondió / contactado</asp:ListItem>
                <asp:ListItem Value="NO_CONTESTA">No respondió</asp:ListItem>
                <asp:ListItem Value="NUMERO_INVALIDO">Número inválido</asp:ListItem>
                <asp:ListItem Value="PROMESA_REGISTRADA">Promesa de pago</asp:ListItem>
                <asp:ListItem Value="RECONTACTAR">Recontactar</asp:ListItem>
                <asp:ListItem Value="DISPUTA">Cliente presenta disputa</asp:ListItem>
                <asp:ListItem Value="ESCALADO">Caso escalado</asp:ListItem>
                <asp:ListItem Value="PAGO_CONFIRMADO">Pago confirmado</asp:ListItem>
                <asp:ListItem Value="SUSPENDIDO_SERVICIO">Servicio suspendido</asp:ListItem>
                <asp:ListItem Value="CANCELADO_SERVICIO">Servicio cancelado</asp:ListItem>
                <asp:ListItem Value="REGISTRADA">Registrada</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div class="js-hide-on-note">
            <label class="gestion-label" for="<%= txtProximaFecha.ClientID %>">Fecha de la siguiente acción</label>
            <asp:TextBox ID="txtProximaFecha" runat="server" TextMode="DateTimeLocal" CssClass="gestion-input" />
        </div>
        <div class="gestion-full">
            <label class="gestion-label" for="<%= txtObservacion.ClientID %>">Detalle de lo realizado</label>
            <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="gestion-input gestion-textarea" placeholder="Qué se conversó, respuesta del cliente, compromiso y cualquier dato relevante." />
        </div>
        <div class="js-hide-on-note">
            <label class="gestion-label" for="<%= txtEvidenciaUrl.ClientID %>">Evidencia o enlace (opcional)</label>
            <asp:TextBox ID="txtEvidenciaUrl" runat="server" CssClass="gestion-input" placeholder="URL de soporte o evidencia" />
        </div>
        <div class="gestion-conditional js-promesa">
            <label class="gestion-label" for="<%= txtFechaPromesa.ClientID %>">Fecha de promesa</label>
            <asp:TextBox ID="txtFechaPromesa" runat="server" TextMode="Date" CssClass="gestion-input" />
        </div>
        <div class="gestion-conditional js-promesa">
            <label class="gestion-label" for="<%= txtMontoPrometido.ClientID %>">Monto prometido</label>
            <asp:TextBox ID="txtMontoPrometido" runat="server" CssClass="gestion-input" />
        </div>
        <div class="gestion-conditional js-acuerdo">
            <label class="gestion-label" for="<%= txtMontoAcuerdo.ClientID %>">Monto total del acuerdo</label>
            <asp:TextBox ID="txtMontoAcuerdo" runat="server" CssClass="gestion-input" />
        </div>
        <div class="gestion-conditional js-acuerdo">
            <label class="gestion-label" for="<%= txtMontoInicial.ClientID %>">Pago inicial</label>
            <asp:TextBox ID="txtMontoInicial" runat="server" CssClass="gestion-input" />
        </div>
        <div class="gestion-conditional js-acuerdo">
            <label class="gestion-label" for="<%= txtNumeroCuotas.ClientID %>">Número de cuotas</label>
            <asp:TextBox ID="txtNumeroCuotas" runat="server" CssClass="gestion-input" Text="1" />
        </div>
        <div class="gestion-conditional js-recordatorio">
            <label class="gestion-label" for="<%= txtFechaRecordatorio.ClientID %>">Fecha del recordatorio</label>
            <asp:TextBox ID="txtFechaRecordatorio" runat="server" TextMode="DateTimeLocal" CssClass="gestion-input" />
        </div>
        <div class="gestion-conditional js-recordatorio gestion-full">
            <label class="gestion-label" for="<%= txtAsuntoRecordatorio.ClientID %>">Asunto del recordatorio</label>
            <asp:TextBox ID="txtAsuntoRecordatorio" runat="server" CssClass="gestion-input" />
        </div>
    </div>
</div>

<script type="text/javascript">
    function actualizarCamposGestionCobranza() {
        var tipo = document.getElementById('<%= ddlTipoGestion.ClientID %>');
        var resultado = document.getElementById('<%= ddlResultado.ClientID %>');
        if (!tipo || !resultado) return;
        var condicionales = document.querySelectorAll('.gestion-conditional');
        for (var i=0;i<condicionales.length;i++) condicionales[i].style.display='none';
        var ocultables = document.querySelectorAll('.js-hide-on-note');
        for (var j=0;j<ocultables.length;j++) ocultables[j].style.display = (tipo.value === 'NOTA_INTERNA') ? 'none' : '';
        if (resultado.value === 'PROMESA_REGISTRADA' && tipo.value !== 'NOTA_INTERNA') mostrarGestion('.js-promesa');
        if (tipo.value === 'ACUERDO') mostrarGestion('.js-acuerdo');
        if (tipo.value === 'RECORDATORIO') mostrarGestion('.js-recordatorio');
    }
    function mostrarGestion(selector) {
        var campos = document.querySelectorAll(selector);
        for (var i=0;i<campos.length;i++) campos[i].style.display='block';
    }
    setTimeout(actualizarCamposGestionCobranza, 0);
</script>
