<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="permisosUsuarios.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.permisosUsuarios" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
          <style>
            .header-minimalist {
                background-color: #ffffff;
                padding: 20px 10px;
                border-radius: 12px;
                border: 1px solid #e2e8f0; /* Un borde gris muy suave */
                box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); /* Sombra casi imperceptible */
                width: 100%;
                max-width: 1200px;
                display: flex;
                justify-content: center;
                align-items: center;
                box-sizing: border-box;
                margin-bottom: 30px;
                margin: 0 auto;
            }

            .header-content {
                text-align: center;
            }

            .header-subtitle {
                display: block;
                color: #64748b; /* Gris azulado suave */
                font-size: 0.85rem;
                font-weight: 600;
                text-transform: uppercase;
                letter-spacing: 0.1em;
                margin-bottom: 4px;
            }

            .main-title {
                color: #0f172a; /* Azul muy oscuro, casi negro */
                font-family: 'Inter', 'Segoe UI', sans-serif;
                font-weight: 800;
                font-size: 2.2rem;
                margin: 0;
                letter-spacing: -0.02em;
            }

            .status-badge {
                display: inline-block;
                margin-top: 15px;
                padding: 4px 12px;
                background-color: #f1f5f9;
                color: #475569;
                border-radius: 9999px;
                font-size: 0.75rem;
                font-weight: 500;
                border: 1px solid #e2e8f0;
            }
        </style>
        <style>
            .main-container-modern {
                width: 100%;
                max-width: 1200px;
                margin: 0 auto;
                padding: 20px;
                background: #ffffff;
                border-radius: 12px;
                box-shadow: 0 5px 15px rgba(0,0,0,0.05);
            }

            .row-grid {
                display: grid;
                grid-template-columns: 1fr 350px; /* Columna principal y lateral fija */
                gap: 30px;
                margin-bottom: 20px;
            }

            .row-flex {
                display: flex;
                margin-bottom: 20px;
            }

            .form-group {
                margin-bottom: 15px;
            }

            .label-modern {
                display: block;
                font-weight: 600;
                color: #475569;
                font-size: 0.85rem;
                margin-bottom: 5px;
            }

            .input-modern {
                border: 1px solid #e2e8f0;
                border-radius: 6px;
                padding: 8px;
                color: #1e293b;
            }

            .section-divider {
                border-bottom: 1px solid #f1f5f9;
                margin: 25px 0;
                position: relative;
            }

                .section-divider span {
                    background: #fff;
                    padding-right: 15px;
                    color: #64748b;
                    font-weight: 700;
                    text-transform: uppercase;
                    font-size: 0.8rem;
                }

            .btn-modern-action {
                background: #f1f5f9;
                padding: 10px 20px;
                border-radius: 8px;
                text-decoration: none;
                color: #475569;
                font-weight: 600;
                display: inline-block;
                transition: 0.3s;
            }

                .btn-modern-action:hover {
                    background: #e2e8f0;
                }

            .text-help {
                font-size: 0.75rem;
                color: #94a3b8;
                font-style: italic;
            }

            /* Ajuste para pantallas pequeñas */
            @media (max-width: 900px) {
                .row-grid {
                    grid-template-columns: 1fr;
                }
            }
        </style>
        <style>
            .main-card-service {
                background: #fff;
                border-radius: 15px;
                box-shadow: 0 10px 25px rgba(0,0,0,0.05);
                border: 1px solid #edf2f7;
                overflow: hidden;
                margin-top: 25px;
            }

            .section-header-modern {
                background-color: #4B6D80;
                padding: 12px;
                text-align: center;
            }

                .section-header-modern h3 {
                    color: white !important;
                    margin: 0;
                    font-size: 1.1rem;
                    letter-spacing: 1px;
                }

            .service-grid-layout {
                display: grid;
                grid-template-columns: 1fr 1fr;
                gap: 25px;
                padding: 25px;
            }

            .label-modern {
                display: block;
                font-size: 0.8rem;
                font-weight: 700;
                color: #4a5568;
                margin-bottom: 6px;
                text-transform: uppercase;
            }

            .input-modern-full {
                width: 100%;
                padding: 8px 12px;
                border: 1px solid #e2e8f0;
                border-radius: 6px;
                outline: none;
            }

            .price-summary-card {
                background: #f8fafc;
                padding: 15px;
                border-radius: 10px;
                margin-top: 20px;
                border-left: 4px solid #4B6D80;
            }

            .price-row {
                display: flex;
                justify-content: space-between;
                align-items: center;
                margin-bottom: 8px;
            }

            .total-row {
                border-top: 2px solid #e2e8f0;
                margin-top: 10px;
                padding-top: 10px;
            }

            .total-amount {
                font-size: 1.4rem;
                font-weight: 800;
                color: #1a202c;
            }

            .requirements-panel {
                background: antiquewhite;
                border-radius: 8px;
                margin-top: 15px;
                padding: 10px;
            }

            .req-title {
                text-align: center;
                font-weight: bold;
                background: #17a2b8;
                color: white;
                border-radius: 4px;
                margin-bottom: 10px;
                padding: 5px;
            }

            .flex-row-wrap {
                display: flex;
                flex-wrap: wrap;
                gap: 8px;
                align-items: center;
            }

            .input-modern-small {
                width: 60px;
                border-radius: 4px;
                border: 1px solid #ccc;
                padding: 4px;
            }

            .input-modern-mid {
                border-radius: 4px;
                border: 1px solid #ccc;
                padding: 4px;
            }

            .input-price {
                width: 100px;
                text-align: right;
                border-radius: 6px;
                border: 1px solid #cbd5e0;
                padding: 5px;
            }

            .textarea-style {
                font-family: sans-serif;
                resize: vertical;
            }

            @media (max-width: 850px) {
                .service-grid-layout {
                    grid-template-columns: 1fr;
                }
            }
        </style>
        <style>
            .summary-container-modern {
                margin-top: 30px;
                padding: 20px;
                background: #fdfdfd;
                border-radius: 15px;
            }

            .section-divider-center {
                text-align: center;
                border-bottom: 2px solid #eef2f7;
                line-height: 0.1em;
                margin: 20px 0 30px;
            }

                .section-divider-center span {
                    background: #fdfdfd;
                    padding: 0 20px;
                    color: #4B6D80;
                    font-weight: bold;
                    text-transform: uppercase;
                    letter-spacing: 1.5px;
                }

            .grids-layout {
                display: flex;
                flex-direction: column;
                gap: 20px;
                align-items: center;
            }

            .grid-box {
                width: 100%;
                max-width: 1000px;
                overflow-x: auto;
            }

            .modern-radgrid {
                border: none !important;
                box-shadow: 0 4px 12px rgba(0,0,0,0.05);
                border-radius: 8px;
            }

            /* Estilos de Botones */
            .actions-footer {
                display: flex;
                justify-content: center;
                gap: 15px;
                margin-top: 40px;
                padding: 20px;
                border-top: 1px solid #eee;
            }

            .btn-modern {
                padding: 10px 25px;
                border: none;
                border-radius: 6px;
                font-weight: 600;
                cursor: pointer;
                transition: all 0.3s ease;
            }

            .btn-primary {
                background: #4B6D80;
                color: white;
            }

            .btn-wait {
                background: #cbd5e0;
                color: #2d3748;
            }

            .btn-flow {
                background: #e8f2ff;
                color: #1e527a;
            }

            .btn-update {
                background: #3182ce;
                color: white;
            }

            .btn-cancel {
                background: #e53e3e;
                color: white;
            }

            .btn-modern:hover {
                transform: translateY(-2px);
                box-shadow: 0 4px 8px rgba(0,0,0,0.15);
                filter: brightness(1.1);
            }

            .grid-select {
                padding: 4px;
                border-radius: 4px;
                font-size: 11px;
            }
        </style>
        <style>
            .window-content-wrapper {
                padding: 20px;
                background-color: #ffffff;
            }

            .modal-footer-actions {
                margin-top: 20px;
                text-align: center;
                padding: 15px;
                border-top: 1px solid #eee;
            }

            .grid-textarea-light {
                width: 100%;
                min-width: 200px;
                border: 1px solid #dcdfe6;
                border-radius: 4px;
                padding: 5px;
                font-family: inherit;
                font-size: 12px;
                resize: vertical;
            }

            .checkbox-wrapper {
                text-align: center;
                transform: scale(1.2);
            }

            .select-link {
                color: #3182ce !important;
                font-weight: bold;
                text-decoration: none;
            }

                .select-link:hover {
                    text-decoration: underline;
                }

            .id-label-hidden {
                display: none;
            }
        </style>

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

        <br />
       <div class="main-container-modern">
    <header class="header-minimalist">
        <div class="header-content">
            <span class="header-subtitle">Seguridad y Accesos</span>
            <h2 class="main-title">PERFILES USUARIOS</h2>
            <div class="status-badge">Asignación Individual</div>
        </div>
    </header>

    <div class="row-grid">
        <div class="main-card-service" style="margin-top: 0;">
            <div class="section-header-modern">
                <h3>USUARIOS</h3>
            </div>
            <div style="padding: 25px;">
                <div class="form-group">
                    <label class="label-modern">Buscar usuario:</label>
                    <telerik:RadAutoCompleteBox ID="RadAutoCompleteBox1" runat="server" 
                        Culture="es-ES" DataSourceID="SqlDataSource1" 
                        DataTextField="user_nombre" DataValueField="user_numero" 
                        Width="100%" OnEntryAdded="RadAutoCompleteBox1_EntryAdded" 
                        OnEntryRemoved="RadAutoCompleteBox1_EntryRemoved"
                        CssClass="input-modern">
                    </telerik:RadAutoCompleteBox>
                    
                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" 
                        ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" 
                        SelectCommand="SELECT [user_numero], [user_nombre] FROM [gc_usuarios] WHERE ([user_estado] = @user_estado) ORDER BY [user_nombre]" 
                        ProviderName="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString.ProviderName %>">
                        <SelectParameters>
                            <asp:Parameter DefaultValue="A" Name="user_estado" Type="String" />
                        </SelectParameters>
                    </asp:SqlDataSource>
                </div>

                <div class="section-divider"><span>Seleccionados</span></div>

                <div class="form-group">
                    <asp:ListBox ID="ListBox1" runat="server" AutoPostBack="True" 
                        CssClass="input-modern-full" style="min-height: 150px; border: 1px solid #e2e8f0;"
                        OnSelectedIndexChanged="ListBox1_SelectedIndexChanged">
                    </asp:ListBox>
                </div>
                <p class="text-help">Haga clic en un usuario de la lista para gestionar sus permisos específicos.</p>
            </div>
        </div>

        <div class="main-card-service" style="margin-top: 0;">
            <div class="section-header-modern">
                <h3>PERMISOS DE USUARIO</h3>
            </div>
            <div style="padding: 20px;">
                <div class="requirements-panel">
                    <div class="req-title">Acceso a Módulos</div>
                    <asp:TreeView ID="TreeView1" runat="server" Height="100%" ShowCheckBoxes="All" onclick="onTreeViewCheck(event)" 
                        Width="100%" OnSelectedNodeChanged="TreeView1_SelectedNodeChanged" 
                        NodeIndent="15" ShowExpandCollapse="False">
                        <ParentNodeStyle Font-Bold="True" ForeColor="#4B6D80" />
                        <HoverNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                        <SelectedNodeStyle Font-Underline="True" ForeColor="#3182ce" />
                        <NodeStyle Font-Names="Inter, Segoe UI, sans-serif" Font-Size="9pt" 
                            ForeColor="#1e293b" VerticalPadding="4px" />
                    </asp:TreeView>
                </div>

                <div class="actions-footer">
                    <asp:Button ID="grabar" runat="server" Text="💾 Guardar Permisos" 
                        CssClass="btn-modern btn-primary" 
                        OnClick="grabar_Click" />
                </div>
            </div>
        </div>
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
</asp:Content>
