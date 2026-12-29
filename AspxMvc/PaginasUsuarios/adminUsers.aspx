<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="adminUsers.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.adminUsers" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <link href="../Content/perfiles-modern.css?v=20261210g" rel="stylesheet" />
    <link href="../Content/usuarios-modern.css?v=20261210d" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <script type="text/javascript">
                function validaTamanioPassword() {
                    // Buscamos el control de forma dinámica
                    var txtPass = document.getElementById('<%= txtPass.ClientID %>');
                    if (txtPass && txtPass.value.length > 0 && txtPass.value.length < 8) {
                        alert('La clave debe tener mínimo 8 caracteres');
                        txtPass.value = "";
                        txtPass.focus();
                    }
                }

                // Esto asegura que el script funcione incluso después de un Postback de UpdatePanel
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                prm.add_endRequest(function () {
                    ['<%= btnConfirmarCargaClientes.ClientID %>', '<%= btnConfirmarReconstruccion2027.ClientID %>'].forEach(function (cid) {
                        var btn = document.getElementById(cid);
                        if (btn && btn.dataset) {
                            btn.dataset.enEnvio = '';
                            btn.dataset.swalOk = '';
                            if (btn.dataset.textoOriginal) btn.value = btn.dataset.textoOriginal;
                            btn.disabled = false;
                        }
                    });
                });

                function confirmarReconstruccion2027Swal(btn) {
                    if (!btn) return false;
                    if (btn.dataset && btn.dataset.enEnvio === '1') return false;
                    if (btn.dataset && btn.dataset.swalOk === '1') {
                        btn.dataset.swalOk = '';
                        btn.dataset.enEnvio = '1';
                        if (!btn.dataset.textoOriginal) btn.dataset.textoOriginal = btn.value;
                        setTimeout(function () {
                            btn.value = 'Ejecutando reconstrucción 2027...';
                            btn.disabled = true;
                        }, 0);
                        return true;
                    }
                    var hfTok = document.getElementById('<%= hfTokenReconstruccion2027.ClientID %>');
                    var hfRes = document.getElementById('<%= hfResumenReconstruccion2027.ClientID %>');
                    if (!hfTok || !hfTok.value) {
                        if (typeof Swal !== 'undefined') {
                            Swal.fire({
                                icon: 'warning',
                                title: 'Simulación requerida',
                                text: 'Primero cargue BASE CLIENTES 2026.xlsm y ejecute "1. Validar y previsualizar".',
                                confirmButtonText: 'Entendido'
                            });
                        }
                        return false;
                    }
                    var detalle = (hfRes && hfRes.value) ? hfRes.value : 'Se ejecutará la reconstrucción selectiva 2027 en ensayo.';
                    if (typeof Swal !== 'undefined') {
                        Swal.fire({
                            icon: 'question',
                            title: 'Confirmar reconstrucción selectiva 2027',
                            text: detalle + ' No se tocarán servicios protegidos (60/61/68/69), sec 4392, GTPAGOSERVICIOS ni la base original. ¿Desea continuar?',
                            showCancelButton: true,
                            confirmButtonText: 'Sí, ejecutar reconstrucción 2027',
                            cancelButtonText: 'Cancelar',
                            reverseButtons: true
                        }).then(function (result) {
                            if (result.isConfirmed) {
                                if (btn.dataset && btn.dataset.enEnvio === '1') return;
                                btn.dataset.swalOk = '1';
                                btn.click();
                            }
                        });
                    }
                    return false;
                }

                function confirmarCargaControladaSwal(btn) {
                    if (!btn) return false;
                    if (btn.dataset && btn.dataset.enEnvio === '1') {
                        return false;
                    }
                    if (btn.dataset && btn.dataset.swalOk === '1') {
                        btn.dataset.swalOk = '';
                        btn.dataset.enEnvio = '1';
                        if (!btn.dataset.textoOriginal) btn.dataset.textoOriginal = btn.value;
                        setTimeout(function () {
                            btn.value = 'Procesando importación...';
                            btn.disabled = true;
                        }, 0);
                        return true;
                    }
                    var hfToken = document.getElementById('<%= hfTokenCargaClientes.ClientID %>');
                    if (!hfToken || !hfToken.value) {
                        if (typeof Swal !== 'undefined') {
                            Swal.fire({
                                icon: 'warning',
                                title: 'Previsualización requerida',
                                text: 'Primero cargue el Excel y ejecute "1. Validar y previsualizar" para generar un plan válido.',
                                confirmButtonText: 'Entendido'
                            });
                        }
                        return false;
                    }
                    var ddl = document.getElementById('<%= ddlTamanoLoteCarga.ClientID %>');
                    var lote = ddl ? ddl.value : '100';
                    if (typeof Swal !== 'undefined') {
                        Swal.fire({
                            icon: 'question',
                            title: 'Confirmar importación controlada',
                            text: 'Se procesará la hoja Inicio en lotes de ' + lote + ' registros preservando codCliente existentes. No se eliminará ningún cliente, venta, pago ni historial, ni se leerán credenciales. ¿Desea continuar?',
                            showCancelButton: true,
                            confirmButtonText: 'Sí, ejecutar importación',
                            cancelButtonText: 'Cancelar',
                            reverseButtons: true
                        }).then(function (result) {
                            if (result.isConfirmed) {
                                if (btn.dataset && btn.dataset.enEnvio === '1') return;
                                btn.dataset.swalOk = '1';
                                btn.click();
                            }
                        });
                    }
                    return false;
                }
            </script>

            <div id="pfProfilesPage" class="pf-page pf-admin">
                <header class="pf-hero">
                    <div class="pf-hero-main">
                        <span class="pf-kicker">
                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
                                <circle cx="9" cy="7" r="4" />
                                <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
                                <path d="M16 3.13a4 4 0 0 1 0 7.75" />
                            </svg>
                            Configuración
                        </span>
                        <h1 class="pf-title">Administración de usuarios</h1>
                        <p class="pf-subtitle">Crea, consulta y actualiza las cuentas del sistema desde un solo lugar.</p>
                        <div class="pf-meta">
                            <span class="pf-chip">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                    <path d="M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1 1 0 0 1 1.52 0C14.5 3.8 17 5 19 5a1 1 0 0 1 1 1z" />
                                    <path d="m9 12 2 2 4-4" />
                                </svg>
                                Gestión de Cuentas
                            </span>
                        </div>
                    </div>
                </header>

                <div class="usu-stack">

                    <section class="pf-panel usu-search-panel" aria-labelledby="usuSearchHeading">
                        <div class="pf-panel-head">
                            <span class="pf-panel-icon" aria-hidden="true">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                    <circle cx="11" cy="11" r="8" />
                                    <path d="m21 21-4.3-4.3" />
                                </svg>
                            </span>
                            <div>
                                <h2 id="usuSearchHeading">Buscar usuarios</h2>
                                <p>Consulta las cuentas registradas por nombre o nombre de usuario.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body">
                            <div class="pf-field">
                                <span class="pf-field-label">Buscar usuario</span>
                                <div class="usu-search-row">
                                    <div class="usu-search-field">
                                        <asp:TextBox ID="txtConsulta" runat="server" CssClass="usu-search-input" TabIndex="1"></asp:TextBox>
                                    </div>
                                    <asp:Button ID="Buscar" runat="server" OnClick="Button1_Click" Text="Buscar"
                                        CausesValidation="False" CssClass="pf-btn pf-btn-primary usu-icon-search" TabIndex="1" />
                                </div>
                                <p class="pf-help">Presiona Buscar para consultar las cuentas registradas.</p>
                            </div>
                        </div>

                        <div class="usu-results-toolbar">
                            <span class="usu-results-title">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                    <path d="M8 6h13" /><path d="M8 12h13" /><path d="M8 18h13" />
                                    <path d="M3 6h.01" /><path d="M3 12h.01" /><path d="M3 18h.01" />
                                </svg>
                                Resultados
                            </span>
                            <span class="pf-tree-count" id="usuGridCount" aria-live="polite">0 usuarios</span>
                        </div>

                        <div class="usu-grid-wrap">
                            <asp:GridView ID="GridView1" runat="server"
                                OnSelectedIndexChanging="GridView1_SelectedIndexChanging"
                                CssClass="usu-grid" Width="100%" GridLines="None" CellPadding="0"
                                AutoGenerateColumns="true" UseAccessibleHeader="true"
                                EmptyDataText="Realiza una búsqueda para ver usuarios."
                                EmptyDataRowStyle-CssClass="usu-grid-empty">
                                <Columns>
                                    <asp:CommandField ShowSelectButton="True" SelectText="Seleccionar" HeaderText="Acción" ControlStyle-CssClass="usu-grid-select" />
                                </Columns>
                            </asp:GridView>
                            <div class="usu-empty-state" id="usuGridEmpty">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                    <circle cx="11" cy="11" r="8" />
                                    <path d="m21 21-4.3-4.3" />
                                </svg>
                                <strong id="usuGridEmptyTitle">Realiza una búsqueda para ver usuarios.</strong>
                                <span id="usuGridEmptyText">Puedes buscar por nombre o nombre de usuario.</span>
                            </div>
                        </div>
                    </section>

                    <asp:Panel ID="pnlModoEdicion" runat="server" Visible="false" CssClass="usu-edit-banner">
                        <div class="usu-edit-copy">
                            <div class="usu-edit-title">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                    <path d="M12 20h9" />
                                    <path d="M16.5 3.5a2.12 2.12 0 0 1 3 3L7 19l-4 1 1-4Z" />
                                </svg>
                                Modo edición activo
                            </div>
                            <asp:Label ID="lblModoEdicion" runat="server" CssClass="usu-edit-text"></asp:Label>
                        </div>
                        <asp:Button ID="btnCancelarEdicion" runat="server" Text="Cancelar edición" CausesValidation="False" OnClick="btnCancelarEdicion_Click" CssClass="pf-btn pf-btn-danger usu-icon-x" />
                    </asp:Panel>

                    <asp:Panel ID="pnlCargaMasivaClientes" runat="server" CssClass="pf-panel usu-upload">
                        <div class="pf-panel-head">
                            <span class="pf-panel-icon" aria-hidden="true">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                                    <path d="M14 2v6h6" />
                                    <path d="M8 13h8" /><path d="M8 17h8" /><path d="M8 9h2" />
                                </svg>
                            </span>
                            <div>
                                <h2>Carga masiva de clientes (Modo controlado)</h2>
                                <p>Previsualiza la hoja Inicio de BASE CLIENTES 2026 sin eliminar clientes existentes ni leer credenciales.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body">
                            <asp:HiddenField ID="hfTokenCargaClientes" runat="server" />
                            <asp:HiddenField ID="hfTokenReconstruccion2027" runat="server" />
                            <asp:HiddenField ID="hfResumenReconstruccion2027" runat="server" />
                            <div class="usu-upload-grid">
                                <div class="pf-field">
                                    <span class="pf-field-label">Archivo Excel</span>
                                    <div class="usu-file">
                                        <span class="usu-file-icon" aria-hidden="true">
                                            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" focusable="false">
                                                <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
                                                <path d="M14 2v6h6" />
                                                <path d="M8 13h8" /><path d="M8 17h8" /><path d="M8 9h2" />
                                            </svg>
                                        </span>
                                        <span class="usu-file-body">
                                            <span class="usu-file-title">Seleccionar archivo</span>
                                            <span class="usu-file-name">Sin archivos seleccionados</span>
                                            <span class="usu-file-hint">Formatos: XLSM, XLSX (máx. 30 MB). Conserva codCliente existentes, excluye credenciales (J..N) y no borra historial.</span>
                                        </span>
                                        <span class="usu-file-cta" aria-hidden="true">Examinar</span>
                                        <asp:FileUpload ID="fuClientesExcel" runat="server" CssClass="usu-file-input" />
                                    </div>
                                </div>
                                <div class="usu-upload-actions" style="display:flex;flex-wrap:wrap;gap:10px;align-items:flex-end;">
                                    <div class="pf-field" style="min-width:140px;margin:0;">
                                        <span class="pf-field-label">Tamaño de lote</span>
                                        <asp:DropDownList ID="ddlTamanoLoteCarga" runat="server" CssClass="usu-select">
                                            <asp:ListItem Text="100 registros" Value="100" Selected="True" />
                                            <asp:ListItem Text="250 registros" Value="250" />
                                            <asp:ListItem Text="500 registros" Value="500" />
                                        </asp:DropDownList>
                                    </div>
                                    <asp:Button ID="btnCargarClientesExcel" runat="server" Text="1. Validar y previsualizar" CssClass="pf-btn pf-btn-primary usu-icon-upload" OnClick="btnCargarClientesExcel_Click" />
                                    <asp:Button ID="btnDescargarReporteCarga" runat="server" Text="Descargar reporte CSV" CssClass="pf-btn pf-btn-neutral" OnClick="btnDescargarReporteCarga_Click" Visible="false" />
                                    <asp:Button ID="btnDescargarExclusivosCarga" runat="server" Text="Descargar exclusivos CRM CSV" CssClass="pf-btn pf-btn-neutral" OnClick="btnDescargarExclusivosCarga_Click" Visible="false" />
                                    <asp:Button ID="btnConfirmarCargaClientes" runat="server" Text="2. Confirmar importación controlada" CssClass="pf-btn pf-btn-save" OnClick="btnConfirmarCargaClientes_Click" OnClientClick="return confirmarCargaControladaSwal(this);" Visible="false" />
                                    <asp:Button ID="btnConfirmarReconstruccion2027" runat="server" Text="3. Ejecutar reconstrucción ventas/pagos 2027" CssClass="pf-btn pf-btn-primary" OnClick="btnConfirmarReconstruccion2027_Click" OnClientClick="return confirmarReconstruccion2027Swal(this);" Visible="false" />
                                </div>
                            </div>

                            <div class="usu-result-block">
                                <span class="usu-result-label">
                                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">
                                        <path d="m4 17 6-6-6-6" /><path d="M12 19h8" />
                                    </svg>
                                    Resultado de la carga
                                </span>
                                <asp:TextBox ID="txtResultadoCargaClientes" runat="server" TextMode="MultiLine" ReadOnly="true" CssClass="usu-result" Rows="8" Width="100%"></asp:TextBox>
                            </div>
                        </div>
                    </asp:Panel>

                    <section class="pf-panel usu-form-panel" aria-labelledby="usuFormHeading">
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
                                <h2 id="usuFormHeading">Datos del usuario</h2>
                                <p>Crea una cuenta o actualiza los datos del usuario seleccionado.</p>
                            </div>
                        </div>
                        <div class="pf-panel-body usu-form">
                            <div class="usu-form-grid">
                                <div class="usu-form-col">
                                    <div class="pf-field">
                                        <span class="pf-field-label">Apellidos</span>
                                        <asp:TextBox ID="txtApellidos" runat="server" CssClass="usu-input" TabIndex="1"></asp:TextBox>
                                    </div>
                                    <div class="pf-field">
                                        <span class="pf-field-label">Nombre de usuario (login)</span>
                                        <asp:TextBox ID="txtUserName" runat="server" CssClass="usu-input" OnTextChanged="txtUserName_TextChanged" autocomplete="new-password" TabIndex="2"></asp:TextBox>
                                    </div>
                                    <div class="pf-field">
                                        <span class="pf-field-label">Estado</span>
                                        <asp:DropDownList ID="ddlEstado" runat="server" CssClass="usu-select" TabIndex="3">
                                            <asp:ListItem Value="A">Activo</asp:ListItem>
                                            <asp:ListItem Value="I">Inactivo</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                    <div class="usu-hidden-panel">
                                        <span class="pf-field-label">Cobranza</span>
                                        <asp:CheckBox ID="CheckBox1" runat="server" TabIndex="4" />
                                    </div>
                                </div>
                                <div class="usu-form-col">
                                    <div class="pf-field">
                                        <span class="pf-field-label">Nombres</span>
                                        <asp:TextBox ID="txtNombres" runat="server" CssClass="usu-input" TabIndex="1"></asp:TextBox>
                                    </div>
                                    <div class="pf-field">
                                        <span class="pf-field-label">Contraseña</span>
                                        <asp:TextBox ID="txtPass" runat="server" onchange="validaTamanioPassword()" autocomplete="new-password" TextMode="Password" CssClass="usu-input" placeholder="dejar en blanco para que se mantenga la contraseña actual" TabIndex="2"></asp:TextBox>
                                    </div>
                                    <div class="pf-field">
                                        <span class="pf-field-label">Tipo de usuario</span>
                                        <asp:DropDownList ID="ddlTipoUsuario" runat="server" CssClass="usu-select" TabIndex="3"></asp:DropDownList>
                                    </div>
                                </div>
                            </div>

                            <div class="usu-hidden-panel">
                                <asp:TextBox ID="txtCodEst" runat="server" AutoPostBack="True" OnTextChanged="txtCodEst_TextChanged" Visible="False"></asp:TextBox>
                                <asp:TextBox ID="txtPtoEmi" runat="server" AutoPostBack="True" OnTextChanged="txtPtoEmi_TextChanged" Visible="False"></asp:TextBox>
                                <asp:TextBox ID="txtDirEst" runat="server" OnTextChanged="txtUserName_TextChanged" Visible="False"></asp:TextBox>
                            </div>

                            <div class="usu-hidden-panel" style="display:none;">
                                <asp:Label ID="Label1" runat="server" Text="Vendedor:" CssClass="pf-field-label"></asp:Label>
                                <asp:DropDownList ID="ddlVendedor" runat="server" CssClass="usu-select"></asp:DropDownList>
                                <asp:Label ID="Label2" runat="server" Text="Código Vendedor:" CssClass="pf-field-label"></asp:Label>
                                <asp:TextBox ID="txtCodigo" runat="server" CssClass="usu-input"></asp:TextBox>
                                <asp:Button ID="btnGrabar0" runat="server" OnClick="btnGrabar0_Click" Text="Grabar Vendedor" CssClass="pf-btn pf-btn-neutral" />
                                <asp:Label ID="lblid" runat="server"></asp:Label>
                                <asp:TextBox ID="txtNombre" runat="server" Visible="False"></asp:TextBox>
                                <asp:Label ID="lblIdUser" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdCaja" runat="server" Visible="False">0</asp:Label>
                                <asp:Label ID="lblIdSucursal" runat="server" Visible="False">0</asp:Label>
                            </div>
                        </div>
                        <div class="usu-form-footer">
                            <span class="usu-form-footer-hint">Los cambios se guardan con el botón principal.</span>
                            <div class="usu-form-actions">
                                <asp:Button ID="btnGrabar" runat="server" OnClick="btnGrabar_Click" Text="Grabar usuario" CssClass="pf-btn pf-btn-save" TabIndex="5" />
                                <asp:Button ID="Button2" runat="server" Text="Permisos" CausesValidation="False" OnClick="Button2_Click" CssClass="pf-btn pf-btn-neutral usu-icon-key" TabIndex="5" />
                                <asp:Button ID="Button3" runat="server" CausesValidation="False" Text="Nuevo" OnClick="Button3_Click" CssClass="pf-btn pf-btn-neutral usu-icon-plus" TabIndex="5" />
                            </div>
                        </div>
                    </section>

                </div>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnCargarClientesExcel" />
            <asp:PostBackTrigger ControlID="btnDescargarReporteCarga" />
            <asp:PostBackTrigger ControlID="btnDescargarExclusivosCarga" />
        </Triggers>
    </asp:UpdatePanel>
    <asp:UpdateProgress ID="UpdateProgress1" runat="server" AssociatedUpdatePanelID="UpdatePanel1">
        <ProgressTemplate>
            <div class="usu-progress-overlay">
                <div class="usu-progress-card">
                    <span class="usu-spinner" aria-hidden="true"></span>
                    <span>Procesando solicitud...</span>
                </div>
            </div>
        </ProgressTemplate>
    </asp:UpdateProgress>
    <script src="../Scripts/usuarios-modern.js?v=20261210c"></script>
</asp:Content>
