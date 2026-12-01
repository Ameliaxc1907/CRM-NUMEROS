<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AnalisisDocumentalRentaControl.ascx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisDocumentalRentaControl" %>

<style type="text/css">
    .adr-wrap { border: 1px solid #bfdbfe; border-radius: 10px; background: #ffffff; padding: 14px; margin-top: 10px; display: grid; gap: 12px; }
    .adr-header { display: flex; justify-content: space-between; align-items: flex-start; flex-wrap: wrap; gap: 10px; padding-bottom: 10px; border-bottom: 1px solid #e2e8f0; }
    .adr-title { margin: 0; font-size: 14px; font-weight: 800; color: #0c4a6e; letter-spacing: 0.02em; }
    .adr-meta { font-size: 12px; color: #475569; margin-top: 3px; }
    .adr-badge { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 11px; font-weight: 700; }
    .adr-badge-ok { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
    .adr-badge-warn { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
    .adr-badge-info { background: #e0f2fe; color: #075985; border: 1px solid #7dd3fc; }
    .adr-upload-box { background: #f8fafc; border: 1px dashed #93c5fd; border-radius: 8px; padding: 10px 12px; display: grid; gap: 8px; }
    .adr-tabs { display: flex; gap: 6px; border-bottom: 2px solid #e2e8f0; padding-bottom: 0; }
    .adr-tab-btn { padding: 8px 14px; border: 1px solid transparent; border-bottom: none; border-radius: 8px 8px 0 0; background: #f1f5f9; color: #334155; font-size: 12px; font-weight: 700; cursor: pointer; }
    .adr-tab-btn.active { background: #0284c7; color: #ffffff; border-color: #0284c7; }
    .adr-sheet-wrap { overflow-x: auto; border: 1px solid #cbd5e1; border-radius: 8px; }
    .adr-sheet { width: 100%; border-collapse: collapse; font-size: 12px; }
    .adr-sheet th { background: #0f4c81; color: #ffffff; padding: 7px 8px; text-align: left; border: 1px solid #1e3a8a; font-weight: 700; white-space: nowrap; }
    .adr-sheet td { padding: 6px 8px; border: 1px solid #e2e8f0; vertical-align: middle; }
    .adr-sheet tr:nth-child(even) td { background: #f8fafc; }
    .adr-sheet tr.adr-calc td { background: #eff6ff; font-weight: 700; }
    .adr-num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
    .adr-rev { background: #fffbeb !important; color: #92400e; font-weight: 700; }
    .adr-mod { background: #ecfdf5 !important; }
    .adr-input-num { width: 100px; text-align: right; padding: 4px 6px; border: 1px solid #94a3b8; border-radius: 4px; font-size: 12px; }
    .adr-input-obs { width: 150px; padding: 4px 6px; border: 1px solid #cbd5e1; border-radius: 4px; font-size: 11px; }
    .adr-actions { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px; padding-top: 6px; }
    .adr-btn { padding: 7px 14px; border-radius: 6px; border: 1px solid #cbd5e1; background: #ffffff; color: #0f172a; font-size: 12px; font-weight: 700; cursor: pointer; }
    .adr-btn-primary { background: #0284c7; border-color: #0284c7; color: #ffffff; }
    .adr-btn-pdf { background: #0f766e; border-color: #0f766e; color: #ffffff; }
    .adr-msg-ok { padding: 8px 10px; border-radius: 6px; background: #dcfce7; border: 1px solid #86efac; color: #166534; font-size: 12px; }
    .adr-msg-err { padding: 8px 10px; border-radius: 6px; background: #fee2e2; border: 1px solid #fca5a5; color: #991b1b; font-size: 12px; }
</style>

<asp:Panel ID="pnlContenedorRenta" runat="server" Visible="false" CssClass="adr-wrap">
    <asp:HiddenField ID="hfOrigenTipo" runat="server" />
    <asp:HiddenField ID="hfOrigenId" runat="server" />
    <asp:HiddenField ID="hfServicioId" runat="server" />
    <asp:HiddenField ID="hfRuc" runat="server" />
    <asp:HiddenField ID="hfRazonSocial" runat="server" />
    <asp:HiddenField ID="hfPeriodos" runat="server" />
    <asp:HiddenField ID="hfSoloLectura" runat="server" />
    <asp:HiddenField ID="hfTabActiva" runat="server" Value="SRI" />

    <div class="adr-header">
        <div>
            <h4 class="adr-title">ANÁLISIS DOCUMENTAL DE RENTA</h4>
            <div class="adr-meta">
                <strong>Contribuyente:</strong> <asp:Label ID="lblRazonSocial" runat="server" />
                &nbsp;|&nbsp; <strong>RUC:</strong> <asp:Label ID="lblRuc" runat="server" />
                &nbsp;|&nbsp; <strong>Servicio:</strong> <asp:Label ID="lblServicio" runat="server" Text="RECLAMO DE RENTA EMPRESAS" />
                <br />
                <strong>Ejercicios fiscales:</strong> <asp:Label ID="lblPeriodos" runat="server" />
            </div>
        </div>
        <div>
            <asp:Label ID="lblEstadoCarga" runat="server" CssClass="adr-badge adr-badge-info" />
        </div>
    </div>

    <asp:Label ID="lblMensajeRenta" runat="server" Visible="false" />

    <asp:Panel ID="pnlCargaDocRenta" runat="server" CssClass="adr-upload-box">
        <div style="font-size:12px;font-weight:700;color:#075985;">Carga de Declaración de Impuesto a la Renta (Formulario 101 / 1021 - PDF máx. 10 MB)</div>
        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
            <div>
                <label style="font-size:11px;display:block;color:#475569;">Ejercicio fiscal</label>
                <asp:DropDownList ID="ddlAnioCargaRenta" runat="server" style="padding:5px 8px;border:1px solid #cbd5e1;border-radius:6px;font-size:12px;" />
            </div>
            <div style="flex:1;min-width:220px;">
                <label style="font-size:11px;display:block;color:#475569;">Archivo PDF de declaración SRI</label>
                <asp:FileUpload ID="fuDeclaracionRenta" runat="server" accept=".pdf" style="font-size:12px;" />
            </div>
            <div style="padding-top:14px;">
                <asp:CheckBox ID="chkReemplazoRenta" runat="server" Text="Sustitutiva / reemplazo autorizado" style="font-size:11.5px;" />
            </div>
            <div style="padding-top:14px;">
                <asp:Button ID="btnCargarDeclaracionRenta" runat="server" Text="Leer y guardar declaración"
                    CssClass="adr-btn adr-btn-primary" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnCargarDeclaracionRenta_Click" />
            </div>
        </div>
    </asp:Panel>

    <asp:Repeater ID="rptDocumentosRenta" runat="server" OnItemCommand="rptDocumentosRenta_ItemCommand">
        <HeaderTemplate>
            <div style="display:flex;flex-wrap:wrap;gap:8px;">
        </HeaderTemplate>
        <ItemTemplate>
            <div style="padding:6px 10px;border:1px solid #cbd5e1;border-radius:6px;background:#f8fafc;font-size:11.5px;display:flex;align-items:center;gap:8px;">
                <strong><%# Eval("AnioFiscal") %>:</strong>
                <span><%# Server.HtmlEncode(Convert.ToString(Eval("NombreArchivo"))) %></span>
                <span class='<%# Convert.ToString(Eval("EstadoValidacion")) == "VALIDO" ? "adr-badge adr-badge-ok" : "adr-badge adr-badge-warn" %>'>
                    <%# Eval("TipoDeclaracion") %> · <%# Eval("OrigenLectura") %> · <%# Eval("EstadoValidacion") %>
                </span>
                <asp:LinkButton ID="lnkVerPdf" runat="server" CommandName="VerPdf" CommandArgument='<%# Eval("Id") %>'
                    CausesValidation="false" style="color:#0284c7;font-weight:700;text-decoration:underline;">Ver PDF</asp:LinkButton>
            </div>
        </ItemTemplate>
        <FooterTemplate>
            </div>
        </FooterTemplate>
    </asp:Repeater>

    <div class="adr-tabs">
        <asp:Button ID="btnTabSri" runat="server" Text="1. DECLARACIÓN SRI (Original extraída)"
            CssClass="adr-tab-btn active" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnTabSri_Click" />
        <asp:Button ID="btnTabAnalisis" runat="server" Text="2. ANÁLISIS Y AJUSTES (Editable)"
            CssClass="adr-tab-btn" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnTabAnalisis_Click" />
    </div>

    <asp:Panel ID="pnlTabDeclaracionSri" runat="server">
        <div class="adr-sheet-wrap">
            <asp:Literal ID="litTablaDeclaracionSri" runat="server" />
        </div>
        <div style="font-size:11px;color:#64748b;margin-top:6px;">
            Esta pestaña refleja los valores originales extraídos de las declaraciones SRI cargadas y no permite edición directa. Los campos marcados en amarillo requieren revisión manual.
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlTabAnalisisAjustes" runat="server" Visible="false">
        <div class="adr-sheet-wrap">
            <asp:Literal ID="litTablaAnalisisAjustes" runat="server" />
        </div>
        <div class="adr-actions">
            <div style="font-size:11px;color:#64748b;">
                Las modificaciones se guardan con usuario, fecha y hora sin alterar los valores originales de la pestaña Declaración SRI.
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <asp:Button ID="btnGuardarAnalisisRenta" runat="server" Text="Guardar análisis y ajustes"
                    CssClass="adr-btn adr-btn-primary" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnGuardarAnalisisRenta_Click" />
            </div>
        </div>
    </asp:Panel>

    <div class="adr-actions" style="border-top:1px solid #e2e8f0;padding-top:10px;">
        <div style="font-size:11px;color:#64748b;">
            Casilleros 401 / 402 (Microempresas): pendientes de validación normativa contra Formulario 125 SRI (no incluidos en extracción F101).
        </div>
        <asp:Button ID="btnExportarPdfRenta" runat="server" Text="Exportar PDF del análisis"
            CssClass="adr-btn adr-btn-pdf" CausesValidation="false" UseSubmitBehavior="false" OnClick="btnExportarPdfRenta_Click" />
    </div>
</asp:Panel>
