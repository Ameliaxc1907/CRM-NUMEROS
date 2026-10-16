<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="VentaElectronicaDatos.ascx.cs" Inherits="AspxMvc.GestionTributaria.VentaElectronicaDatos" %>
<section id="contenido" runat="server" class="venta-electronica-datos">
    <asp:Panel ID="paquete" runat="server" CssClass="paquete-requisitos">
        <h3>Requisitos del paquete de facturación</h3><p>Los requisitos se marcan al completar los datos. Puede guardarlos pendientes.</p>
        <div class="paquete-requisitos-grid">
            <div class="paquete-requisito"><h4><span data-cumplido="pdf">N/A</span> Archivo PDF</h4>
                <asp:FileUpload ID="archivo" runat="server" accept="application/pdf,.pdf" onchange="this.closest('.paquete-requisito').querySelector('[id$=cargarArchivo]').click();" />
                <asp:Button ID="cargarArchivo" runat="server" Text="Subir PDF" CausesValidation="false" OnClick="SubirPdf" CssClass="ve-boton radPreventDecorate" Style="display:none!important" />
                <asp:Label ID="archivoActual" runat="server" data-archivo="pdf" />
                <asp:Button ID="descargar" runat="server" Text="Descargar PDF" Visible="false" OnClick="DescargarPdf" CausesValidation="false" CssClass="ve-boton radPreventDecorate" />
            </div>
            <div class="paquete-requisito"><h4><span data-cumplido="emision">N/A</span> Punto de Emisión</h4><asp:TextBox ID="emision" runat="server" MaxLength="30" data-requisito="emision" /></div>
            <div class="paquete-requisito"><h4><span data-cumplido="establecimiento">N/A</span> Punto de Establecimiento</h4><asp:TextBox ID="establecimiento" runat="server" MaxLength="30" data-requisito="establecimiento" /></div>
            <div class="paquete-requisito"><h4><span data-cumplido="secuencia">N/A</span> Secuencia</h4><asp:TextBox ID="secuencia" runat="server" MaxLength="50" data-requisito="secuencia" /></div>
            <div class="paquete-requisito"><h4><span data-cumplido="firma">N/A</span> Firma Electrónica</h4><asp:CheckBox ID="firma" runat="server" Text="Recibida" data-requisito="firma" /></div>
            <div class="paquete-requisito"><h4><span data-cumplido="clave">N/A</span> Clave</h4><asp:CheckBox ID="clave" runat="server" Text="Recibida" data-requisito="clave" /></div>
        </div>
    </asp:Panel>
    <asp:Panel ID="facturacion" runat="server" CssClass="venta-facturas">
        <button type="button" class="ve-boton" data-factura-nueva>Información del cliente</button>
        <h3>Información registrada</h3><p>Registre la información de las facturas de esta venta.</p>
        <asp:HiddenField ID="facturasJson" runat="server" Value="[]" ValidateRequestMode="Disabled" />
        <div class="ve-tabla"><table><thead><tr><th>Cliente</th><th>RUC</th><th>Concepto</th><th>Detalle</th><th>Tarifa 0%</th><th>Tarifa 15%</th><th>IVA 15%</th><th>Total</th></tr></thead><tbody data-facturas-filas></tbody></table></div>
        <p data-facturas-vacias>No hay facturas registradas.</p>
        <dialog class="ve-modal" aria-label="Información del cliente">
            <div class="ve-modal-titulo"><h3>Información del cliente</h3><button type="button" class="app-dialog-close" data-factura-cerrar aria-label="Cerrar">&times;</button></div>
            <div class="ve-campos">
                <label>Asesor<input data-campo="Asesor" readonly /></label>
                <label>Sistema de facturación<input data-campo="SistemaFacturacion" readonly /></label>
                <label>Cliente de Números<input data-campo="ClienteNumeros" readonly /></label>
                <label>Fecha de emisión<input type="date" data-campo="FechaEmision" /></label>
                <label>RUC del cliente<input data-campo="Ruc" maxlength="20" /></label>
                <label>Nombre del cliente<input data-campo="ClienteFactura" maxlength="300" /></label>
                <label>Dirección<input data-campo="Direccion" maxlength="500" /></label>
                <label>Teléfono<input data-campo="Telefono" maxlength="50" /></label>
                <label>Correo<input data-campo="Correo" maxlength="254" /></label>
                <label>Concepto<input data-campo="Concepto" maxlength="1000" /></label>
                <label>Detalle<input data-campo="Detalle" maxlength="2000" /></label>
                <label>Cantidad<input data-campo="Cantidad" inputmode="decimal" /></label>
                <label>Precio unitario<input data-campo="ValorUnitario" inputmode="decimal" /></label>
                <label>Tarifa 0%<input data-campo="FacturacionIva0" inputmode="decimal" /></label>
                <label>Tarifa 15%<input data-campo="FacturacionIva15" inputmode="decimal" /></label>
                <label>IVA 15%<input data-campo="Iva15" inputmode="decimal" /></label>
                <label>Total<input data-campo="Total" inputmode="decimal" /></label>
            </div>
            <p data-factura-error role="alert"></p><button type="button" class="ve-boton" data-factura-guardar>Guardar información</button>
        </dialog>
    </asp:Panel>
    <asp:Label ID="error" runat="server" role="alert" />
</section>
