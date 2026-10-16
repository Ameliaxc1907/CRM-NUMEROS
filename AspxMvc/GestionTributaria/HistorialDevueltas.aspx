<%@ Page Title="HISTORIAL DEVUELTAS" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="HistorialDevueltas.aspx.cs" Inherits="AspxMvc.GestionTributaria.HistorialDevueltas" %>
<asp:Content ID="Head" ContentPlaceHolderID="head" runat="server">
    <style>
        .hist-page { padding: 20px; color: #263d53; }
        .hist-card { background: #fff; border: 1px solid #dbe5ef; border-radius: 14px; padding: 22px; margin-bottom: 18px; box-shadow: 0 4px 16px rgba(18,57,91,.04); }
        .hist-card h1 { color: #12395b; margin: 0 0 12px; }
        .hist-card h2 { color: #12395b; font-size: 18px; margin: 0; }
        .hist-card p { line-height: 1.6; }
        .hist-filters { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 14px; margin-top: 20px; }
        .hist-filters label { display: block; font-weight: 600; margin-bottom: 7px; font-size: 12px; }
        html body .hist-page .hist-filters input:not([type=submit]), html body .hist-page .hist-filters select { height: 42px !important; box-sizing: border-box; padding: 8px 12px !important; border: 1px solid #cbd5e1 !important; border-radius: 8px !important; background: #fff !important; color: #263d53 !important; min-width: 150px; max-width: none; }
        .hist-search { flex: 1 1 270px; max-width: 390px; }
        .hist-search input { width: 100%; }
        .hist-filter-actions, .hist-exports, .hist-page-actions { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
        html body .hist-page .hist-btn { display: inline-flex; align-items: center; justify-content: center; box-sizing: border-box; height: 42px !important; padding: 0 16px !important; margin: 0 !important; border: 1px solid #cbd5e1 !important; border-radius: 8px !important; background: #fff !important; color: #12395b !important; font-size: 13px !important; font-weight: 600; text-decoration: none !important; cursor: pointer; box-shadow: none !important; min-width: 0 !important; }
        html body .hist-page .hist-primary { background: #175caa !important; border-color: #175caa !important; color: #fff !important; }
        html body .hist-page .hist-excel { background: #ecfdf3 !important; border-color: #b3ddc4 !important; color: #166534 !important; }
        html body .hist-page .hist-pdf { background: #fff1f2 !important; border-color: #f1c6cc !important; color: #a5263c !important; }
        html body .hist-page .hist-btn:hover { filter: brightness(.96); }
        html body .hist-page .hist-btn:focus-visible { outline: 3px solid #6fb9ff; outline-offset: 2px; }
        html body .hist-page .hist-btn[disabled], html body .hist-page .hist-btn.aspNetDisabled { opacity: .4; cursor: default; filter: none; }
        .hist-results-heading { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 16px; margin-bottom: 12px; }
        .hist-status { display: block; margin: 8px 0 0; font-size: 13px; color: #526b82; }
        .hist-export-note { margin: 0 0 16px; color: #526b82; font-size: 12px; }
        .hist-table { overflow-x: auto; border: 1px solid #dbe5ef; border-radius: 10px; }
        html body .hist-page .hist-grid { border: 0 !important; border-radius: 0 !important; overflow: visible !important; }
        html body .hist-page .hist-grid .rgMasterTable { min-width: 1640px; width: 100% !important; table-layout: fixed; border-collapse: collapse !important; }
        html body .hist-page .hist-grid .rgMasterTable th { padding: 14px 12px !important; background: #edf4fb !important; color: #234560 !important; border: 0 !important; border-bottom: 1px solid #cbdcea !important; font-size: 11px !important; line-height: 1.5; text-align: left; }
        html body .hist-page .hist-grid .rgMasterTable td { padding: 14px 12px !important; border: 0 !important; border-bottom: 1px solid #e7edf4 !important; font-size: 12px !important; line-height: 1.65; vertical-align: top; white-space: normal; overflow-wrap: anywhere; color: #263d53 !important; }
        html body .hist-page .hist-grid .rgAltRow td { background: #f8fbfd !important; }
        html body .hist-page .hist-grid .rgRow:hover td, html body .hist-page .hist-grid .rgAltRow:hover td { background: #edf6ff !important; }
        html body .hist-page .hist-grid td.hist-message { white-space: pre-wrap; }
        html body .hist-page .hist-grid td.hist-return { color: #167347 !important; font-weight: 700; }
        html body .hist-page .hist-grid td.hist-devolution { color: #a65a08 !important; font-weight: 700; }
        .hist-pager { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: center; gap: 14px; margin-top: 18px; padding-top: 16px; border-top: 1px solid #e7edf4; font-size: 13px; color: #526b82; }
        .hist-page-number { padding: 0 8px; font-weight: 600; color: #12395b; }
        @media (max-width: 760px) { .hist-page { padding: 10px; } .hist-card { padding: 16px; } .hist-search { max-width: none; } .hist-filters > div { flex: 1 1 180px; } .hist-filters input:not([type=submit]), .hist-filters select { width: 100%; } .hist-page-actions { justify-content: center; width: 100%; } .hist-pager { justify-content: center; } }
    </style>
</asp:Content>
<asp:Content ID="Body" ContentPlaceHolderID="MainContent" runat="server">
    <div class="hist-page">
        <section class="hist-card">
            <h1>HISTORIAL DEVUELTAS</h1>
            <p>Consulte cada devolución y retorno con su motivo o gestión realizada, área de origen, destino, autor y fecha y hora.</p>
            <asp:Label ID="Alcance" runat="server" CssClass="hist-status" />
            <div class="hist-filters" data-filtros-auto="1">
                <div><asp:Label runat="server" AssociatedControlID="Orden" Text="Orden (número de venta)" /><asp:TextBox ID="Orden" runat="server" TextMode="Number" min="1" /></div>
                <div class="hist-search"><asp:Label runat="server" AssociatedControlID="Busqueda" Text="Venta, proceso, cliente o servicio" /><asp:TextBox ID="Busqueda" runat="server" MaxLength="200" /></div>
                <div><asp:Label runat="server" AssociatedControlID="Movimiento" Text="Movimiento" /><asp:DropDownList ID="Movimiento" runat="server"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="DEVOLUCION">Devolución</asp:ListItem><asp:ListItem Value="RETORNO">Retorno</asp:ListItem><asp:ListItem Value="OBSERVACION">Observación</asp:ListItem></asp:DropDownList></div>
                <div><asp:Label runat="server" AssociatedControlID="Desde" Text="Desde" /><asp:TextBox ID="Desde" runat="server" TextMode="Date" /></div>
                <div><asp:Label runat="server" AssociatedControlID="Hasta" Text="Hasta" /><asp:TextBox ID="Hasta" runat="server" TextMode="Date" /></div>
                <div class="hist-filter-actions">
                    <asp:Button ID="Consultar" runat="server" Text="Consultar" CssClass="hist-btn hist-primary" OnClick="Consultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
                    <asp:Button ID="Limpiar" runat="server" Text="Limpiar" CssClass="hist-btn" OnClick="Limpiar_Click" />
                </div>
            </div>
        </section>
        <section class="hist-card">
            <div class="hist-results-heading">
                <div><h2>Movimientos registrados</h2><asp:Label ID="Mensaje" runat="server" CssClass="hist-status" role="status" /></div>
                <div class="hist-exports">
                    <asp:Button ID="ExportarPdf" runat="server" Text="Exportar PDF" CssClass="hist-btn hist-pdf" CommandArgument="PDF" OnClick="Exportar_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) window.AppGlobalLoader.hide(); }, 1500);" />
                    <asp:Button ID="ExportarExcel" runat="server" Text="Exportar Excel" CssClass="hist-btn hist-excel" CommandArgument="EXCEL" OnClick="Exportar_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) window.AppGlobalLoader.hide(); }, 1500);" />
                </div>
            </div>
            <p class="hist-export-note">Las exportaciones incluyen todos los resultados de los filtros seleccionados.</p>
            <div class="hist-table">
            <telerik:RadGrid ID="Historial" runat="server" CssClass="hist-grid" RenderMode="Lightweight" AutoGenerateColumns="false" AllowPaging="true" AllowCustomPaging="true" PageSize="50" OnNeedDataSource="Historial_NeedDataSource" OnItemDataBound="Historial_ItemDataBound">
                <ExportSettings ExportOnlyData="true" IgnorePaging="false" OpenInNewWindow="false" FileName="HistorialDevueltas">
                    <Pdf PageWidth="420mm" PageHeight="297mm" PageTopMargin="8mm" PageBottomMargin="8mm" PageLeftMargin="8mm" PageRightMargin="8mm" DefaultFontFamily="Arial" ForceTextWrap="false" PageTitle="HISTORIAL DEVUELTAS" />
                </ExportSettings>
                <MasterTableView NoMasterRecordsText="No hay devoluciones ni retornos para los filtros seleccionados.">
                    <Columns>
                        <telerik:GridBoundColumn DataField="Fecha" HeaderText="Fecha y hora" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" HtmlEncode="true"><HeaderStyle Width="9%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="VentaId" HeaderText="Venta" HtmlEncode="true"><HeaderStyle Width="4%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Proceso" HeaderText="Proceso" HtmlEncode="true"><HeaderStyle Width="5%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" HtmlEncode="true"><HeaderStyle Width="12%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" HtmlEncode="true"><HeaderStyle Width="10%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Movimiento" UniqueName="Movimiento" HeaderText="Movimiento" HtmlEncode="true"><HeaderStyle Width="7%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AreaOrigen" HeaderText="Desde" HtmlEncode="true"><HeaderStyle Width="7%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AreaDestino" HeaderText="Hacia" HtmlEncode="true"><HeaderStyle Width="7%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="UsuarioNombre" HeaderText="Realizado por" HtmlEncode="true"><HeaderStyle Width="9%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="PerfilNombre" HeaderText="Perfil" HtmlEncode="true"><HeaderStyle Width="9%" /></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Motivo" HeaderText="Motivo / gestión realizada" HtmlEncode="true"><HeaderStyle Width="21%" /><ItemStyle CssClass="hist-message" /></telerik:GridBoundColumn>
                        <telerik:GridTemplateColumn HeaderText="Ver" Exportable="false"><ItemTemplate><a href="#" class="crm-history-link" data-crm-historial='<%# Eval("VentaId") %>'>Historial</a></ItemTemplate></telerik:GridTemplateColumn>
                    </Columns>
                </MasterTableView>
                <PagerStyle Visible="false" />
            </telerik:RadGrid>
            </div>
            <nav class="hist-pager" aria-label="Paginación del historial">
                <asp:Label ID="ResumenRegistros" runat="server" aria-live="polite" />
                <div class="hist-page-actions">
                    <asp:LinkButton ID="Primera" runat="server" Text="&#171; Primera" CssClass="hist-btn" CommandArgument="primera" OnCommand="CambiarPagina" />
                    <asp:LinkButton ID="Anterior" runat="server" Text="&#8249; Anterior" CssClass="hist-btn" CommandArgument="anterior" OnCommand="CambiarPagina" />
                    <asp:Label ID="ResumenPagina" runat="server" CssClass="hist-page-number" aria-live="polite" />
                    <asp:LinkButton ID="Siguiente" runat="server" Text="Siguiente &#8250;" CssClass="hist-btn" CommandArgument="siguiente" OnCommand="CambiarPagina" />
                    <asp:LinkButton ID="Ultima" runat="server" Text="Última &#187;" CssClass="hist-btn" CommandArgument="ultima" OnCommand="CambiarPagina" />
                </div>
            </nav>
        </section>
    </div>
</asp:Content>
