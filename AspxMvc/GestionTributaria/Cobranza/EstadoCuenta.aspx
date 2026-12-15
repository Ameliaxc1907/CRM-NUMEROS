<%@ Page Title="Estado de cuenta" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="EstadoCuenta.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.EstadoCuenta" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { max-width:1420px;margin:0 auto;padding:24px;background:radial-gradient(circle at 92% 0,#dff3fb 0,transparent 25%),linear-gradient(145deg,#f8fcfe,#edf5f8);color:#0f172a; }
        .cob-page-header { position:relative;display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:14px;margin:0 0 16px;padding:0;background:transparent;border:0;box-shadow:none; }
        .cob-page-title-wrap { display:flex;align-items:center;gap:13px;position:relative;z-index:1; }
        .cob-page-icon { width:42px;height:42px;display:flex;align-items:center;justify-content:center;border-radius:10px;border:1px solid #c9dcf8;background:#eaf2ff;color:#075ccf;font-size:20px;box-shadow:none;flex-shrink:0; }
        .cob-page-icon svg, .cob-search-heading svg { width:20px;height:20px;stroke:currentColor !important;fill:none !important;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .cob-simple-page h1 { margin:0;color:#102b58;font-size:24px;font-weight:900;letter-spacing:-.3px; }
        .cob-page-header p { margin:4px 0 0;color:#64748b;font-size:12.5px; }
        .cob-header-actions { display:flex;flex-wrap:wrap;gap:10px;position:relative;z-index:1; }

        .cob-simple-card { border:1px solid #dce7ee;border-radius:14px;background:#fff;padding:18px 20px;margin-bottom:16px;box-shadow:0 6px 18px rgba(15,23,42,.05); }
        .cob-search-card { border-top:3px solid #00b0f0; }
        .cob-search-heading { display:flex;align-items:center;gap:9px;margin:0 0 14px;color:#0f172a;font-size:15px;font-weight:800; }
        .cob-search-heading i { width:30px;height:30px;display:inline-flex;align-items:center;justify-content:center;border-radius:8px;background:#e0f2fe;color:#0284c7; }
        .cob-form-grid { display:grid;grid-template-columns:minmax(0,1fr) auto auto;gap:12px;align-items:end; }
        .cob-field { padding:10px 12px;border:1px solid #e2e8f0;border-radius:10px;background:#f8fafc; }
        .cob-check-field { display:flex;align-items:center;min-height:42px;padding:0 12px;border:1px solid #cbd5e1;border-radius:10px;background:#f8fafc;font-size:12.5px;font-weight:700;color:#0f172a;white-space:nowrap; }
        .cob-check-field input { margin-right:7px;cursor:pointer;accent-color:#0284c7; }
        .cob-check-field label,
        .cob-check-field label.rfdCheckboxUnchecked,
        .cob-check-field label.rfdCheckboxChecked { margin:0;cursor:pointer;color:#0f172a !important;background-color:transparent !important;border-color:transparent !important; }
        .cob-check-field .rfdCheckboxChecked:before { background-color:#0284c7 !important;border-color:#0284c7 !important;color:#fff !important; }
        .cob-form-action { display:flex;align-items:end; }
        .cob-label { display:block;margin-bottom:5px;color:#475569;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.04em; }
        .cob-input { width:100%;min-height:40px;border:1px solid #cbd5e1;border-radius:8px;padding:7px 11px;box-sizing:border-box;background:#fff;color:#0f172a;font-size:13px;transition:border-color .18s,box-shadow .18s; }
        .cob-input:focus { outline:0;border-color:#0ea5e9;box-shadow:0 0 0 3px rgba(14,165,233,.15); }
        .cob-btn { min-height:41px;padding:8px 16px;border:1px solid #0284c7;border-radius:9px;background:linear-gradient(135deg,#0ea5e9,#0284c7);color:#fff;font-size:13px;font-weight:800;cursor:pointer;box-shadow:0 5px 12px rgba(2,132,199,.20);transition:transform .15s,box-shadow .15s;white-space:nowrap; }
        .cob-btn:hover { transform:translateY(-1px);box-shadow:0 8px 16px rgba(2,132,199,.26); }
        .cob-btn-secondary { background:#fff;color:#0f172a;border-color:#cbd5e1;box-shadow:none; }
        .cob-btn-secondary:hover { border-color:#0ea5e9;color:#0284c7;box-shadow:0 4px 10px rgba(15,23,42,.06); }
        .cob-help { margin-top:5px;color:#64748b;font-size:11px; }
        .cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;font-size:13px;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b; }
        .cob-info { display:block;padding:10px 13px;border-radius:9px;margin-bottom:14px;font-size:12.5px;background:#eff6ff;color:#1d4ed8;border:1px solid #bfdbfe; }

        .cob-summary { display:grid;grid-template-columns:minmax(0,1.4fr) minmax(220px,1fr) minmax(200px,1fr);gap:14px;margin:0 0 18px; }
        .cob-summary-box { position:relative;overflow:hidden;display:flex;flex-direction:column;justify-content:center;min-height:84px;border:1px solid #dbe6f2;border-radius:12px;background:linear-gradient(145deg,#ffffff 62%,#f4f9ff 100%);padding:15px 18px 15px 20px;box-shadow:0 4px 14px rgba(15,23,42,.05); }
        .cob-summary-box:before { content:'';position:absolute;left:0;top:0;bottom:0;width:4px;background:#00b0f0; }
        .cob-summary-box:after { display:none; }
        .cob-summary-box:nth-child(2) { background:linear-gradient(145deg,#ffffff 62%,#eefcf5 100%); }
        .cob-summary-box:nth-child(2):before { background:#10b981; }
        .cob-summary-box:nth-child(3) { background:linear-gradient(145deg,#ffffff 62%,#fff9eb 100%); }
        .cob-summary-box:nth-child(3):before { background:#f59e0b; }
        .cob-summary-box strong { display:block;color:#5b6f86;font-size:10.5px;font-weight:800;text-transform:uppercase;letter-spacing:.06em;margin-bottom:6px; }
        .cob-summary-box > span { display:block;color:#0f172a;font-size:22px;line-height:1.2;font-weight:900;letter-spacing:-.2px; }
        .cob-summary-box > span span { display:inline;font-size:inherit;font-weight:inherit;color:inherit; }
        .cob-summary-box.is-currency > span { white-space:nowrap;font-variant-numeric:tabular-nums; }
        html[data-theme="dark"] .cob-summary-box { border-color:var(--crm-border,#3A4859);background:var(--crm-bg-surface,#1f2b3a); }
        html[data-theme="dark"] .cob-summary-box strong { color:var(--crm-text-secondary,#94a3b8); }
        html[data-theme="dark"] .cob-summary-box > span { color:var(--crm-text-primary,#F1F5F9); }

        /* Hoja oficial estilo HTML de referencia */
        .ec-sheet { background:#fff;color:#0f172a;border:1px solid #cbd5e1;border-radius:12px;overflow:hidden;box-shadow:0 10px 25px rgba(15,23,42,.07); }
        .ec-banner { display:flex;justify-content:space-between;align-items:center;gap:12px;background:#00b0f0;color:#fff;padding:14px 20px; }
        .ec-banner-title { font-size:20px;font-style:italic;font-weight:800;letter-spacing:-.2px; }
        .ec-logo-box { background:#fff;color:#0077b6;padding:5px 12px;border-radius:7px;text-align:right;line-height:1.15;box-shadow:0 2px 6px rgba(0,0,0,.1); }
        .ec-logo-title { font-weight:900;font-size:15px;letter-spacing:.5px; }
        .ec-logo-sub { font-size:8.5px;font-weight:800;color:#64748b; }
        .ec-client-meta { display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px 18px;padding:14px 20px;border-bottom:1px solid #e2e8f0;background:#f8fafc;font-size:12.5px; }
        .ec-meta-item strong { display:block;font-size:10px;text-transform:uppercase;letter-spacing:.05em;color:#64748b;margin-bottom:2px; }
        .ec-meta-item span { font-weight:700;color:#0f172a;word-break:break-word; }

        .ec-table-wrap { overflow-x:auto; }
        .ec-grid { width:100%;border-collapse:collapse;font-size:12px; }
        .ec-grid th { background:#00b0f0;color:#fff;padding:9px 10px;text-align:left;font-size:10.5px;font-weight:800;text-transform:uppercase;letter-spacing:.04em;white-space:nowrap;border-bottom:1px solid #0284c7; }
        .ec-grid td { padding:9px 10px;border-bottom:1px solid #e2e8f0;vertical-align:top;color:#0f172a;word-wrap:break-word; }
        .ec-grid tr:hover td { background:#f8fafc; }
        .ec-grid tr.cob-row-paid td { color:#64748b;background:#fafafa; }
        .ec-grid th.num, .ec-grid td.num { text-align:right;font-variant-numeric:tabular-nums;white-space:nowrap; }
        .ec-service-cell { font-weight:700;min-width:150px;max-width:240px; }
        .ec-detail-cell { min-width:160px;max-width:270px;color:#334155; }
        .ec-subnote { display:block;font-size:10px;color:#0284c7;margin-top:2px;font-weight:600; }

        .ec-pill { display:inline-block;padding:3px 8px;border-radius:999px;font-size:10.5px;font-weight:800;white-space:nowrap; }
        .ec-pill-pend { background:#fef3c7;color:#b45309;border:1px solid #fde68a; }
        .ec-pill-parc { background:#dbeafe;color:#1d4ed8;border:1px solid #bfdbfe; }
        .ec-pill-pag { background:#d1fae5;color:#047857;border:1px solid #a7f3d0; }
        .ec-pill-alert { background:#fee2e2;color:#b91c1c;border:1px solid #fecaca; }

        .ec-total-bar { display:flex;justify-content:flex-end;align-items:center;gap:14px;padding:12px 20px;background:#f8fafc;border-top:1px solid #cbd5e1;font-size:14px; }
        .ec-total-bar strong { font-style:italic;color:#334155; }
        .ec-total-val { font-size:17px;font-weight:900;color:#0f172a;font-variant-numeric:tabular-nums; }

        .ec-footer-box { margin:14px 20px 18px;border:1px solid #94a3b8;border-radius:8px;padding:11px 14px;text-align:center;font-size:11.5px;line-height:1.5;color:#0f172a;background:#fff; }

        .ec-edit-input { width:86px;padding:4px 6px;border:1px solid #94a3b8;border-radius:6px;text-align:right;font-size:12px;font-weight:700;color:#0f172a;background:#fff;font-variant-numeric:tabular-nums; }
        .ec-row-actions { display:inline-flex;gap:6px;align-items:center;white-space:nowrap; }
        .ec-act-link { display:inline-block;padding:3px 8px;border:1px solid #cbd5e1;border-radius:6px;background:#fff;color:#0284c7 !important;font-size:11px;font-weight:800;text-decoration:none !important;cursor:pointer; }
        .ec-act-link:hover { border-color:#0ea5e9;background:#f0f9ff; }
        .ec-act-link.save { border-color:#16a34a;background:#f0fdf4;color:#15803d !important; }
        .ec-act-link.cancel { border-color:#cbd5e1;color:#475569 !important; }
        html[data-theme="dark"] .ec-total-bar { background:var(--crm-bg-surface-2,#273547);border-top-color:var(--crm-border,#3A4859); }
        html[data-theme="dark"] .ec-total-bar strong { color:var(--crm-text-secondary,#B8C4D3); }
        html[data-theme="dark"] .ec-total-val { color:var(--crm-text-primary,#F1F5F9); }
        html[data-theme="dark"] .ec-edit-input { background:var(--crm-bg-input,#16202C);color:var(--crm-text-primary,#F1F5F9);border-color:var(--crm-border,#3A4859); }
        html[data-theme="dark"] .ec-act-link { background:var(--crm-bg-surface-2,#273547);border-color:var(--crm-border,#3A4859);color:var(--crm-text-link,#70B1F0) !important; }
        html[data-theme="dark"] .ec-act-link.save { background:rgba(67,181,129,.18);border-color:rgba(67,181,129,.5);color:#6ee7b7 !important; }
        html[data-theme="dark"] .ec-act-link.cancel { color:var(--crm-text-secondary,#B8C4D3) !important; }

        @media (max-width:1024px) {
            .cob-form-grid { grid-template-columns:1fr 1fr; }
            .cob-field { grid-column:1 / -1; }
        }
        @media (max-width:760px) {
            .cob-simple-page { padding:12px; }
            .cob-form-grid, .cob-summary, .ec-client-meta { grid-template-columns:1fr; }
            .cob-btn { width:100%; }
            .ec-banner { flex-direction:column;align-items:flex-start; }
        }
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
            var sheet = document.getElementById("estadoCuentaPrintArea");
            var grid = document.getElementById("<%= gvEstadoCuenta.ClientID %>");
            if (!sheet || !grid) {
                return false;
            }

            var html = ""
                + "<!DOCTYPE html><html><head><meta charset='utf-8' />"
                + "<title>Estado de cuenta</title>"
                + "<style>"
                + "body{font-family:Arial,Helvetica,sans-serif;color:#0f172a;margin:18px;}"
                + ".ec-sheet{border:1px solid #cbd5e1;border-radius:8px;overflow:hidden;}"
                + ".ec-banner{display:flex;justify-content:space-between;align-items:center;background:#00b0f0;color:#fff;padding:12px 16px;-webkit-print-color-adjust:exact;print-color-adjust:exact;}"
                + ".ec-banner-title{font-size:18px;font-style:italic;font-weight:700;}"
                + ".ec-logo-box{background:#fff;color:#0077b6;padding:4px 10px;border-radius:6px;text-align:right;line-height:1.15;}"
                + ".ec-logo-title{font-weight:900;font-size:14px;}.ec-logo-sub{font-size:8px;color:#64748b;font-weight:700;}"
                + ".ec-client-meta{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:8px 14px;padding:10px 16px;border-bottom:1px solid #e2e8f0;background:#f8fafc;font-size:11.5px;}"
                + ".ec-meta-item strong{display:block;font-size:9.5px;text-transform:uppercase;color:#64748b;}"
                + ".ec-meta-item span{font-weight:700;}"
                + "table{width:100%;border-collapse:collapse;font-size:10.5px;}"
                + "th{background:#00b0f0;color:#fff;padding:7px 6px;text-align:left;font-size:9.5px;text-transform:uppercase;-webkit-print-color-adjust:exact;print-color-adjust:exact;}"
                + "td{padding:7px 6px;border-bottom:1px solid #e2e8f0;vertical-align:top;}"
                + "th.num,td.num{text-align:right;white-space:nowrap;}"
                + "tr.cob-row-paid td{color:#64748b;}"
                + ".ec-subnote{display:block;font-size:9px;color:#0284c7;}"
                + ".ec-pill{display:inline-block;padding:2px 6px;border-radius:999px;font-size:9.5px;font-weight:700;border:1px solid #cbd5e1;}"
                + ".ec-total-bar{display:flex;justify-content:flex-end;gap:12px;padding:10px 16px;background:#f8fafc;border-top:1px solid #cbd5e1;font-size:12.5px;font-weight:700;}"
                + ".ec-footer-box{margin:10px 16px 14px;border:1px solid #94a3b8;padding:9px 12px;text-align:center;font-size:10.5px;line-height:1.45;color:#0f172a;}"
                + ".cob-summary{display:none;}"
                + "@page{size:A4;margin:10mm;}"
                + "</style></head><body>"
                + sheet.innerHTML
                + "</body></html>";

            var printWindow = window.open("", "_blank", "width=1020,height=780");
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
        <div class="cob-page-header no-print">
            <div class="cob-page-title-wrap">
                <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" fill="none"></path><polyline points="14 2 14 8 20 8" fill="none"></polyline><line x1="16" x2="8" y1="13" y2="13"></line><line x1="16" x2="8" y1="17" y2="17"></line></svg></div>
                <div>
                    <div style="margin-bottom:3px;color:#5d7190;font-size:11.5px;font-weight:800;">Cobranzas / Estado de cuenta</div>
                    <h1>Estado de cuenta</h1>
                    <p>Consulta detallada de obligaciones, servicios, abonos, vencimientos y saldos reales por cliente.</p>
                </div>
            </div>
        </div>

        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblInfoEstadoCuenta" runat="server" CssClass="cob-info" Visible="false"></asp:Label>

        <div class="cob-simple-card cob-search-card no-print">
            <div id="divHeadingBusqueda" runat="server" class="cob-search-heading"><svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="color:#0284c7;"><circle cx="11" cy="11" r="8" fill="none"></circle><path d="m21 21-4.3-4.3" fill="none"></path></svg>Buscar cliente</div>
            <div class="cob-form-grid">
                <div id="divCampoCliente" runat="server" class="cob-field">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Buscar por código, nombre, razón social, RUC o cédula"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba el código interno, nombre o RUC/cédula; la consulta se actualiza automáticamente al seleccionar o cambiar el cliente.</div>
                </div>
                <div id="divCheckPagados" runat="server" class="cob-check-field">
                    <asp:CheckBox ID="chkIncluirPagados" runat="server" Text="Incluir documentos pagados" AutoPostBack="true" OnCheckedChanged="chkIncluirPagados_CheckedChanged" />
                </div>
                <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-btn" OnClick="btnConsultar_Click" CausesValidation="false" Visible="false" />
                <div class="cob-form-action">
                    <asp:Button ID="btnDescargarPdf" runat="server" Text="Descargar PDF" CssClass="cob-btn cob-btn-secondary" OnClick="btnDescargarPdf_Click" CausesValidation="false" />
                </div>
            </div>
        </div>

        <div class="print-area" id="estadoCuentaPrintArea">
            <div class="cob-summary">
                <div class="cob-summary-box"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-summary-box is-currency"><strong>Total pendiente</strong><span>$&nbsp;<asp:Label ID="lblTotalPendiente" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-summary-box is-currency"><strong>Documentos vencidos</strong><span><asp:Label ID="lblVencidos" runat="server" Text="0"></asp:Label></span></div>
            </div>

            <div class="ec-sheet">
                <div class="ec-banner">
                    <div class="ec-banner-title">Estado de cuenta Números Asesores</div>
                    <div class="ec-logo-box">
                        <div class="ec-logo-title">NÚMEROS</div>
                        <div class="ec-logo-sub">ASESORÍA Y SERVICIOS</div>
                    </div>
                </div>

                <div class="ec-client-meta">
                    <div class="ec-meta-item"><strong>Cliente</strong><span><asp:Label ID="lblEcCliente" runat="server" Text="-"></asp:Label></span></div>
                    <div class="ec-meta-item"><strong>Código / Identificación</strong><span><asp:Label ID="lblEcCodigo" runat="server" Text="-"></asp:Label></span></div>
                    <div class="ec-meta-item"><strong>Fecha de emisión</strong><span><asp:Label ID="lblEcFecha" runat="server" Text="-"></asp:Label></span></div>
                </div>

                <div class="ec-table-wrap">
                    <asp:GridView ID="gvEstadoCuenta" runat="server" AutoGenerateColumns="False" CssClass="ec-grid"
                        DataKeyNames="IdDocumentoCartera"
                        EmptyDataText="No existen documentos para mostrar con el filtro actual."
                        OnRowDataBound="gvEstadoCuenta_RowDataBound"
                        OnRowEditing="gvEstadoCuenta_RowEditing"
                        OnRowUpdating="gvEstadoCuenta_RowUpdating"
                        OnRowCancelingEdit="gvEstadoCuenta_RowCancelingEdit">
                        <Columns>
                            <asp:BoundField DataField="NumeroDocumento" HeaderText="Proceso" ReadOnly="true" />
                            <asp:BoundField DataField="FechaEmision" HeaderText="Emisión" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" NullDisplayText="-" ReadOnly="true" />
                            <asp:BoundField DataField="FechaVencimiento" HeaderText="Vence" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" NullDisplayText="-" ReadOnly="true" />
                            <asp:BoundField DataField="Servicio" HeaderText="Servicio" ItemStyle-CssClass="ec-service-cell" ReadOnly="true" />
                            <asp:BoundField DataField="Detalle" HeaderText="Detalle" ItemStyle-CssClass="ec-detail-cell" ReadOnly="true" />
                            <asp:TemplateField HeaderText="Deuda" HeaderStyle-CssClass="num" ItemStyle-CssClass="num">
                                <ItemTemplate>
                                    <%# FormatearMonto(Eval("MontoOriginal")) %>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditDeuda" runat="server" CssClass="ec-edit-input"
                                        Text='<%# FormatearMontoEdicion(Eval("MontoOriginal")) %>' />
                                </EditItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Abono" HeaderStyle-CssClass="num" ItemStyle-CssClass="num">
                                <ItemTemplate>
                                    <%# FormatearAbono(Eval("MontoPagado")) %>
                                    <%# FormatearAjustes(Eval("Anticipo"), Eval("MontoCondonado")) %>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <asp:TextBox ID="txtEditAbono" runat="server" CssClass="ec-edit-input"
                                        Text='<%# FormatearMontoEdicion(Eval("MontoPagado")) %>' />
                                    <%# FormatearAjustes(Eval("Anticipo"), Eval("MontoCondonado")) %>
                                </EditItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Saldo" HeaderStyle-CssClass="num" ItemStyle-CssClass="num">
                                <ItemTemplate>
                                    <strong><%# FormatearMonto(Eval("SaldoPendiente")) %></strong>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class='ec-pill <%# CssEstado(Eval("EstadoCobranza"), Eval("SaldoPendiente")) %>'>
                                        <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("EstadoCobranza"))) %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Mora" HeaderStyle-CssClass="num" ItemStyle-CssClass="num">
                                <ItemTemplate>
                                    <%# Convert.ToString(Eval("DiasMora")) %> d
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Acción">
                                <ItemTemplate>
                                    <span class="ec-row-actions">
                                        <asp:LinkButton ID="lnkEditarFila" runat="server" CommandName="Edit" CausesValidation="false" CssClass="ec-act-link">Editar</asp:LinkButton>
                                    </span>
                                </ItemTemplate>
                                <EditItemTemplate>
                                    <span class="ec-row-actions">
                                        <asp:LinkButton ID="lnkGuardarFila" runat="server" CommandName="Update" CausesValidation="false" CssClass="ec-act-link save">Guardar</asp:LinkButton>
                                        <asp:LinkButton ID="lnkCancelarFila" runat="server" CommandName="Cancel" CausesValidation="false" CssClass="ec-act-link cancel">Cancelar</asp:LinkButton>
                                    </span>
                                </EditItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>

                <div class="ec-total-bar">
                    <strong>Total saldo pendiente:</strong>
                    <span class="ec-total-val">$ <asp:Label ID="lblTotalFooter" runat="server" Text="0.00"></asp:Label></span>
                </div>

                <div class="ec-footer-box" id="ecBankPlaceholder">
                    Por favor realizar su pago a la Cuenta Corriente <strong>Banco Pichincha N.º 2100332918</strong>, RUC <strong>1793225825001</strong>, a nombre de <strong>NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA S.A.S.</strong><br />
                    <strong>Le agradecemos confirmar su pago a:</strong><br />
                    administrativo@numerosasesores.com &nbsp;&nbsp;&nbsp;&nbsp; WhatsApp: 098-458-2615
                </div>
            </div>
        </div>
    </div>
</asp:Content>
