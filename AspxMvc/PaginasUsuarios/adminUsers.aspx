<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="adminUsers.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.adminUsers" %>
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

        .edit-mode-panel {
            margin-top: 20px;
            padding: 14px 16px;
            border: 1px solid #bfdbfe;
            background: #eff6ff;
            border-radius: 10px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 12px;
            flex-wrap: wrap;
        }

        .edit-mode-title {
            font-weight: 700;
            color: #1d4ed8;
            margin-bottom: 4px;
        }

        .edit-mode-text {
            color: #334155;
            font-size: 0.9rem;
        }
    </style>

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
                  // Si necesitas re-inicializar algo después de que la carga termine, va aquí
              });
</script>
            <div class="main-container-modern">
                <header class="header-minimalist">
                    <div class="header-content">
                        <span class="header-subtitle">Configuración</span>
                        <h2 class="main-title">ADMINISTRACIÓN USUARIOS</h2>
                        <div class="status-badge">Gestión de Cuentas</div>
                    </div>
                </header>

                <div class="main-card-service" style="margin-top: 0; padding: 20px;">
                    <div class="flex-row-wrap">
                        <label class="label-modern" style="margin-bottom: 0;">Buscar Usuario:</label>
                        <asp:TextBox ID="txtConsulta" runat="server" CssClass="input-modern-mid" Style="flex-grow: 1; max-width: 400px;"  TabIndex="1"></asp:TextBox>
                        <asp:Button ID="Buscar" runat="server" OnClick="Button1_Click" Text="🔍 Buscar"
                            CausesValidation="False" CssClass="btn-modern btn-update"  TabIndex="1"/>
                    </div>
                </div>

                <div class="summary-container-modern">
                    <div class="grid-box">
                        <asp:GridView ID="GridView1" runat="server"
                            OnSelectedIndexChanging="GridView1_SelectedIndexChanging"
                            CssClass="modern-radgrid" Width="100%" GridLines="None" CellPadding="10">
                            <Columns>
                                <asp:CommandField ShowSelectButton="True" SelectText="Seleccionar" ControlStyle-CssClass="select-link" />
                            </Columns>
                            <HeaderStyle BackColor="#4B6D80" ForeColor="White" Font-Bold="True" />
                            <RowStyle BackColor="White" ForeColor="#475569" BorderColor="#f1f5f9" />
                            <SelectedRowStyle BackColor="#f8fafc" Font-Bold="True" />
                        </asp:GridView>
                    </div>
                </div>

                <asp:Panel ID="pnlModoEdicion" runat="server" Visible="false" CssClass="edit-mode-panel">
                    <div>
                        <div class="edit-mode-title">Modo edición activo</div>
                        <asp:Label ID="lblModoEdicion" runat="server" CssClass="edit-mode-text"></asp:Label>
                    </div>
                    <asp:Button ID="btnCancelarEdicion" runat="server" Text="Cancelar edición" CausesValidation="False" OnClick="btnCancelarEdicion_Click" CssClass="btn-modern btn-cancel" />
                </asp:Panel>

                <asp:Panel ID="pnlCargaMasivaClientes" runat="server" CssClass="main-card-service" Style="margin-top: 24px;">
                    <div class="section-header-modern">
                        <h3>CARGA MASIVA DE CLIENTES</h3>
                    </div>
                    <div style="padding: 20px;">
                        <div class="service-grid-layout" style="grid-template-columns: 1fr auto; align-items: end;">
                            <div class="form-group">
                                <label class="label-modern">Archivo Excel (.xlsm, .xlsx, .xls)</label>
                                <asp:FileUpload ID="fuClientesExcel" runat="server" CssClass="input-modern-full" />
                                <span class="text-help">La carga usa la hoja Inicio y vacía los clientes existentes antes de insertar.</span>
                            </div>
                            <div class="form-group" style="text-align: right;">
                                <asp:Button ID="btnCargarClientesExcel" runat="server" Text="Cargar clientes" CssClass="btn-modern btn-primary" OnClick="btnCargarClientesExcel_Click" OnClientClick="return confirm('Esta acción vaciará los datos actuales de clientes antes de importar el Excel. ¿Desea continuar?');" />
                            </div>
                        </div>
                        <asp:TextBox ID="txtResultadoCargaClientes" runat="server" TextMode="MultiLine" ReadOnly="true" CssClass="input-modern-full" Rows="8" Width="100%"></asp:TextBox>
                    </div>
                </asp:Panel>

                <div class="main-card-service">
                    <div class="section-header-modern">
                        <h3>DATOS DEL PERFIL</h3>
                    </div>

                    <div class="service-grid-layout">
                        <div>
                            <div class="form-group">
                                <label class="label-modern">Apellidos:</label>
                                <asp:TextBox ID="txtApellidos" runat="server" CssClass="input-modern-full" TabIndex="1"> </asp:TextBox>

                            </div>

                            <div class="form-group">
                                <label class="label-modern">Nombre de Usuario (Login):</label>
                                <asp:TextBox ID="txtUserName" runat="server" CssClass="input-modern-full" OnTextChanged="txtUserName_TextChanged" autocomplete="new-password" TabIndex="2"></asp:TextBox>
                            </div>

                            <div class="form-group">
                                <label class="label-modern">Estado:</label>
                                <asp:DropDownList ID="ddlEstado" runat="server" CssClass="input-modern-full" TabIndex="3">
                                    <asp:ListItem Value="A">Activo</asp:ListItem>
                                    <asp:ListItem Value="I">Inactivo</asp:ListItem>
                                </asp:DropDownList>
                            </div>

                            <div class="form-group" style="display:none">
                                <label class="label-modern">
                                    Cobranza:
                                    <asp:CheckBox ID="CheckBox1" runat="server" TabIndex="4"/></label>
                                <%--<div class="checkbox-wrapper" style="text-align: left;">--%>

                                <%--</div>--%>
                            </div>
                        </div>

                        <div>
                            <div class="form-group">
                                <label class="label-modern">Nombres:</label>
                                <asp:TextBox ID="txtNombres" runat="server" CssClass="input-modern-full" TabIndex="1"></asp:TextBox>
                                <asp:TextBox ID="txtCodEst" runat="server" AutoPostBack="True" OnTextChanged="txtCodEst_TextChanged" Visible="False"></asp:TextBox>
                                <asp:TextBox ID="txtPtoEmi" runat="server" AutoPostBack="True" OnTextChanged="txtPtoEmi_TextChanged" Visible="False"></asp:TextBox>
                                <asp:TextBox ID="txtDirEst" runat="server" OnTextChanged="txtUserName_TextChanged" Visible="False"></asp:TextBox>
                            </div>

                            <div class="form-group">
                                <label class="label-modern">Contraseña:</label>
                                <asp:TextBox ID="txtPass" runat="server" onchange="validaTamanioPassword()" autocomplete="new-password" TextMode="Password" CssClass="input-modern-full" placeholder="dejar en blanco para que se mantenga la contraseña actual" TabIndex="2"></asp:TextBox>
                            </div>

                            <div class="form-group">
                                <label class="label-modern">Tipo de Usuario:</label>
                                <asp:DropDownList ID="ddlTipoUsuario" runat="server" CssClass="input-modern-full" TabIndex="3"></asp:DropDownList>
                            </div>

                            <div class="requirements-panel" style="background: #f8fafc; border: 1px solid #e2e8f0; display: none">
                                <asp:Label ID="Label1" runat="server" Text="Vendedor:" CssClass="label-modern"></asp:Label>
                                <asp:DropDownList ID="ddlVendedor" runat="server" CssClass="input-modern-full"></asp:DropDownList>

                                <asp:Label ID="Label2" runat="server" Text="Código Vendedor:" CssClass="label-modern" Style="margin-top: 10px"></asp:Label>
                                <asp:TextBox ID="txtCodigo" runat="server" CssClass="input-modern-full"></asp:TextBox>

                                <asp:Button ID="btnGrabar0" runat="server" OnClick="btnGrabar0_Click" Text="💾 Grabar Vendedor"
                                    CssClass="btn-modern btn-flow" style="margin-top: 10px; width: 100%" />
                                <asp:Label ID="lblid" runat="server"></asp:Label>
                                <asp:TextBox ID="txtNombre" runat="server" Visible="False"></asp:TextBox>
                                <asp:Label ID="lblIdUser" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdCaja" runat="server" Visible="False">0</asp:Label>
                                <asp:Label ID="lblIdSucursal" runat="server" Visible="False">0</asp:Label>
                            </div>
                        </div>
                    </div>

                    <div class="actions-footer">
                        <asp:Button ID="btnGrabar" runat="server" OnClick="btnGrabar_Click" Text="💾 Grabar Usuario" CssClass="btn-modern btn-primary" TabIndex="5" />
                        <asp:Button ID="Button2" runat="server" Text="Permisos" CausesValidation="False" OnClick="Button2_Click" CssClass="btn-modern btn-update" TabIndex="5" />
                        <asp:Button ID="Button3" runat="server" CausesValidation="False" Text="Nuevo" OnClick="Button3_Click" CssClass="btn-modern btn-wait" TabIndex="5"/>
                    </div>
                </div>
            </div>

            
        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnCargarClientesExcel" />
        </Triggers>
    </asp:UpdatePanel>
              <asp:UpdateProgress ID="UpdateProgress1" runat="server" AssociatedUpdatePanelID="UpdatePanel1">
    <ProgressTemplate>
        <div style="position: fixed; text-align: center; height: 100%; width: 100%; top: 0; right: 0; left: 0; z-index: 9999; background-color: rgba(0,0,0,0.5);">
            <div style="position: relative; top: 45%; padding: 20px; background-color: #ffffff; border-radius: 10px; display: inline-block; box-shadow: 0 4px 15px rgba(0,0,0,0.2);">
                <img src="https://i.gifer.com/ZKZg.gif" alt="Cargando..." style="width: 40px; vertical-align: middle; margin-right: 10px;" />
                <span style="font-family: 'Inter', sans-serif; font-weight: 600; color: #4B6D80;">Procesando solicitud...</span>
            </div>
        </div>
    </ProgressTemplate>
</asp:UpdateProgress>      
</asp:Content>


