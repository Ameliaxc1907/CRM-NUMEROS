<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="DatosAccesoEfact.ascx.cs" Inherits="AspxMvc.GestionTributaria.DatosAccesoEfact" %>
<div class="fe-credentials-launch">
    <button type="button" class="fe-credentials-open radPreventDecorate" onclick="this.nextElementSibling.showModal();"><span aria-hidden="true">&#128274;</span> VER DATOS DE ACCESO</button>
    <dialog class="fe-credentials-dialog" aria-label="Datos de acceso" onclose="var p=this.querySelector('[data-pass]');p.textContent=p.dataset.pass?'••••••••':'No registrada';p.dataset.masked='1';this.querySelector('[data-toggle-pass]').textContent='VER';" onclick="if(event.target===this){var r=this.getBoundingClientRect();if(event.clientX<r.left||event.clientX>r.right||event.clientY<r.top||event.clientY>r.bottom)this.close();}">
        <div class="fe-credentials-modal-header">
            <span class="fe-credentials-modal-icon" aria-hidden="true">&#128274;</span>
            <div class="fe-credentials-modal-heading">
                <asp:Label ID="titulo" runat="server" CssClass="fe-credentials-title" Text="ACCESO A EFACT" />
                <span class="fe-credentials-modal-subtitle">Usuario, contraseña y enlace registrados para el cliente</span>
            </div>
            <button type="button" class="fe-credentials-close radPreventDecorate" aria-label="Cerrar" onclick="this.closest('dialog').close();">&times;</button>
        </div>
        <div class="fe-credentials-modal-body">
            <asp:Label ID="mensaje" runat="server" CssClass="fe-credentials-empty" />
            <div class="fe-credentials-grid">
                <div class="fe-credential-col"><span class="fe-credential-label">Usuario</span><asp:Label ID="usuario" runat="server" CssClass="fe-credential-value" /></div>
                <div class="fe-credential-col">
                    <span class="fe-credential-label">Contraseña</span>
                    <div class="fe-credential-val-row">
                        <asp:Label ID="clave" runat="server" CssClass="fe-credential-value" data-pass="" data-masked="1" Text="No registrada" />
                        <button type="button" class="fe-btn-toggle-pass radPreventDecorate" data-toggle-pass onclick="var p=this.previousElementSibling;var ver=p.dataset.masked==='1';p.textContent=ver?(p.dataset.pass||'No registrada'):(p.dataset.pass?'••••••••':'No registrada');p.dataset.masked=ver?'0':'1';this.textContent=ver?'OCULTAR':'VER';">VER</button>
                    </div>
                </div>
                <div class="fe-credential-col"><span class="fe-credential-label">Link</span><asp:HyperLink ID="enlace" runat="server" CssClass="fe-credential-link" Target="_blank" rel="noopener noreferrer" /></div>
            </div>
        </div>
    </dialog>
</div>
