<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="permisosUsuarios.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.permisosUsuarios" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/perfiles-modern.css?v=20261210g" rel="stylesheet" />
    <link href="../Content/usuarios-modern.css?v=20261210d" rel="stylesheet" />
    <script type="text/javascript">
        function onTreeViewCheck(evt) {
            evt = evt || window.event;
            var target = evt.target || evt.srcElement;
            if (target && target.tagName && target.tagName.toUpperCase() === "INPUT" && target.type === "checkbox") {
                var isChecked = target.checked;
                var parentTable = target.closest ? target.closest("table") : null;
                if (!parentTable) {
                    var p = target.parentNode;
                    while (p && p.tagName && p.tagName.toUpperCase() !== "TABLE") { p = p.parentNode; }
                    parentTable = p;
                }
                if (parentTable && parentTable.nextSibling) {
                    var sib = parentTable.nextSibling;
                    while (sib && sib.nodeType !== 1) { sib = sib.nextSibling; }
                    if (sib && sib.tagName && sib.tagName.toUpperCase() === "DIV") {
                        var childBoxes = sib.getElementsByTagName("input");
                        for (var i = 0; i < childBoxes.length; i++) {
                            if (childBoxes[i].type === "checkbox") {
                                childBoxes[i].checked = isChecked;
                            }
                        }
                    }
                }
            }
        }
    </script>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default" BackgroundTransparency="80" Modal="True"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" LoadingPanelID="RadAjaxLoadingPanel1">

        <div id="pfProfilesPage" class="pf-page pf-permisos">
            <header class="pf-hero">
                <div class="pf-hero-main">
                    <span class="pf-kicker">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                            <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                            <path d="m9 12 2 2 4-4" />
                        </svg>
                        Seguridad y Accesos
                    </span>
                    <h1 class="pf-title">Permisos de usuarios</h1>
                    <p class="pf-subtitle">Selecciona un usuario y define los módulos y opciones a los que puede acceder.</p>
                    <div class="pf-meta">
                        <span class="pf-chip">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                <path d="m9 12 2 2 4-4" />
                            </svg>
                            Seguridad y Accesos
                        </span>
                        <span class="pf-chip">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
                                <circle cx="9" cy="7" r="4" />
                                <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
                                <path d="M16 3.13a4 4 0 0 1 0 7.75" />
                            </svg>
                            Asignación Individual
                        </span>
                    </div>
                </div>
            </header>

            <div class="pf-layout">
                <div class="pf-col-side">
                    <section class="pf-panel" aria-labelledby="usuUsersHeading">
                        <div class="pf-panel-head">
                            <span class="pf-panel-icon" aria-hidden="true">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                    <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
                                    <circle cx="9" cy="7" r="4" />
                                    <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
                                    <path d="M16 3.13a4 4 0 0 1 0 7.75" />
                                </svg>
                            </span>
                            <div>
                                <h2 id="usuUsersHeading">Usuarios</h2>
                                <p>Busca un usuario y selecciónalo para gestionar sus permisos.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body">
                            <div class="pf-field">
                                <span class="pf-field-label">Buscar usuario</span>
                                <telerik:RadAutoCompleteBox ID="RadAutoCompleteBox1" runat="server"
                                    Culture="es-ES" DataSourceID="SqlDataSource1"
                                    DataTextField="user_nombre" DataValueField="user_numero"
                                    Width="100%" OnEntryAdded="RadAutoCompleteBox1_EntryAdded"
                                    OnEntryRemoved="RadAutoCompleteBox1_EntryRemoved"
                                    CssClass="usu-autocomplete-control">
                                </telerik:RadAutoCompleteBox>
                                <p class="pf-help">Escribe un nombre y elige una coincidencia.</p>

                                <asp:SqlDataSource ID="SqlDataSource1" runat="server"
                                    ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                    SelectCommand="SELECT [user_numero], [user_nombre] FROM [gc_usuarios] WHERE ([user_estado] = @user_estado) ORDER BY [user_nombre]"
                                    ProviderName="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString.ProviderName %>">
                                    <SelectParameters>
                                        <asp:Parameter DefaultValue="A" Name="user_estado" Type="String" />
                                    </SelectParameters>
                                </asp:SqlDataSource>
                            </div>

                            <div class="usu-list-head">
                                <span class="usu-list-title">
                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                        <path d="M8 6h13" /><path d="M8 12h13" /><path d="M8 18h13" />
                                        <path d="M3 6h.01" /><path d="M3 12h.01" /><path d="M3 18h.01" />
                                    </svg>
                                    Usuarios disponibles
                                </span>
                                <span class="usu-list-count">Activos</span>
                            </div>

                            <div class="pf-field">
                                <asp:ListBox ID="ListBox1" runat="server" AutoPostBack="True"
                                    CssClass="usu-user-list"
                                    OnSelectedIndexChanged="ListBox1_SelectedIndexChanged">
                                </asp:ListBox>
                                <p class="usu-selected-hint">Haz clic en un usuario de la lista para cargar sus permisos.</p>
                            </div>

                            <div class="usu-side-note">
                                <div class="pf-legend-list" role="list" aria-label="Estados de los permisos">
                                    <span class="pf-legend-item" role="listitem">
                                        <span class="pf-legend-box pf-legend-box--on" aria-hidden="true"></span>
                                        Asignado
                                    </span>
                                    <span class="pf-legend-item" role="listitem">
                                        <span class="pf-legend-box" aria-hidden="true"></span>
                                        No asignado
                                    </span>
                                </div>
                                <p class="usu-selected-hint">Los cambios se guardan con Guardar permisos. Si cambias de usuario sin guardar, se descartan.</p>
                            </div>
                        </div>
                    </section>

                </div>

                <section class="pf-panel pf-panel-perms" aria-labelledby="usuPermsHeading">
                    <div class="pf-panel-head">
                        <span class="pf-panel-icon pf-panel-icon--teal" aria-hidden="true">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                <path d="m9 12 2 2 4-4" />
                            </svg>
                        </span>
                        <div>
                            <h2 id="usuPermsHeading">Permisos del usuario</h2>
                            <p>Revisa y ajusta los accesos del usuario seleccionado.</p>
                        </div>
                    </div>

                    <div class="pf-tree-toolbar">
                        <span class="pf-tree-title">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                <path d="M21 12h-8" /><path d="M21 6H8" /><path d="M21 18h-8" />
                                <path d="M3 6v4c0 1.1.9 2 2 2h3" /><path d="M3 10v6c0 1.1.9 2 2 2h3" />
                            </svg>
                            Estructura de menú
                        </span>
                        <span class="pf-tree-count" id="pfTreeCount" aria-live="polite">0 de 88 asignados</span>
                    </div>

                    <div class="pf-tree-scroll" id="pfTreeHost">
                        <asp:TreeView ID="TreeView1" runat="server" ShowCheckBoxes="All" onclick="onTreeViewCheck(event)"
                            OnSelectedNodeChanged="TreeView1_SelectedNodeChanged"
                            NodeIndent="15" ShowExpandCollapse="False" CssClass="pf-tree">
                            <ParentNodeStyle Font-Bold="True" ForeColor="#4B6D80" />
                            <HoverNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                            <SelectedNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                            <NodeStyle Font-Names="Inter, Segoe UI, sans-serif" Font-Size="9pt"
                                ForeColor="#1e293b" VerticalPadding="4px" />
                        </asp:TreeView>
                    </div>

                    <div class="pf-panel-footer">
                        <span class="pf-footer-hint">Los cambios sin guardar se pierden al cambiar de usuario.</span>
                        <asp:Button ID="grabar" runat="server" Text="Guardar permisos"
                            CssClass="pf-btn pf-btn-save"
                            OnClick="grabar_Click" />
                    </div>
                </section>
            </div>
        </div>

    </telerik:RadAjaxPanel>
    <script type="text/javascript">
        function onTreeViewCheck(evt) {
            evt = evt || window.event;
            var target = evt.target || evt.srcElement;
            if (target && target.tagName && target.tagName.toUpperCase() === "INPUT" && target.type === "checkbox") {
                var isChecked = target.checked;
                var parentTable = target.closest ? target.closest("table") : null;
                if (!parentTable) {
                    var p = target.parentNode;
                    while (p && p.tagName && p.tagName.toUpperCase() !== "TABLE") { p = p.parentNode; }
                    parentTable = p;
                }
                if (parentTable && parentTable.nextSibling) {
                    var sib = parentTable.nextSibling;
                    while (sib && sib.nodeType !== 1) { sib = sib.nextSibling; }
                    if (sib && sib.tagName && sib.tagName.toUpperCase() === "DIV") {
                        var childBoxes = sib.getElementsByTagName("input");
                        for (var i = 0; i < childBoxes.length; i++) {
                            if (childBoxes[i].type === "checkbox") {
                                childBoxes[i].checked = isChecked;
                            }
                        }
                    }
                }
            }
        }
    </script>
    <script src="../Scripts/perfiles-modern.js?v=20261210f"></script>
    <script src="../Scripts/usuarios-modern.js?v=20261210c"></script>
</asp:Content>
