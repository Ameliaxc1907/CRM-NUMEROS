<%@ Page Language="C#" Title="" AutoEventWireup="true" MasterPageFile="~/Site1.Master" CodeBehind="GTReporteClientesGeneral.aspx.cs" Inherits="AspxMvc.GestionTributaria.GTReporteClientesGeneral" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

        <div style="font-size: 13px; width: 95%; margin: 0 auto">
            <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
            <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
            <table class="nav-justified">
                <tr>
                    <td colspan="7" class="text-center">
                        <div style="height: 10px"></div>
                        <h2>CONSULTA CLIENTES</h2>
                        <CONSULTA CLIENTES</h2>
                        <hr />
                    </td>
                 
                </tr>
                <tr>
                    <td colspan="7">
                        <asp:CheckBox ID="chkTodos" runat="server" Text="Todos" Checked="true" AutoPostBack="True" OnCheckedChanged="chkTodos_CheckedChanged" /></td>

                  
                </tr>
                <tr>
                    <td colspan ="7">Seleccione los campos a consultar</td>
                   
                </tr>
                <tr>
                    <td>
                        <asp:CheckBox ID="chkId" runat="server" Text="Id" OnCheckedChanged="chkId_CheckedChanged" AutoPostBack ="true" /></td>
                    <td>
                        <asp:CheckBox ID="chkNombre" runat="server" Text="Nombre" AutoPostBack ="true" OnCheckedChanged="chkNombre_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkRuc" runat="server" Text="Ruc" AutoPostBack ="true" OnCheckedChanged="chkRuc_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkInstitucion" runat="server" Text="Institucion" AutoPostBack ="true" OnCheckedChanged="chkInstitucion_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkReferido" runat="server" Text="Referido" AutoPostBack ="true" OnCheckedChanged="chkReferido_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkEstadoRef" runat="server" Text="Estado Referido" AutoPostBack ="true" OnCheckedChanged="chkEstadoRef_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkFecRef" runat="server" Text="Fecha Referido" AutoPostBack ="true" OnCheckedChanged="chkFecRef_CheckedChanged"/></td>
                </tr>
                <tr>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkFecSri" runat="server" Text="Fecha Sri" AutoPostBack ="true" OnCheckedChanged="chkFecSri_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkFecMun" runat="server" Text="Fecha Municipio" AutoPostBack ="true" OnCheckedChanged="chkFecMun_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkEmp" runat="server" Text="Empresa" AutoPostBack ="true" OnCheckedChanged="chkEmp_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkRepresentante" runat="server" Text="Representante" AutoPostBack ="true" OnCheckedChanged="chkRepresentante_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkFecIngreso" runat="server" Text="Fecha Ingreso" AutoPostBack ="true" OnCheckedChanged="chkFecIngreso_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkCausaIn" runat="server" Text="Causa Inactividad" AutoPostBack ="true" OnCheckedChanged="chkCausaIn_CheckedChanged"/></td>
                    <td class="auto-style1">
                        <asp:CheckBox ID="chkFechaCad" runat="server" Text="Fecha Caduca" AutoPostBack ="true" OnCheckedChanged="chkFechaCad_CheckedChanged"/></td>
                </tr>
                <tr>
                    <td>
                        <asp:CheckBox ID="chkConexion" runat="server" Text="Conexión" AutoPostBack ="true" OnCheckedChanged="chkConexion_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkDireccion" runat="server" Text="Dirección" AutoPostBack ="true" OnCheckedChanged="chkDireccion_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkTelefono" runat="server" Text="Teléfono" AutoPostBack ="true" OnCheckedChanged="chkTelefono_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkCorreo" runat="server" Text="Correo" AutoPostBack ="true" OnCheckedChanged="chkCorreo_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkOrigen" runat="server" Text="Origen" AutoPostBack ="true" OnCheckedChanged="chkOrigen_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkGEstionDev" runat="server" Text="Gestión devolución" AutoPostBack ="true" OnCheckedChanged="chkGEstionDev_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkObservacion" runat="server" Text="Observación" AutoPostBack ="true" OnCheckedChanged="chkObservacion_CheckedChanged"/></td>
                </tr>
                <tr>
                    <td>
                        <asp:CheckBox ID="chkActividad" runat="server" Text="Actividad" AutoPostBack ="true" OnCheckedChanged="chkActividad_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkPerGen" runat="server" Text="Periodicidad General" AutoPostBack ="true" OnCheckedChanged="chkPerGen_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkPerSerGen" runat="server" Text="Servicio Periodicidad General" AutoPostBack ="true" OnCheckedChanged="chkPerSerGen_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkPerPer" runat="server" Text="Periodicidad Periódico" AutoPostBack ="true" OnCheckedChanged="chkPerPer_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkEstado" runat="server" Text="Estado" AutoPostBack ="true" OnCheckedChanged="chkEstado_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkVendedor" runat="server" Text="Vendedor 1" AutoPostBack ="true" OnCheckedChanged="chkVendedor_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkMesIngreso" runat="server" Text="Mes Ingreso" AutoPostBack ="true" OnCheckedChanged="chkMesIngreso_CheckedChanged"/></td>
                </tr>
                <tr>
                    <td>
                        <asp:CheckBox ID="chkPerSerPer" runat="server" Text="Servicio Periodicidad Periódico" AutoPostBack ="true" OnCheckedChanged="chkPerSerPer_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkPerDev" runat="server" Text="Periodicidad Devolución" AutoPostBack ="true" OnCheckedChanged="chkPerDev_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkPerSerDev" runat="server" Text="Servicio Periodicidad Devoluciones" AutoPostBack ="true" OnCheckedChanged="chkPerSerDev_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkDiscapacidad" runat="server" Text="Discapacidad" AutoPostBack ="true" OnCheckedChanged="chkDiscapacidad_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkTerceraEdad" runat="server" Text="Tercera Edad" AutoPostBack ="true" OnCheckedChanged="chkTerceraEdad_CheckedChanged"/></td>
                    <td>
                        <asp:CheckBox ID="chkAnioIngreso" runat="server" Text="Año Ingreso" AutoPostBack ="true" OnCheckedChanged="chkAnioIngreso_CheckedChanged"/></td>
                    <td>
                        </td>
                </tr>
                <tr>
                    <td colspan="7" style="text-align: center">
                        <asp:Button ID="Consultar" runat="server" Text="Consultar" OnClick="Consultar_Click" />
                    </td>
                  
                </tr>
            </table>
            <table class="nav-justified">
                <tr>
                    <td><%--TableLayout="Fixed" --%>
                        <telerik:RadGrid RenderMode="Lightweight" EnableAriaSupport="True" ID="RadGrid1" runat="server" AllowSorting="True"
                            OnNeedDataSource="RadGrid1_NeedDataSource" AllowFilteringByColumn="True"
                            OnItemCommand="RadGrid1_ItemCommand" Culture="es-ES">
                            
<MasterTableView AutoGenerateColumns="false" DataKeyNames="Id" CommandItemDisplay="TopAndBottom" ShowAddNewRecordButton="False" ShowRefreshButton="False" CommandItemSettings-ShowExportToExcelButton="true" CommandItemSettings-ShowExportToPdfButton="true">
 <CommandItemSettings ShowExportToExcelButton="True" ShowExportToPdfButton="True" ShowAddNewRecordButton="False" ShowRefreshButton="False"></CommandItemSettings>
 <Columns>
 <telerik:GridBoundColumn DataField="Id" DataType="System.Int32" FilterControlAltText="Filter Id column" HeaderText="Id" ReadOnly="True" SortExpression="Id" UniqueName="Id">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Nombre" FilterControlAltText="Filter Nombre column" HeaderText="Nombre" SortExpression="Nombre" UniqueName="Nombre">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Ruc" FilterControlAltText="Filter Ruc column" HeaderText="Ruc" SortExpression="Ruc" UniqueName="Ruc">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="InfoInstituciones" FilterControlAltText="Filter InfoInstituciones column" HeaderText="InfoInstituciones" SortExpression="InfoInstituciones" UniqueName="InfoInstituciones">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="FechaSri" FilterControlAltText="Filter FechaSri column" HeaderText="FechaSri" SortExpression="FechaSri" UniqueName="FechaSri">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="FechaMunicipio" FilterControlAltText="Filter FechaMunicipio column" HeaderText="FechaMunicipio" SortExpression="FechaMunicipio" UniqueName="FechaMunicipio">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Empresa" FilterControlAltText="Filter Empresa column" HeaderText="Empresa" SortExpression="Empresa" UniqueName="Empresa">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Representante" FilterControlAltText="Filter Representante column" HeaderText="Representante" SortExpression="Representante" UniqueName="Representante">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Conexion" FilterControlAltText="Filter Conexion column" HeaderText="Conexion" SortExpression="Conexion" UniqueName="Conexion">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Direccion" FilterControlAltText="Filter Direccion column" HeaderText="Direccion" SortExpression="Direccion" UniqueName="Direccion">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Telefono" FilterControlAltText="Filter Telefono column" HeaderText="Telefono" SortExpression="Telefono" UniqueName="Telefono">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Correo" FilterControlAltText="Filter Correo column" HeaderText="Correo" SortExpression="Correo" UniqueName="Correo">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Actividad" FilterControlAltText="Filter Actividad column" HeaderText="Actividad" SortExpression="Actividad" UniqueName="Actividad">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="PeriodicidadGeneral" FilterControlAltText="Filter PeriodicidadGeneral column" HeaderText="PeriodicidadGeneral" SortExpression="PeriodicidadGeneral" UniqueName="PeriodicidadGeneral">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="ServiciosPeriodicidadGeneral" FilterControlAltText="Filter ServiciosPeriodicidadGeneral column" HeaderText="ServiciosPeriodicidadGeneral" SortExpression="ServiciosPeriodicidadGeneral" UniqueName="ServiciosPeriodicidadGeneral">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="PeriodicidadPeriodico" FilterControlAltText="Filter PeriodicidadPeriodico column" HeaderText="PeriodicidadPeriodico" SortExpression="PeriodicidadPeriodico" UniqueName="PeriodicidadPeriodico">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="ServiciosPeriodicidadPeriodico" FilterControlAltText="Filter ServiciosPeriodicidadPeriodico column" HeaderText="ServiciosPeriodicidadPeriodico" SortExpression="ServiciosPeriodicidadPeriodico" UniqueName="ServiciosPeriodicidadPeriodico">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="PeriodicidadDevoluciones" FilterControlAltText="Filter PeriodicidadDevoluciones column" HeaderText="PeriodicidadDevoluciones" SortExpression="PeriodicidadDevoluciones" UniqueName="PeriodicidadDevoluciones">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="ServiciosPeriodicidadDevoluciones" FilterControlAltText="Filter ServiciosPeriodicidadDevoluciones column" HeaderText="ServiciosPeriodicidadDevoluciones" SortExpression="ServiciosPeriodicidadDevoluciones" UniqueName="ServiciosPeriodicidadDevoluciones">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Discapapcidad" FilterControlAltText="Filter Discapapcidad column" HeaderText="Discapapcidad" SortExpression="Discapapcidad" UniqueName="Discapapcidad">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="TerceraEdad" FilterControlAltText="Filter TerceraEdad column" HeaderText="TerceraEdad" SortExpression="TerceraEdad" UniqueName="TerceraEdad">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Estado" FilterControlAltText="Filter Estado column" HeaderText="Estado" SortExpression="Estado" UniqueName="Estado">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Origen" FilterControlAltText="Filter Origen column" HeaderText="Origen" SortExpression="Origen" UniqueName="Origen">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="FechaIngreso" FilterControlAltText="Filter FechaIngreso column" HeaderText="FechaIngreso" SortExpression="FechaIngreso" UniqueName="FechaIngreso">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="FechaReferido" FilterControlAltText="Filter FechaReferido column" HeaderText="FechaReferido" SortExpression="FechaReferido" UniqueName="FechaReferido">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="CausaInactividad" FilterControlAltText="Filter CausaInactividad column" HeaderText="CausaInactividad" SortExpression="CausaInactividad" UniqueName="CausaInactividad">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="GestionDevolucion" FilterControlAltText="Filter GestionDevolucion column" HeaderText="GestionDevolucion" SortExpression="GestionDevolucion" UniqueName="GestionDevolucion">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Vendedor1" FilterControlAltText="Filter Vendedor1 column" HeaderText="Vendedor1" SortExpression="Vendedor1" UniqueName="Vendedor1">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Referido" FilterControlAltText="Filter Referido column" HeaderText="Referido" SortExpression="Referido" UniqueName="Referido">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="FechaCaducidad" FilterControlAltText="Filter FechaCaducidad column" HeaderText="FechaCaducidad" SortExpression="FechaCaducidad" UniqueName="FechaCaducidad">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="Observacion" FilterControlAltText="Filter Observacion column" HeaderText="Observacion" SortExpression="Observacion" UniqueName="Observacion">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="EstadoReferido" FilterControlAltText="Filter EstadoReferido column" HeaderText="EstadoReferido" SortExpression="EstadoReferido" UniqueName="EstadoReferido">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="MesIngreso" FilterControlAltText="Filter MesIngreso column" HeaderText="MesIngreso" SortExpression="MesIngreso" UniqueName="MesIngreso">
                                    </telerik:GridBoundColumn>
 <telerik:GridBoundColumn DataField="AñoIngreso" FilterControlAltText="Filter AñoIngreso column" HeaderText="AñoIngreso" SortExpression="AñoIngreso" UniqueName="AñoIngreso">
                                    </telerik:GridBoundColumn>
 <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
 <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                        <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                        <ItemStyle CssClass="ButtonColumn" />
                                    </telerik:GridButtonColumn>
 </Columns>
 </MasterTableView>
 <GroupingSettings CollapseAllTooltip="Collapse all groups"></GroupingSettings>

 <ExportSettings IgnorePaging="true" OpenInNewWindow="true">
 <Pdf PageHeight="210mm" PageWidth="297mm" DefaultFontFamily="Arial Unicode MS"
                                    BorderType="NoBorder" BorderStyle="Thin" BorderColor="White" PageTitle="DESPACHO">
 </Pdf>
 </ExportSettings>

 <FilterMenu RenderMode="Lightweight"></FilterMenu>

 <HeaderContextMenu RenderMode="Lightweight"></HeaderContextMenu>
 </telerik:RadGrid>
                    </td>
                </tr>
            </table>
                </telerik:RadAjaxPanel>
        </div>
    </asp:Content>