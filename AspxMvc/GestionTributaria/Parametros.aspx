<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Parametros.aspx.cs" Inherits="AspxMvc.GestionTributaria.Parametros" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script type="text/javascript">
        function onToolBarClientButtonClicking(sender, args) {
            var button = args.get_item();
            if (button.get_commandName() == "DeleteSelected") {
                args.set_cancel(!confirm('Seguro desea eliminar el resistro seleccionado?'));
            }
        }
    </script>
   <%-- <style>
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
    </style>--%>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
        <AjaxSettings>
            <telerik:AjaxSetting AjaxControlID="RadGrid1">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="RadGrid1"></telerik:AjaxUpdatedControl>
                    <telerik:AjaxUpdatedControl ControlID="Label1"></telerik:AjaxUpdatedControl>
                    <telerik:AjaxUpdatedControl ControlID="Label2"></telerik:AjaxUpdatedControl>
                </UpdatedControls>
            </telerik:AjaxSetting>
        </AjaxSettings>
    </telerik:RadAjaxManager>
    <%--<telerik:RadGrid ID="RadGrid2" runat="server" AllowAutomaticDeletes="True" AllowAutomaticInserts="True" AllowAutomaticUpdates="True" AutoGenerateDeleteColumn="True" AutoGenerateEditColumn="True" Culture="es-ES" DataSourceID="SqlDataSource1">
        <GroupingSettings CollapseAllTooltip="Collapse all groups"></GroupingSettings>
        <ExportSettings>
            <Pdf PageWidth="">
            </Pdf>
        </ExportSettings>
        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" DataSourceID="SqlDataSource1" CommandItemSettings-ShowAddNewRecordButton="true" ShowHeader="true">
            <Columns>
                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="anio" DataType="System.Int32" FilterControlAltText="Filter anio column" HeaderText="anio" SortExpression="anio" UniqueName="anio">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="limInferior" DataType="System.Decimal" FilterControlAltText="Filter limInferior column" HeaderText="limInferior" SortExpression="limInferior" UniqueName="limInferior">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="limSuperior" DataType="System.Decimal" FilterControlAltText="Filter limSuperior column" HeaderText="limSuperior" SortExpression="limSuperior" UniqueName="limSuperior">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="impuesto" DataType="System.Decimal" FilterControlAltText="Filter impuesto column" HeaderText="impuesto" SortExpression="impuesto" UniqueName="impuesto">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="tipoMarginal" DataType="System.Decimal" FilterControlAltText="Filter tipoMarginal column" HeaderText="tipoMarginal" SortExpression="tipoMarginal" UniqueName="tipoMarginal">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="rimpeAnio" DataType="System.Decimal" FilterControlAltText="Filter rimpeAnio column" HeaderText="rimpeAnio" SortExpression="rimpeAnio" UniqueName="rimpeAnio">
                </telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="tipo" FilterControlAltText="Filter tipo column" HeaderText="tipo" SortExpression="tipo" UniqueName="tipo">
                </telerik:GridBoundColumn>
            </Columns>
        </MasterTableView>
    </telerik:RadGrid>--%>
    <%-- <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT * FROM [GTRIMPEPARAM]"></asp:SqlDataSource>
    --%>
    <div style="height: 50px"></div>
    <table style="width: 60%; margin: 0 auto; border-collapse: separate; border-spacing: 10px 1px;" border="0">
        <tr>
            <td class="col-md-2 etiquetasLightBlue">Archivo</td>
            <td>
                <asp:FileUpload ID="FileUpload1" runat="server" /></td>
        </tr>
        <tr>
            <td class="col-md-2 etiquetasLightBlue">No. Registros:</td>
            <td>
                <asp:TextBox ID="txt_registro" runat="server" ReadOnly="True" Font-Bold="True" ForeColor="Red" Width="60px"></asp:TextBox>
                <asp:Button ID="btn_carga" runat="server" Text="Verificar" OnClick="btn_carga_Click" />
            </td>
        </tr>
        <tr>
            <td colspan="2" style="text-align: center">
                <asp:Button ID="btn_subir" runat="server" Text="Subir" Enabled="False" OnClick="btn_subir_Click" />
                <asp:Button ID="btn_cancelar" runat="server" Text="Cancelar" Enabled="False" />
            </td>
        </tr>
        <tr>
            <td colspan="2" style="text-align: center">
                <h4 class="bottom-border">Lista de Errores</h4>
            </td>
        </tr>
        <tr>
            <td colspan="2">
                <asp:TextBox ID="txt_errores" runat="server" Height="107px" TextMode="MultiLine"
                    Width="100%" BackColor="#D5FFFF" Enabled="False" Style="resize: none"></asp:TextBox>
            </td>
        </tr>
    </table>
    <table>
        <tr>
            <td>Tipo:</td>
            <td>
                <asp:DropDownList ID="ddlTipo" runat="server">
                    <asp:ListItem>Todos</asp:ListItem>
                    <asp:ListItem Value="emprendedores">Emprendedores</asp:ListItem>
                    <asp:ListItem Value="general">General</asp:ListItem>
                    <asp:ListItem Value="populares">Populares</asp:ListItem>
                    <asp:ListItem Value="agropecuario">Agropecuario</asp:ListItem>
                    <asp:ListItem Value="agropecuarioExp">AgropecuarioExp</asp:ListItem>
                    <asp:ListItem Value="banano">Banano</asp:ListItem>
                </asp:DropDownList></td>
            <td>Año:
            </td>
            <td>&nbsp;</td>
            <td>
                <asp:TextBox ID="txtAnio" runat="server"></asp:TextBox>
                <asp:Button ID="btnAceptar" runat="server" Text="Aceptar" OnClick="btnAceptar_Click" /></td>
        </tr>
    </table>
    <asp:Label ID="Label1" runat="server" EnableViewState="False" Font-Bold="True" ForeColor="#FF8080"></asp:Label>
    <asp:Label ID="Label2" runat="server" EnableViewState="False" Font-Bold="True" ForeColor="#00C000"></asp:Label>
    <br />

    <telerik:RadGrid RenderMode="Lightweight" ID="RadGrid1" AllowAutomaticUpdates="true" AllowAutomaticDeletes="true" style="margin:0 auto"
        DataSourceID="SqlDataSource2" Width="97%" AllowSorting="True" AutoGenerateColumns="true"
        AllowPaging="True" GridLines="None" runat="server" ShowFooter="True" AllowMultiRowSelection="True"
        PageSize="11" AllowMultiRowEdit="True" HorizontalAlign="NotSet" OnItemCreated="RadGrid1_ItemCreated"
        OnItemDeleted="RadGrid1_ItemDeleted" OnItemUpdated="RadGrid1_ItemUpdated" OnItemInserted="RadGrid1_ItemInserted" Skin="Bootstrap">
        <PagerStyle Mode="NextPrevAndNumeric"></PagerStyle>
        <MasterTableView Width="100%" GridLines="None" CommandItemDisplay="Top" DataSourceID="SqlDataSource2"
            EditMode="InPlace" HorizontalAlign="NotSet" DataKeyNames="sec" AllowAutomaticInserts="True">
            <CommandItemTemplate>
                <telerik:RadToolBar RenderMode="Lightweight" ID="RadToolBar1" runat="server" OnClientButtonClicking="onToolBarClientButtonClicking"
                    AutoPostBack="true">
                    <Items>
                        <telerik:RadToolBarButton Text="Edit selected" CommandName="EditSelected" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Edit.gif"
                            Visible='<%# RadGrid1.EditIndexes.Count == 0 %>'>
                        </telerik:RadToolBarButton>
                        <telerik:RadToolBarButton Text="Update" CommandName="UpdateEdited" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Update.gif"
                            Visible='<%# RadGrid1.EditIndexes.Count > 0 %>'>
                        </telerik:RadToolBarButton>
                        <telerik:RadToolBarButton Text="Cancel editing" CommandName="CancelAll" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Cancel.gif"
                            Visible='<%# RadGrid1.EditIndexes.Count > 0 || RadGrid1.MasterTableView.IsItemInserted %>'>
                        </telerik:RadToolBarButton>
                        <telerik:RadToolBarButton Text="Add new" CommandName="InitInsert" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/AddRecord.gif"
                            Visible='<%# !RadGrid1.MasterTableView.IsItemInserted %>'>
                        </telerik:RadToolBarButton>
                        <telerik:RadToolBarButton Text="Add this Customer" CommandName="PerformInsert" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Insert.gif"
                            Visible='<%# RadGrid1.MasterTableView.IsItemInserted %>'>
                        </telerik:RadToolBarButton>
                        <%--  <telerik:RadToolBarButton Text="Delete selected customers" CommandName="DeleteSelected"
                            ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Delete.gif">
                        </telerik:RadToolBarButton>--%>
                        <telerik:RadToolBarButton Text="Refresh customer list" CommandName="RebindGrid" ImageUrl="~/ToolBar/Examples/ApplicationScenarios/GridCommandItem/Images/Refresh.gif">
                        </telerik:RadToolBarButton>
                    </Items>
                </telerik:RadToolBar>
            </CommandItemTemplate>
        </MasterTableView>
        <ClientSettings>
            <Selecting AllowRowSelect="True" EnableDragToSelectRows="True"></Selecting>
        </ClientSettings>
    </telerik:RadGrid>
      <table style="width: 100%">
        <tr>
            <td>
                <h4 class="bottom-border">Ejemplo de Plantilla</h4>
            </td>
        </tr>
        <tr>
            <td style="text-align: center">
                <asp:Image ID="plantilla" runat="server" ImageUrl="~/imagenes/plantilla.png" />
            </td>
        </tr>
        <tr>
            <td>
                <asp:Button ID="btn_descarga" runat="server" Height="24px"
                    Text="Descargar Formato" Width="133px" OnClick="btn_descarga_Click" />
            </td>
        </tr>
    </table>
    <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
        DeleteCommand="DELETE FROM [GTRIMPEPARAM] WHERE [sec] = @sec" InsertCommand="INSERT INTO [GTRIMPEPARAM] ( [anio], [limInferior], [limSuperior], [impuesto], [tipoMarginal], [rimpeAnio], [tipo]) VALUES ( @anio, @limInferior, @limSuperior, @impuesto, @tipoMarginal, @rimpeAnio, @tipo)"
        SelectCommand="SELECT [sec], [anio], [limInferior], [limSuperior], [impuesto], [tipoMarginal], [rimpeAnio], [tipo] FROM [GTRIMPEPARAM]"
        UpdateCommand="UPDATE [GTRIMPEPARAM] SET [anio] = @anio, [limInferior] = @limInferior, [limSuperior] = @limSuperior, [impuesto] = @impuesto, [tipoMarginal]=@tipoMarginal, [rimpeAnio]=@rimpeAnio, [tipo]=@tipo WHERE [sec] = @sec">
        <DeleteParameters>
            <asp:Parameter Name="sec" Type="Int32"></asp:Parameter>
        </DeleteParameters>
        <InsertParameters>
            <asp:Parameter Name="anio" Type="Int32"></asp:Parameter>
            <asp:Parameter Name="limInferior" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="limSuperior" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="impuesto" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="tipoMarginal" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="rimpeAnio" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="tipo" Type="String"></asp:Parameter>
        </InsertParameters>
        <UpdateParameters>
            <asp:Parameter Name="anio" Type="Int32"></asp:Parameter>
            <asp:Parameter Name="limInferior" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="limSuperior" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="impuesto" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="tipoMarginal" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="rimpeAnio" Type="Decimal"></asp:Parameter>
            <asp:Parameter Name="tipo" Type="String"></asp:Parameter>
            <asp:Parameter Name="sec" Type="Int32"></asp:Parameter>
        </UpdateParameters>
    </asp:SqlDataSource>
</asp:Content>
