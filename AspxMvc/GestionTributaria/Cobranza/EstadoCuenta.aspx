<%@ Page Title="Estado de cuenta" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="EstadoCuenta.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.EstadoCuenta" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { max-width:1420px;margin:0 auto;padding:28px;background:radial-gradient(circle at 92% 0,#dff3fb 0,transparent 25%),linear-gradient(145deg,#f8fcfe,#edf5f8);color:#163447; }
        .cob-page-header { position:relative;display:flex;align-items:center;gap:16px;margin:0 0 20px;padding:22px 24px;overflow:hidden;border:1px solid #d7e8ef;border-radius:18px;background:linear-gradient(110deg,#fff 0%,#f5fbfd 65%,#e7f4f9 100%);box-shadow:0 13px 28px rgba(26,73,98,.09); }.cob-page-header:after { content:'';position:absolute;right:-38px;top:-52px;width:170px;height:170px;border:28px solid rgba(23,96,135,.07);border-radius:50%; }.cob-page-icon { position:relative;z-index:1;width:52px;height:52px;display:flex;align-items:center;justify-content:center;border-radius:15px;background:linear-gradient(145deg,#176087,#2784ae);color:#fff;font-size:23px;box-shadow:0 9px 18px rgba(23,96,135,.24); }.cob-simple-page h1 { position:relative;z-index:1;margin:0;color:#14394f;font-size:28px;font-weight:900;letter-spacing:-.5px; }.cob-page-header p { position:relative;z-index:1;margin:5px 0 0;color:#5f7b8d;font-size:13px; }
        .cob-simple-card { border:1px solid #d7e5ec;border-radius:15px;background:#fff;padding:20px;margin-bottom:18px;box-shadow:0 9px 21px rgba(28,74,99,.06); }.cob-search-card { position:relative;overflow:hidden;border-top:3px solid #176087;background:linear-gradient(115deg,#fff,#f9fcfd); }.cob-search-card:after { content:'';position:absolute;right:-40px;bottom:-55px;width:175px;height:120px;border-radius:50%;background:rgba(31,133,174,.06); }.cob-search-heading { position:relative;z-index:1;display:flex;align-items:center;gap:10px;margin:0 0 17px;color:#163447;font-size:16px;font-weight:850; }.cob-search-heading i { width:32px;height:32px;display:inline-flex;align-items:center;justify-content:center;border-radius:9px;background:#e1f2f8;color:#176087; }
        .cob-form-grid { position:relative;z-index:1;display:grid;grid-template-columns:minmax(0,1fr) auto auto;gap:14px;align-items:end; }.cob-field { padding:11px 12px 12px;border:1px solid #e0ebf0;border-radius:11px;background:#fff;box-shadow:0 3px 9px rgba(28,74,99,.025); }.cob-form-action { display:flex;align-items:end; }.cob-label { display:block;margin-bottom:6px;color:#476375;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.04em; }.cob-input { width:100%;min-height:42px;border:1px solid #c8d9e3;border-radius:9px;padding:8px 11px;box-sizing:border-box;background:#fbfdfe;color:#163447;transition:border-color .18s,box-shadow .18s; }.cob-input:focus { outline:0;border-color:#4d97bb;box-shadow:0 0 0 3px rgba(23,96,135,.10); }.cob-btn { min-height:43px;padding:9px 18px;border:1px solid #176087;border-radius:10px;background:linear-gradient(135deg,#176087,#267fa6);color:#fff;font-weight:800;cursor:pointer;box-shadow:0 6px 13px rgba(23,96,135,.20);transition:transform .18s,box-shadow .18s; }.cob-btn:hover { transform:translateY(-2px);box-shadow:0 10px 18px rgba(23,96,135,.25); }.cob-btn-secondary { background:#f4fafc;color:#176087;border-color:#b9d3e2;box-shadow:none; }
        .cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;font-size:13px;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b; }.cob-summary { display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:15px;margin:20px 0; }.cob-summary-box { position:relative;overflow:hidden;min-height:94px;border:1px solid #d7e5ec;border-radius:15px;background:linear-gradient(145deg,#fff,#f8fcfd);padding:18px 65px 16px 18px;box-shadow:0 9px 18px rgba(28,74,99,.06); }.cob-summary-box:before { content:'';position:absolute;left:0;top:0;bottom:0;width:5px;background:#176087; }.cob-summary-box:after { position:absolute;right:17px;top:17px;width:37px;height:37px;display:flex;align-items:center;justify-content:center;border-radius:12px;background:#e1f2f8;color:#176087;font-size:19px;font-weight:900;content:'◉'; }.cob-summary-box:nth-child(2) { background:linear-gradient(145deg,#fff,#f4fcf8); }.cob-summary-box:nth-child(2):before { background:#1b9c75; }.cob-summary-box:nth-child(2):after { content:'$';color:#1b9c75;background:#e2f7ee; }.cob-summary-box:nth-child(3) { background:linear-gradient(145deg,#fff,#fff9ef); }.cob-summary-box:nth-child(3):before { background:#d98716; }.cob-summary-box:nth-child(3):after { content:'!';color:#d98716;background:#fff1d5; }.cob-summary-box strong { display:block;color:#607180;font-size:10px;text-transform:uppercase;letter-spacing:.05em;margin-bottom:10px;line-height:1.35; }.cob-summary-box span { display:block;color:#14394f;font-size:26px;font-weight:900;letter-spacing:-.4px;word-break:break-word; }
        .cob-statement-card { position:relative;padding:0;overflow:hidden;border-left:4px solid #176087; }.cob-statement-card:before { content:'';position:absolute;right:-35px;top:-70px;width:140px;height:140px;border-radius:50%;background:rgba(23,96,135,.045); }.cob-statement-heading { position:relative;z-index:1;display:flex;align-items:center;gap:9px;padding:18px 20px 5px;color:#163447;font-size:16px;font-weight:850; }.cob-statement-heading i { color:#176087;font-size:18px; }.cob-statement-subtitle { position:relative;z-index:1;margin:0;padding:0 20px 15px;color:#607180;font-size:12px;border-bottom:1px solid #e5eef3; }.cob-grid { position:relative;z-index:1;width:100%;border-collapse:collapse; }.cob-grid th,.cob-grid td { padding:11px 20px;border-bottom:1px solid #e8eff4;font-size:12px;vertical-align:top; }.cob-grid th { background:#f3f8fa;color:#365062;text-align:left;font-size:10px;font-weight:800;text-transform:uppercase;letter-spacing:.05em; }.cob-grid tr:last-child td { border-bottom:0; }.cob-grid tr:hover td { background:#f7fbfd; }.cob-help { margin-top:7px;color:#607180;font-size:11px; }
        @media (max-width:760px) { .cob-simple-page { padding:14px; }.cob-page-header { padding:15px; }.cob-page-icon { width:40px;height:40px; }.cob-simple-page h1 { font-size:22px; }.cob-form-grid,.cob-summary { grid-template-columns:1fr; }.cob-btn { width:100%; }.cob-statement-card { overflow-x:auto; }.cob-grid { min-width:680px; } }
    </style>
    <script type="text/javascript">
        function cobranzaEncodeHtml(value) {
            var text = value || "";
            return text
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/\"/g, "&quot;")
                .replace(/'/g, "&#39;");
        }

        function imprimirEstadoCuenta() {
            var grid = document.getElementById("<%= gvEstadoCuenta.ClientID %>");
            if (!grid) {
                return false;
            }

            var cliente = document.getElementById("<%= lblCliente.ClientID %>");
            var total = document.getElementById("<%= lblTotalPendiente.ClientID %>");
            var vencidos = document.getElementById("<%= lblVencidos.ClientID %>");
            var html = ""
                + "<!DOCTYPE html><html><head><meta charset='utf-8' />"
                + "<title>Estado de cuenta</title>"
                + "<style>"
                + "body{font-family:Arial,Helvetica,sans-serif;color:#163447;margin:24px;}"
                + "h1{margin:0 0 18px;font-size:28px;font-weight:700;}"
                + ".summary{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:12px;margin-bottom:16px;}"
                + ".box{border:1px solid #d6e2ea;border-radius:10px;background:#fff;padding:14px;}"
                + ".box strong{display:block;color:#607180;font-size:11px;text-transform:uppercase;margin-bottom:8px;}"
                + ".box span{display:block;color:#163447;font-size:24px;font-weight:700;}"
                + ".card{border:1px solid #d6e2ea;border-radius:10px;background:#fff;padding:16px;}"
                + "table{width:100%;border-collapse:collapse;}"
                + "th,td{padding:8px 7px;border-bottom:1px solid #e8eff4;font-size:12px;vertical-align:top;text-align:left;}"
                + "th{background:#f5f9fc;color:#365062;font-size:11px;text-transform:uppercase;}"
                + "@page{size:auto;margin:14mm;}"
                + "</style></head><body>"
                + "<h1>Estado de cuenta</h1>"
                + "<div class='summary'>"
                + "<div class='box'><strong>Cliente</strong><span>" + cobranzaEncodeHtml(cliente ? (cliente.innerText || cliente.textContent) : "-") + "</span></div>"
                + "<div class='box'><strong>Total pendiente</strong><span>" + cobranzaEncodeHtml(total ? (total.innerText || total.textContent) : "0.00") + "</span></div>"
                + "<div class='box'><strong>Documentos vencidos</strong><span>" + cobranzaEncodeHtml(vencidos ? (vencidos.innerText || vencidos.textContent) : "0") + "</span></div>"
                + "</div>"
                + "<div class='card'>" + grid.outerHTML + "</div>"
                + "</body></html>";

            var printWindow = window.open("", "_blank", "width=980,height=760");
            if (!printWindow) {
                return false;
            }

            printWindow.document.open();
            printWindow.document.write(html);
            printWindow.document.close();
            printWindow.focus();

            window.setTimeout(function () {
                printWindow.print();
                printWindow.close();
            }, 250);

            return false;
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-header no-print"><div class="cob-page-icon"><i class="fa fa-file-text-o"></i></div><div><h1>Estado de cuenta</h1><p>Consulta el saldo, vencimientos y documentos pendientes de cada cliente.</p></div></div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-search-card no-print">
            <div class="cob-search-heading"><i class="fa fa-search"></i>Buscar cliente</div>
            <div class="cob-form-grid" data-filtros-auto="1">
                <div class="cob-field">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="cob-form-action">
                    <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
                </div>
                <div class="cob-form-action">
                    <asp:Button ID="btnImprimir" runat="server" Text="Imprimir" CssClass="cob-btn cob-btn-secondary" OnClientClick="return imprimirEstadoCuenta();" UseSubmitBehavior="false" />
                </div>
            </div>
        </div>

        <div class="print-area" id="estadoCuentaPrintArea">
            <div class="cob-summary">
                <div class="cob-summary-box"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-summary-box"><strong>Total pendiente</strong><span><asp:Label ID="lblTotalPendiente" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-summary-box"><strong>Documentos vencidos</strong><span><asp:Label ID="lblVencidos" runat="server" Text="0"></asp:Label></span></div>
            </div>

            <div class="cob-simple-card cob-statement-card">
                <div class="cob-statement-heading"><i class="fa fa-list-alt"></i>Detalle de documentos</div>
                <p class="cob-statement-subtitle">Documentos pendientes y su estado de cobranza.</p>
                <asp:GridView ID="gvEstadoCuenta" runat="server" AutoGenerateColumns="False" CssClass="cob-grid">
                    <Columns>
                        <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                        <asp:BoundField DataField="FechaEmision" HeaderText="Emision" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" />
                        <asp:BoundField DataField="FechaVencimiento" HeaderText="Vencimiento" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" />
                        <asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo pendiente" DataFormatString="{0:N2}" HtmlEncode="false" />
                        <asp:BoundField DataField="EstadoCobranza" HeaderText="Estado" />
                        <asp:BoundField DataField="DiasMora" HeaderText="Dias mora" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
