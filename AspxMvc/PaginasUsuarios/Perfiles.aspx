<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Perfiles.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.Perfiles" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="../Content/perfiles-modern.css?v=20261210g" rel="stylesheet" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default" BackgroundTransparency="80" Modal="True"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" LoadingPanelID="RadAjaxLoadingPanel1">

        <div id="pfProfilesPage" class="pf-page">

            <header class="pf-hero">
                <div class="pf-hero-main">
                    <span class="pf-kicker">
                        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                            <line x1="4" y1="21" x2="4" y2="14" /><line x1="4" y1="10" x2="4" y2="3" />
                            <line x1="12" y1="21" x2="12" y2="12" /><line x1="12" y1="8" x2="12" y2="3" />
                            <line x1="20" y1="21" x2="20" y2="16" /><line x1="20" y1="12" x2="20" y2="3" />
                            <line x1="1" y1="14" x2="7" y2="14" /><line x1="9" y1="8" x2="15" y2="8" /><line x1="17" y1="16" x2="23" y2="16" />
                        </svg>
                        Configuración de sistema
                    </span>
                    <h1 class="pf-title">Administración de perfiles de usuarios</h1>
                    <p class="pf-subtitle">Administra los accesos de cada perfil desde la estructura del menú del sistema.</p>
                    <div class="pf-meta">
                        <span class="pf-chip">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                <path d="m9 12 2 2 4-4" />
                            </svg>
                            Módulo de Seguridad
                        </span>
                    </div>
                </div>
                <div class="pf-hero-side">
                    <asp:HyperLink ID="OrdenSidebarLink" runat="server" NavigateUrl="~/PaginasUsuarios/OrdenSidebar.aspx" CssClass="pf-btn pf-btn-secondary" Text="Ordenar sidebar por perfil" Visible="false" />
                </div>
            </header>

            <div class="pf-layout">

                <div class="pf-col-side">

                    <section class="pf-panel pf-panel-profile" aria-labelledby="pfProfileHeading">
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
                                <h2 id="pfProfileHeading">Tipos de usuarios</h2>
                                <p>Selecciona el perfil que deseas revisar.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body">
                            <label class="pf-field">
                                <span class="pf-field-label">Seleccione el perfil</span>
                                <span id="pfProfileField">
                                    <asp:DropDownList ID="ddlTIpoUsuario" runat="server"
                                        CssClass="pf-select"
                                        DataSourceID="SqlTipo"
                                        DataTextField="descripcion"
                                        DataValueField="idTipoUsuario"
                                        AutoPostBack="True"
                                        OnSelectedIndexChanged="ddlTIpoUsuario_SelectedIndexChanged">
                                    </asp:DropDownList>
                                </span>
                            </label>

                            <p class="pf-help">Al cambiar de perfil se cargan sus permisos actuales en el árbol de permisos.</p>

                            <asp:SqlDataSource ID="SqlTipo" runat="server"
                                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                SelectCommand="SELECT [descripcion], [idTipoUsuario] FROM [USUARIOTIPO] where estado = 'true'"></asp:SqlDataSource>
                        </div>
                    </section>

                    <section class="pf-panel pf-panel-guide" aria-labelledby="pfGuideHeading">
                        <div class="pf-panel-head">
                            <span class="pf-panel-icon pf-panel-icon--teal" aria-hidden="true">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                    <circle cx="12" cy="12" r="10" />
                                    <path d="M12 16v-4" />
                                    <path d="M12 8h.01" />
                                </svg>
                            </span>
                            <div>
                                <h2 id="pfGuideHeading">Guía rápida</h2>
                                <p>Cómo leer y usar el árbol de permisos.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body">
                            <p class="pf-guide-copy">Los módulos agrupan las opciones del sistema. Marca una casilla para asignar el permiso al perfil seleccionado.</p>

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

                            <div class="pf-guide-foot">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                    <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                    <path d="m9 12 2 2 4-4" />
                                </svg>
                                <span>Los cambios se guardan con <strong>Guardar cambios</strong>. Si cambias de perfil sin guardar, se descartan.</span>
                            </div>
                        </div>
                    </section>

                </div>

                <section class="pf-panel pf-panel-perms" aria-labelledby="pfPermsHeading">
                    <div class="pf-panel-head">
                        <span class="pf-panel-icon pf-panel-icon--teal" aria-hidden="true">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                <path d="m9 12 2 2 4-4" />
                            </svg>
                        </span>
                        <div>
                            <h2 id="pfPermsHeading">Permisos del perfil</h2>
                            <p>Revisa y ajusta las opciones disponibles para este perfil.</p>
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
                        <span class="pf-tree-count" id="pfTreeCount" aria-live="polite">88 opciones</span>
                    </div>

                    <div class="pf-tree-scroll" id="pfTreeHost">
                        <asp:TreeView ID="TreeView1" runat="server" ShowCheckBoxes="All" ImageSet="Arrows" CssClass="pf-tree">
                            <ParentNodeStyle Font-Bold="True" ForeColor="#4B6D80" />
                            <HoverNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                            <SelectedNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                            <NodeStyle Font-Names="Inter, Segoe UI, sans-serif" Font-Size="9pt" ForeColor="#1e293b" HorizontalPadding="5px" NodeSpacing="5px" VerticalPadding="2px" />
                        </asp:TreeView>
                    </div>

                    <div class="pf-panel-footer">
                        <span class="pf-footer-hint">Los cambios sin guardar se pierden al cambiar de perfil.</span>
                        <asp:Button ID="grabar" runat="server" Text="Guardar cambios"
                            CssClass="pf-btn pf-btn-save"
                            OnClick="grabar_Click" />
                    </div>
                </section>

            </div>
        </div>

    </telerik:RadAjaxPanel>

    <script src="../Scripts/perfiles-modern.js?v=20261210f"></script>

</asp:Content>
