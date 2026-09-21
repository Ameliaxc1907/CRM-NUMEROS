<%@ Page Title="" Language="C#" LCID="1033" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GTCLIENTESEDICION.aspx.cs" Inherits="AspxMvc.GestionTributaria.GTCLIENTESEDICION" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content2" ContentPlaceHolderID="head" runat="server">
    <script type="text/javascript">
        function actualizarCamposInstitucion(select, limpiar) {
            var esOtros = select && select.value === "__OTROS__";
            var grupoNombre = document.getElementById("grupoOtraInstitucion");
            var grupoSistema = document.getElementById("grupoSistemaFacturacion");
            var nombre = document.getElementById("<%= txtNomInst.ClientID %>");
            var sistema = document.getElementById("<%= ddlSistemaFacturacion.ClientID %>");

            if (grupoNombre) grupoNombre.style.display = esOtros ? "block" : "none";
            if (grupoSistema) grupoSistema.style.display = esOtros ? "block" : "none";
            if (!nombre || !sistema) return;

            if (esOtros) {
                if (limpiar) {
                    nombre.value = "";
                    sistema.selectedIndex = 0;
                }
                if (limpiar) nombre.focus();
            } else {
                nombre.value = select ? select.value : "";
                sistema.selectedIndex = 0;
            }
        }

        function inicializarCamposInstitucion() {
            var select = document.getElementById("<%= ddlInstitucion.ClientID %>");
            if (select) actualizarCamposInstitucion(select, false);
        }

        function formatearReferidos(texto) {
            return (texto || "").split(" | ").join("\n");
        }
        function agregarReferido(relacionId, nombreId, hiddenId, listaId) {
            var relacion = document.getElementById(relacionId);
            var nombre = document.getElementById(nombreId);
            var hidden = document.getElementById(hiddenId);
            var lista = document.getElementById(listaId);
            if (!nombre || !hidden || !lista) return false;
            var nombreValor = nombre.value.trim();
            if (nombreValor === "") return false;
            var referido = relacion && relacion.value ? (relacion.value + " " + nombreValor).trim() : nombreValor;
            hidden.value = hidden.value.trim() ? hidden.value.trim() + " | " + referido : referido;
            lista.value = formatearReferidos(hidden.value);
            nombre.value = "";
            if (relacion) relacion.selectedIndex = 0;
            return false;
        }
        function sincronizarReferidos(hiddenId, listaId) {
            var hidden = document.getElementById(hiddenId);
            var lista = document.getElementById(listaId);
            if (hidden && lista) lista.value = formatearReferidos(hidden.value);
        }
        function inicializarReferidos() {
            sincronizarReferidos("<%= txtReferidoGT.ClientID %>", "txtReferidosListaNat");
            sincronizarReferidos("<%= txtReferidoGT.ClientID %>", "txtReferidosListaSoc");
        }
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", function () {
                inicializarReferidos();
                inicializarCamposInstitucion();
            });
        } else {
            inicializarReferidos();
            inicializarCamposInstitucion();
        }
        if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                inicializarReferidos();
                inicializarCamposInstitucion();
            });
        }
    </script>
    <style>
        .client-name-uppercase {
            text-transform: uppercase;
        }
    </style>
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

        /* Ajuste para pantallas pequeÃƒÆ’Ã‚Â±as */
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

        .credentials-form-grid {
            display: grid;
            width: 100%;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            column-gap: 20px;
            row-gap: 18px;
            align-items: flex-end;
            padding: 20px 12px 10px;
            box-sizing: border-box;
        }

        .credentials-form-grid > .form-group {
            min-width: 0;
            margin-bottom: 0;
        }

        .credentials-form-grid .input-modern-full {
            box-sizing: border-box;
            height: 42px !important;
            min-height: 42px;
        }

        .credentials-add-action {
            display: flex;
            width: 100%;
            align-items: flex-end;
            justify-content: flex-end;
            align-self: end;
            grid-column: -2 / -1;
            min-height: 42px;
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

        @media (max-width: 1200px) {
            .credentials-form-grid {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }

            .credentials-add-action {
                grid-column: -2 / -1;
                width: 100%;
            }
        }

        @media (max-width: 850px) {
            .service-grid-layout {
                grid-template-columns: 1fr;
            }

            .credentials-form-grid {
                grid-template-columns: 1fr;
            }

            .credentials-add-action {
                grid-column: 1;
            }
        }
    </style>
    <script type="text/javascript">
        function gtCampoConValor(id) {
            var el = document.getElementById(id);
            if (!el) return false;
            if (typeof el.value !== "undefined") return el.value.trim() !== "";
            var input = el.querySelector && el.querySelector("input,select,textarea");
            return input && input.value.trim() !== "";
        }

        function gtAutoAddReady(requiredIds) {
            var ids = requiredIds.split(",");
            for (var i = 0; i < ids.length; i++) {
                if (!gtCampoConValor(ids[i])) return false;
            }
            return true;
        }

        var gtAutoAddPending = {};

        function gtAutoAddKey(buttonId, requiredIds) {
            return buttonId + "|" + requiredIds;
        }

        function gtAutoAddClick(buttonId, requiredIds) {
            if (!gtAutoAddReady(requiredIds)) return;
            var key = gtAutoAddKey(buttonId, requiredIds);
            if (gtAutoAddPending[key]) return;
            gtAutoAddPending[key] = true;
            window.setTimeout(function () { gtAutoAddPending[key] = false; }, 1200);
            var button = document.getElementById(buttonId);
            if (button) button.click();
        }

        function gtAutoAdd(event, buttonId, requiredIds) {
            if (event.key === "Enter") {
                event.preventDefault();
                gtAutoAddClick(buttonId, requiredIds);
                return false;
            }
            if (event.key === "Tab") {
                window.setTimeout(function () { gtAutoAddClick(buttonId, requiredIds); }, 120);
            }
            return true;
        }

        function gtAutoAddEnterOnly(event, buttonId, requiredIds) {
            if (event.key === "Enter") {
                event.preventDefault();
                gtAutoAddClick(buttonId, requiredIds);
                return false;
            }
            return true;
        }

        function gtAutoAddBlur(buttonId, requiredIds) {
            window.setTimeout(function () { gtAutoAddClick(buttonId, requiredIds); }, 120);
        }
    </script>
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
            background: #38a169;
            color: white;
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

        .record-actions-top,
        .record-actions-sticky {
            display: flex;
            justify-content: center;
            align-items: center;
            flex-wrap: wrap;
            gap: 12px;
        }

        .record-actions-top .btn,
        .record-actions-sticky .btn {
            min-height: 44px;
            padding: 12px 22px;
            border-radius: 10px;
            font-weight: 700;
        }

        .icon-action-button,
        .icon-save-button {
            width: 44px !important;
            height: 44px !important;
            padding: 8px;
            border-radius: 10px;
            border: 1px solid #dbe4ee;
            background: #f8fafc;
            box-shadow: 0 6px 14px rgba(15, 23, 42, 0.08);
            box-sizing: border-box;
            transition: transform 0.2s ease, box-shadow 0.2s ease, background 0.2s ease;
        }

        .icon-save-button {
            width: 54px !important;
            height: 54px !important;
            padding: 10px;
            background: #e6eef3;
        }

        .icon-action-button:hover,
        .icon-save-button:hover {
            transform: translateY(-1px);
            box-shadow: 0 10px 20px rgba(15, 23, 42, 0.12);
            background: #eef4f8;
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
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <%--  <asp:SqlDataSource ID="SqlProdEmp" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT sec, idCliente, Institucion, NombreUsuario, Password FROM CLIENTEPASSWORD where idCliente = @idCli">
                            <SelectParameters>
                                <asp:ControlParameter ControlID="lblIdCliente" DefaultValue="0" Name="idCli" PropertyName="Text" />
                            </SelectParameters>
                        </asp:SqlDataSource>--%>
    <script type="text/javascript">
        function validar() {
            var number = document.getElementById('ContentPlaceHolder1_txtNIdent').value;
            var cedula = number.substring(0, 10); //form.cedula.value;
            array = cedula.split("");
            num = array.length;
            if (num >= 10) {
                //if (num == 10) {
                total = 0;
                digito = (array[9] * 1);
                for (i = 0; i < (num - 1); i++) {
                    mult = 0;
                    if ((i % 2) != 0) {
                        total = total + (array[i] * 1);
                    }
                    else {
                        mult = array[i] * 2;
                        if (mult > 9)
                            total = total + (mult - 9);
                        else
                            total = total + mult;
                    }
                }
                decena = total / 10;
                decena = Math.floor(decena);
                decena = (decena + 1) * 10;
                final = (decena - total);
                if ((final == 10 && digito == 0) || (final == digito)) {
                    if (number.length == 10) {
                        return true;
                    }
                }
                else {
            alert("Verifique que la cedula o RUC sea correcto, de ser asi continue con el proceso.");
                    //document.getElementById('MainContent_txtTIdentificacion').value = '';
                    //document.getElementById('MainContent_txtDireccionC').focus();
                    return false;
                }


                // }

                var dto = number.length;
                var valor;
                var acu = 0;
                for (var i = 0; i < dto; i++) {
                    valor = number.substring(i, i + 1);
                    if (valor == 0 || valor == 1 || valor == 2 || valor == 3 || valor == 4 || valor == 5 || valor == 6 || valor == 7 || valor == 8 || valor == 9) {
                        acu = acu + 1;
                    }
                }
                if (acu == dto) {
                    while (number.substring(10, 13) != "001") {
                        //alert('Los tres ÃƒÆ’Ã‚Âºltimos dÃƒÆ’Ã‚Â­gitos no tienen el cÃƒÆ’Ã‚Â³digo del RUC 001.');
            alert('Verifique que la cedula o RUC sea correcto, de ser asi continue con el proceso.');
                        //document.getElementById('MainContent_txtTIdentificacion').value = '';
                        //document.getElementById('MainContent_txtDireccionC').focus();
                        return false;
                    }
                    while (number.substring(0, 2) > 24) {
                        //alert('Los dos primeros dÃƒÆ’Ã‚Â­gitos no pueden ser mayores a 24.');
                        alert('RUC incorrecto');
                        //document.getElementById('MainContent_txtTIdentificacion').value = '';
                        //document.getElementById('MainContent_txtDireccionC').focus();
                        return false;
                    }

                }
            }
            else {
            alert("Verifique que la cedula o RUC sea correcto, de ser asi continue con el proceso.");
                //document.getElementById('MainContent_txtTIdentificacion').value = '';
                //document.getElementById('MainContent_txtDireccionC').focus();
                return false;
            }
        }
    </script>

    <%--<script>
        function validarNro(e) {
            var key;
            if (window.event) // IE
            {
                key = e.keyCode;
            }
            else if (e.which) // Netscape/Firefox/Opera
            {
                key = e.which;
            }

            if (key < 48 || key > 57) {
                if (key == 46 || key == 8) // Detectar . (punto) y backspace (retroceso)
                { return true; }
                else
                { return false; }
            }
            return true;
        }
</script>--%>
    <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
        <ContentTemplate>
            <div class="commercial-workflow crm-reference-layout commercial-workflow--clients commercial-page commercial-page--clients commercial-client-edit" style="width: 95%; margin: 0 auto; font-size: 13px; background-color: white">
                <div class="header-minimalist crm-page-header">
                    <div class="header-content">
                        <nav class="commercial-breadcrumb crm-page-kicker" aria-label="Ruta de navegaci&oacute;n">
                            <span>Comercial</span>
                            <span aria-hidden="true">/</span>
                            <span aria-current="page">Editar cliente</span>
                        </nav>
                        <span class="header-subtitle">Administracion de Clientes</span>
                        <h1 id="client-edit-title" class="main-title">Editar Cliente</h1>
                        <p class="commercial-page-description crm-page-description">Busca un cliente y actualiza su informaci&oacute;n, contactos, credenciales y servicios.</p>
                    </div>
                </div>
                <div class="record-actions-top commercial-action-bar crm-action-bar" role="group" aria-label="Acciones del cliente seleccionado">
                    <asp:Button ID="btnGuardarSuperior" runat="server" Text="Guardar cambios" CssClass="btn btn-primary" OnClick="btnGuardarSuperior_Click" />
                    <asp:HyperLink ID="lnkAccionVentaSuperior" runat="server" Text="Crear venta" CssClass="btn btn-primary"></asp:HyperLink>
                    <asp:HyperLink ID="lnkAccionCotizacionSuperior" runat="server" Text="Crear cotizacion" CssClass="btn btn-primary"></asp:HyperLink>
                </div>
                <div class="crm-stage-flow commercial-stepper crm-stepper" role="list" aria-label="Etapas de la edici&oacute;n del cliente">
                    <div class="crm-stage-item commercial-step is-active" role="listitem" aria-current="step"><strong>1 Selecci&oacute;n</strong><span>Buscar cliente</span></div>
                    <div class="crm-stage-item commercial-step" role="listitem"><strong>2 Informaci&oacute;n</strong><span>Datos comerciales</span></div>
                    <div class="crm-stage-item commercial-step" role="listitem"><strong>3 Contacto</strong><span>Persona o sociedad</span></div>
                    <div class="crm-stage-item commercial-step" role="listitem"><strong>4 Servicios</strong><span>Historial y contratos</span></div>
                </div>
                <div class="main-container-modern commercial-section commercial-section--selection crm-section" data-commercial-section="seleccion">
                    <div class="main-card-service commercial-section-card crm-section-body">
                        <div class="section-header-modern commercial-section-header crm-section-header">
                            <h3>DATOS DE SELECCION</h3>
                        </div>

                        <div class="service-grid-layout crm-form-grid">
                            <div class="form-group">
                                <label class="label-modern">Buscar por:</label>
                                <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbx_opcion_SelectedIndexChanged" CssClass="input-modern-full">
                                    <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                    <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label class="label-modern">Buscar Cliente Existente:</label>
                                <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" AutoPostBack="True" AllowCustomEntry="False" InputType="Token" OnClientEntryAdding="commercialSingleClientEntryAdding" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Escriba nombre del cliente..." OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Width="100%" DropDownWidth="300px">
                                </telerik:RadAutoCompleteBox>

                                <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>

                                <div style="display: none;">
                                    <span class="text-help">ID Interno: </span>
                                    <asp:Label ID="lblIdCliente" runat="server" Text="0"></asp:Label>
                                </div>
                            </div>


                            <div class="form-group">
                                <label class="label-modern">Tipo Cliente:</label>
                                <asp:DropDownList ID="cbxTCliente" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbxTCliente_SelectedIndexChanged" CssClass="input-modern-full">
                                </asp:DropDownList>
                            </div>
                        </div>
                    </div>
                </div>

                <div style="display: block;">
                  <div class="crm-main-column">
                <asp:Panel ID="Panel1" runat="server" CssClass="commercial-client-form">
                    <div class="main-container-modern commercial-section commercial-section--general crm-section" data-commercial-section="informacion-general">
                        <div class="main-card-service commercial-section-card crm-section-body">
                            <div class="section-header-modern commercial-section-header crm-section-header">
                                <h3>INFORMACION GENERAL</h3>
                            </div>

                            <div class="service-grid-layout crm-form-grid" style="grid-template-columns: repeat(3, 1fr);">

                                <div class="form-group">
                                    <label class="label-modern">Fecha Ingreso:</label>
                                    <telerik:RadDatePicker ID="txtFechaIngreso" runat="server" Width="100%"></telerik:RadDatePicker>
                                </div>

                                  <div class="form-group">
                                        <label class="label-modern">Estado:</label>
                                        <asp:DropDownList ID="cbxEstado" runat="server" CssClass="input-modern-full" AutoPostBack="true" OnSelectedIndexChanged="cbxEstado_SelectedIndexChanged">
                                            <asp:ListItem Value="A">Activo</asp:ListItem>
                                            <asp:ListItem Value="I">Inactivo</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>

                                    <div class="form-group">
                                       <asp:Label ID="lblInactividad" runat="server" Text="Causa de Inactividad:" Visible ="false" style="color: #4a5568;font-size:0.8rem"></asp:Label>  
                                        &nbsp;<asp:DropDownList ID="ddlCausaInac" runat="server" CssClass="input-modern-full" Visible ="false"></asp:DropDownList>
                                    </div>

                                <div class="form-group">
                                    <label class="label-modern">Canal:</label>
                                    <asp:DropDownList ID="ddlCanal" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlCanal_SelectedIndexChanged"></asp:DropDownList>
                                </div>

                                <div class="form-group">
                                    <label class="label-modern">Grupo:</label>
                                    <asp:DropDownList ID="txtGrupo" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                </div>

                                <div class="form-group">
                                    <label class="label-modern">Vendedor Inicial:</label>
                                    <asp:DropDownList ID="cbxVendedor" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                </div>

                                <div class="form-group">
                                    <asp:Label ID="tipoRef" runat="server" Text="Tipo Referido" Visible="False" CssClass="label-modern"></asp:Label>
                                    <asp:DropDownList ID="ddltipoRef" runat="server" Visible="False" CssClass="input-modern-full">
                                        <asp:ListItem>AMISTAD</asp:ListItem>
                                        <asp:ListItem>FAMILIAR</asp:ListItem>
                                    </asp:DropDownList>
                                </div>

                                <div class="form-group">
                                    <asp:Label ID="Referido" runat="server" Text="Referido:" Visible="False" CssClass="label-modern"></asp:Label>
                                        <asp:TextBox ID="txtReferidoGT" runat="server" CssClass="input-modern-full" Style="display: none;"></asp:TextBox>
                                </div>

                                <div class="form-group">
                                    <div style="display: flex; flex-direction: column; gap: 10px;">
                                        <div>
                                            <asp:Label ID="lblReferidoFecIng" runat="server" Text="F. Ingreso Referido:" Visible="False" CssClass="label-modern"></asp:Label>
                                            <telerik:RadDatePicker ID="txtFechaReferido" runat="server" Visible="False" AutoPostBack="True" OnSelectedDateChanged="txtFechaCaducidad_SelectedDateChanged"></telerik:RadDatePicker>
                                            <asp:Label ID="lblIngReferido" runat="server" ForeColor="Red" Font-Size="XX-Small"></asp:Label>
                                        </div>
                                        <div>
                                            <asp:Label ID="fecCad" runat="server" Text="F. Caducidad Referido:" Visible="False" CssClass="label-modern"></asp:Label>
                                            <telerik:RadDatePicker ID="txtFechaCaducidad" runat="server" Visible="False" AutoPostBack="True" OnSelectedDateChanged="txtFechaCaducidad_SelectedDateChanged"></telerik:RadDatePicker>
                                            <asp:Label ID="lblCaducidad" runat="server" ForeColor="Red" Font-Size="XX-Small"></asp:Label>
                                        </div>
                                    </div>
                                </div>

                                <%-- <div class="form-group">
                                <label class="label-modern">Tipo Cliente:</label>
                                <asp:Label ID="lblTipoCliente" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
                            </div>--%>

                                <div class="form-group">
                                    <label class="label-modern">Punto de Venta:</label>
                                    <asp:DropDownList ID="cbxOrigen" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                </div>

                                <div class="form-group">
                                    <label class="label-modern">Ejecutivo de Cuenta:</label>
                                    <asp:DropDownList ID="ddlEjecutivoCuenta" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                </div>

                                <div style="grid-column: 1 / -1; display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 20px; display: none">

                                    <div class="form-group">
                                        <asp:DropDownList ID="ddlDevolucion1" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <asp:TextBox ID="txtTarifaDevIva1" runat="server" Visible="False" CssClass="input-modern-full" placeholder="Tarifa IVA 1"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <telerik:RadDatePicker ID="txtFechaDevIva1" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                    </div>

                                    <div class="form-group">
                                        <asp:DropDownList ID="ddlContabilidad" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <asp:TextBox ID="txtTarifaConta" runat="server" Visible="False" CssClass="input-modern-full" placeholder="Tarifa Conta"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <telerik:RadDatePicker ID="txtFechaConta" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                    </div>

                                    <div class="form-group">
                                        <asp:DropDownList ID="ddlDevolucion2" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <asp:TextBox ID="txtTarifaDevIva2" runat="server" Visible="False" CssClass="input-modern-full" placeholder="Tarifa IVA 2"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <telerik:RadDatePicker ID="txtFechaDevIva2" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                    </div>

                                    <div class="form-group">
                                        <asp:DropDownList ID="ddlIngEgr" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <asp:TextBox ID="txtTarifaIngEgr" runat="server" Visible="False" CssClass="input-modern-full" placeholder="Tarifa Ing/Egr"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <telerik:RadDatePicker ID="txtFechaIngEgr" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                    </div>

                                    <div class="form-group">
                                        <asp:DropDownList ID="ddlNomina" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <asp:TextBox ID="txtTarifaNomina" runat="server" Visible="False" CssClass="input-modern-full" placeholder="Tarifa Nomina"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <telerik:RadDatePicker ID="txtFechaNomina" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                </div>

                                <div class="form-group crm-field-wide" style="grid-column: 1 / -1;">
                                    <label class="label-modern">Observaciones:</label>
                                    <asp:TextBox ID="txtObservacion" runat="server" Width="100%" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                </div>

                            </div>
                        </div>
                    </div>
                    <asp:Panel ID="Panel4" runat="server" Visible="False" CssClass="commercial-client-variant commercial-client-variant--natural">
                        <div class="main-container-modern commercial-section commercial-section--natural crm-section" data-commercial-section="persona-natural">
                            <div class="main-card-service commercial-section-card crm-section-body">
                                <div class="section-header-modern commercial-section-header crm-section-header">
                                    <h3>PERSONA NATURAL</h3>
                                </div>

                                <div class="service-grid-layout crm-form-grid" style="grid-template-columns: repeat(4, 1fr);">

                                    <div class="form-group">
                                        <label class="label-modern">Tipo Identificacion:</label>
                                        <asp:DropDownList ID="cbxTIdentNat" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Numero ID:</label>
                                        <asp:TextBox ID="txtNIdentNat" runat="server" AutoPostBack="True" CssClass="input-modern-full" MaxLength="13" OnTextChanged="txtNIdentNat_TextChanged"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Fecha Declaracion SRI:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionSRINat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Fecha Declaracion Municipio:</label>
                                        <asp:TextBox ID="txtFechaDeclaracionMunicipioNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                    </div>

                                    <div style="grid-column: 1 / -1; margin-top: -10px;">
                                        <asp:Label ID="lblNombre" runat="server" ForeColor="Red" Font-Size="Small"></asp:Label>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Apellido Paterno:</label>
                                        <asp:TextBox ID="txtApellidoP" runat="server" CssClass="input-modern-full client-name-uppercase" oninput="this.value=this.value.toLocaleUpperCase('es-EC');"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Apellido Materno:</label>
                                        <asp:TextBox ID="txtApellidoM" runat="server" CssClass="input-modern-full client-name-uppercase" oninput="this.value=this.value.toLocaleUpperCase('es-EC');"></asp:TextBox>
                                        <asp:TextBox ID="txtNombre" runat="server" Visible="False" CssClass="input-modern-full"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Fecha Nacimiento:</label>
                                        <telerik:RadDatePicker ID="txtFechaNac" runat="server" Width="100%" AutoPostBack="True" Culture="es-ES" OnSelectedDateChanged="txtFechaNac_SelectedDateChanged" FocusedDate="1910-01-01" MinDate="1910-01-01">
                                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy" MinDate="01/01/1910 0:00:00"></DateInput>
                                        </telerik:RadDatePicker>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Tercera Edad:</label>
                                        <div style="display: flex; align-items: center; gap: 10px;">
                                            <asp:Label ID="lblTerceraEdad" runat="server" ForeColor="#0066FF" Font-Bold="true"></asp:Label>
                                            <asp:Label ID="lblEdad" runat="server" Visible="False" Font-Size="XX-Small"></asp:Label>
                                        </div>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Primer Nombre:</label>
                                        <asp:TextBox ID="txtNombre1" runat="server" CssClass="input-modern-full client-name-uppercase" oninput="this.value=this.value.toLocaleUpperCase('es-EC');"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Segundo Nombre:</label>
                                        <asp:TextBox ID="txtNombre2" runat="server" CssClass="input-modern-full client-name-uppercase" oninput="this.value=this.value.toLocaleUpperCase('es-EC');"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Parentesco del referido:</label>
                                        <asp:DropDownList ID="ddlReferenciaRelacionNat" runat="server" CssClass="input-modern-full">
                                            <asp:ListItem Value="">ninguno</asp:ListItem>
                                            <asp:ListItem Value="hija de">hija de</asp:ListItem>
                                            <asp:ListItem Value="hijo de">hijo de</asp:ListItem>
                                            <asp:ListItem Value="sobrina de">sobrina de</asp:ListItem>
                                            <asp:ListItem Value="sobrino de">sobrino de</asp:ListItem>
                                            <asp:ListItem Value="padre de">padre de</asp:ListItem>
                                            <asp:ListItem Value="madre de">madre de</asp:ListItem>
                                            <asp:ListItem Value="hermana de">hermana de</asp:ListItem>
                                            <asp:ListItem Value="hermano de">hermano de</asp:ListItem>
                                            <asp:ListItem Value="tia de">tia de</asp:ListItem>
                                            <asp:ListItem Value="tio de">tio de</asp:ListItem>
                                            <asp:ListItem Value="prima de">prima de</asp:ListItem>
                                            <asp:ListItem Value="primo de">primo de</asp:ListItem>
                                            <asp:ListItem Value="abuela de">abuela de</asp:ListItem>
                                            <asp:ListItem Value="abuelo de">abuelo de</asp:ListItem>
                                            <asp:ListItem Value="nieta de">nieta de</asp:ListItem>
                                            <asp:ListItem Value="nieto de">nieto de</asp:ListItem>
                                            <asp:ListItem Value="esposa de">esposa de</asp:ListItem>
                                            <asp:ListItem Value="esposo de">esposo de</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Nombre del referido:</label>
                                        <div style="display: flex; gap: 6px; align-items: center;">
                                            <asp:TextBox ID="txtReferenciaNombreNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            <button type="button" class="icon-action-button commercial-add-referido" style="width: 30px; height: 30px;" aria-label="Agregar referido de persona natural" title="Agregar referido" onclick="return agregarReferido('<%= ddlReferenciaRelacionNat.ClientID %>', '<%= txtReferenciaNombreNat.ClientID %>', '<%= txtReferidoGT.ClientID %>', 'txtReferidosListaNat');">+</button>
                                        </div>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Referidos agregados:</label>
                                        <textarea id="txtReferidosListaNat" class="input-modern-full textarea-style" rows="3" readonly="readonly"></textarea>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Discapacidad:</label>
                                        <asp:DropDownList ID="ddlDiscapacidad" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlDiscapacidad_SelectedIndexChanged">
                                            <asp:ListItem>NO</asp:ListItem>
                                            <asp:ListItem>SI</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>

                                    <div class="form-group">
                                        <asp:Label ID="lblPorcDis" runat="server" Text="Porcentaje discapacidad" Visible="False" CssClass="label-modern"></asp:Label>
                                        <asp:TextBox ID="txtPorcDiscapacidad" runat="server" Visible="False" CssClass="input-modern-full"></asp:TextBox>
                                    </div>

                                    <div class="form-group" style="grid-column: 1 / span 1;">
                                        <label class="label-modern">Correo Electronico:</label>
                                        <div style="display: flex; gap: 5px; margin-bottom: 5px;">
                                            <asp:TextBox ID="txtCorreoNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            <asp:ImageButton ID="btnCorreo" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnCorreo_Click" CssClass="icon-action-button" AlternateText="Agregar correo electr&oacute;nico" ToolTip="Agregar correo electr&oacute;nico" />
                                        </div>
                                        <div class="grid-container-modern">
                                            <telerik:RadGrid ID="rdgCorreo" runat="server" OnItemCommand="rdgCorreo_ItemCommand" ShowHeader="false" Skin="Metro">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>
                                    </div>

                                    <div class="form-group" style="grid-column: 2 / span 1;">
                                        <label class="label-modern">Telefono Fijo:</label>
                                        <div style="display: flex; gap: 5px; margin-bottom: 5px;">
                                            <asp:TextBox ID="txtTelfCNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            <asp:ImageButton ID="btnTelfFijo" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnTelfFijo_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono fijo" ToolTip="Agregar tel&eacute;fono fijo" />
                                        </div>
                                        <div class="grid-container-modern">
                                            <telerik:RadGrid ID="rdgTelfFijo" runat="server" OnItemCommand="rdgTelfFijo_ItemCommand" ShowHeader="false" Skin="Metro">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>
                                    </div>

                                    <div class="form-group" style="grid-column: 3 / span 1;">
                                        <label class="label-modern">Telefono Movil:</label>
                                        <div style="display: flex; gap: 5px; margin-bottom: 5px;">
                                            <asp:TextBox ID="txtMovilNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            <asp:ImageButton ID="btnTelfMovil" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnTelfMovil_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono m&oacute;vil" ToolTip="Agregar tel&eacute;fono m&oacute;vil" />
                                        </div>
                                        <div class="grid-container-modern">
                                            <telerik:RadGrid ID="rdgTelfMovil" runat="server" OnItemCommand="rdgTelfMovil_ItemCommand" ShowHeader="false" Skin="Metro">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>
                                    </div>

                                    <div class="form-group crm-field-wide" style="grid-column: 1 / -1;">
                                        <label class="label-modern">Direccion:</label>
                                        <asp:TextBox ID="txtDireccionNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Regimen:</label>
                                        <asp:DropDownList ID="ddlRegimenNat" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>

                                    <div class="form-group crm-field-wide" style="grid-column: 2 / span 3;">
                                        <label class="label-modern">Actividad Economica:</label>
                                        <asp:CheckBoxList ID="chkActividades" runat="server" RepeatColumns="6" Visible="False" CssClass="checkboxlist-style"></asp:CheckBoxList>
                                        <asp:TextBox ID="txtActividadNat" runat="server" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>

                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="Panel3" runat="server" Visible="False" CssClass="commercial-client-variant commercial-client-variant--company">
                        <div class="main-container-modern commercial-section commercial-section--company crm-section" data-commercial-section="sociedad">
                            <div class="main-card-service commercial-section-card crm-section-body">
                                <div class="section-header-modern commercial-section-header crm-section-header">
                                    <h3>SOCIEDADES</h3>
                                </div>

                                <div class="service-grid-layout crm-form-grid">
                                    <div>
                                        <div class="form-group">
                                            <label class="label-modern">Tipo Identificacion</label>
                                            <asp:DropDownList ID="ddlTipoIdSoc" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Numero ID</label>
                                            <asp:TextBox ID="txtNumIdSoc" runat="server" AutoPostBack="True" CssClass="input-modern-full" MaxLength="13" OnTextChanged="txtNumIdSoc_TextChanged"></asp:TextBox>
                                        </div>
                                    </div>

                                    <div class="price-summary-card">
                                        <div class="price-row">
                                            <span class="label-modern">SRI - Fecha Declaracion</span>
                                            <asp:Label ID="lblFechaDecSoc" runat="server" Font-Bold="true"></asp:Label>
                                        </div>
                                        <div class="price-row">
                                            <span class="label-modern">Municipio</span>
                                            <asp:Label ID="lblFechaMunSoc" runat="server" Font-Bold="true"></asp:Label>
                                        </div>
                                    </div>
                                </div>

                                <div style="padding: 0 25px 25px 25px;">
                                    <div class="form-group">
                                        <label class="label-modern">Razon Social</label>
                                        <asp:TextBox ID="txtRazonSocialSoc" runat="server" CssClass="input-modern-full client-name-uppercase" oninput="this.value=this.value.toLocaleUpperCase('es-EC');"></asp:TextBox>
                                    </div>

                                    <div class="row-grid" style="grid-template-columns: 1fr 2fr;">
                                        <div class="form-group">
                                            <label class="label-modern">Parentesco del referido</label>
                                            <asp:DropDownList ID="ddlReferenciaRelacionSoc" runat="server" CssClass="input-modern-full">
                                                <asp:ListItem Value="">ninguno</asp:ListItem>
                                                <asp:ListItem Value="hija de">hija de</asp:ListItem>
                                                <asp:ListItem Value="hijo de">hijo de</asp:ListItem>
                                                <asp:ListItem Value="sobrina de">sobrina de</asp:ListItem>
                                                <asp:ListItem Value="sobrino de">sobrino de</asp:ListItem>
                                                <asp:ListItem Value="padre de">padre de</asp:ListItem>
                                                <asp:ListItem Value="madre de">madre de</asp:ListItem>
                                                <asp:ListItem Value="hermana de">hermana de</asp:ListItem>
                                                <asp:ListItem Value="hermano de">hermano de</asp:ListItem>
                                                <asp:ListItem Value="tia de">tia de</asp:ListItem>
                                                <asp:ListItem Value="tio de">tio de</asp:ListItem>
                                                <asp:ListItem Value="prima de">prima de</asp:ListItem>
                                                <asp:ListItem Value="primo de">primo de</asp:ListItem>
                                                <asp:ListItem Value="abuela de">abuela de</asp:ListItem>
                                                <asp:ListItem Value="abuelo de">abuelo de</asp:ListItem>
                                                <asp:ListItem Value="nieta de">nieta de</asp:ListItem>
                                                <asp:ListItem Value="nieto de">nieto de</asp:ListItem>
                                                <asp:ListItem Value="esposa de">esposa de</asp:ListItem>
                                                <asp:ListItem Value="esposo de">esposo de</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Nombre del referido</label>
                                            <div style="display: flex; gap: 6px; align-items: center;">
                                                <asp:TextBox ID="txtReferenciaNombreSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                                <button type="button" class="icon-action-button commercial-add-referido" style="width: 30px; height: 30px;" aria-label="Agregar referido de sociedad" title="Agregar referido" onclick="return agregarReferido('<%= ddlReferenciaRelacionSoc.ClientID %>', '<%= txtReferenciaNombreSoc.ClientID %>', '<%= txtReferidoGT.ClientID %>', 'txtReferidosListaSoc');">+</button>
                                            </div>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Referidos agregados</label>
                                            <textarea id="txtReferidosListaSoc" class="input-modern-full textarea-style" rows="3" readonly="readonly"></textarea>
                                        </div>
                                    </div>

                                    <div class="row-grid" style="grid-template-columns: 1fr 2fr;">
                                        <div class="form-group">
                                            <label class="label-modern">Regimen</label>
                                            <asp:DropDownList ID="ddlRegimenSoc" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Actividad Economica</label>
                                            <asp:CheckBoxList ID="chkActividad" runat="server" RepeatColumns="6" Visible="false"></asp:CheckBoxList>
                                            <asp:TextBox ID="txtActividadSoc" runat="server" TextMode="MultiLine" CssClass="input-modern-full textarea-style" Height="50px"></asp:TextBox>
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div class="main-card-service commercial-section-card crm-section-body commercial-section-card--contacts" data-commercial-section="contactos">
                                <div class="section-header-modern commercial-section-header crm-section-header">
                                    <h3>CONTACTOS</h3>
                                </div>

                                <div class="service-grid-layout crm-form-grid">
                                    <div>
                                        <div class="form-group">
                                            <label class="label-modern">Persona de Contacto</label>
                                            <asp:TextBox ID="txtPersonaContactoSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Cargo</label>
                                            <asp:TextBox ID="txtCargoSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                        </div>
                                        <div class="form-group">
                                            <label class="label-modern">Direccion</label>
                                            <asp:TextBox ID="txtDireccionSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                        </div>
                                    </div>

                                    <div>
                                        <div class="form-group">
                                            <label class="label-modern">Correo Electronico</label>
                                            <div class="flex-row-wrap" style="margin-bottom: 5px;">
                                                <asp:TextBox ID="txtEmailSoc" runat="server" CssClass="input-modern-mid" Style="flex: 1"></asp:TextBox>
                                                <asp:ImageButton ID="btnCorreo0" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnCorreo0_Click" CssClass="icon-action-button" AlternateText="Agregar correo del contacto" ToolTip="Agregar correo del contacto" />
                                            </div>
                                            <telerik:RadGrid ID="rdgCorreo0" runat="server" OnItemCommand="rdgCorreo0_ItemCommand" ShowHeader="false" CssClass="modern-radgrid">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Telefono Fijo</label>
                                            <div class="flex-row-wrap" style="margin-bottom: 5px;">
                                                <asp:TextBox ID="txtTelefonoSoc" runat="server" CssClass="input-modern-mid" Style="flex: 1"></asp:TextBox>
                                                <asp:ImageButton ID="btnTelfFijo0" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnTelfFijo0_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono fijo del contacto" ToolTip="Agregar tel&eacute;fono fijo del contacto" />
                                            </div>
                                            <telerik:RadGrid ID="rdgTelfFijo0" runat="server" OnItemCommand="rdgTelfFijo0_ItemCommand" ShowHeader="false" CssClass="modern-radgrid">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Telefono Movil</label>
                                            <div class="flex-row-wrap" style="margin-bottom: 5px;">
                                                <asp:TextBox ID="txtMovilSoc" runat="server" CssClass="input-modern-mid" Style="flex: 1"></asp:TextBox>
                                                <asp:ImageButton ID="btnTelfMovil0" runat="server" ImageUrl="~/imagenes/agregar.png" OnClick="btnTelfMovil0_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono m&oacute;vil del contacto" ToolTip="Agregar tel&eacute;fono m&oacute;vil del contacto" />
                                            </div>
                                            <telerik:RadGrid ID="rdgTelfMovil0" runat="server" OnItemCommand="rdgTelfMovil0_ItemCommand" ShowHeader="false" CssClass="modern-radgrid">
                                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                    <Columns>
                                                        <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                        <telerik:GridBoundColumn DataField="descripcion" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                    </Columns>
                                                </MasterTableView>
                                            </telerik:RadGrid>
                                        </div>
                                    </div>
                                </div>

                                <div style="text-align: center; padding: 20px; border-top: 1px solid #f1f5f9;">
                                    <asp:Label ID="lblIdContacto" runat="server" Visible="False"></asp:Label>
                                    <asp:ImageButton ID="ImageButton2" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="btnAgregar0_Click" CssClass="icon-action-button" AlternateText="Agregar contacto" ToolTip="Agregar contacto" />
                                </div>
                            </div>

                            <div class="summary-container-modern">
                                <div class="section-divider-center">
                                    <span>Listado General de Contactos</span>
                                </div>
                                <div class="grid-box crm-scroll-region">
                                    <telerik:RadGrid ID="RadGrid3" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" OnItemCommand="RadGrid3_ItemCommand" PageSize="5" CssClass="modern-radgrid" Width="100%">
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="nombre" HeaderText="Nombre" SortExpression="nombre" UniqueName="nombre"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="cargo" HeaderText="Cargo" SortExpression="cargo" UniqueName="cargo"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="email" HeaderText="Email" SortExpression="email" UniqueName="email"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="telefono" HeaderText="Telefono" SortExpression="telefono" UniqueName="telefono"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="movil" HeaderText="Movil" SortExpression="movil" UniqueName="movil"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="direccion" HeaderText="Direccion" SortExpression="direccion" UniqueName="direccion"></telerik:GridBoundColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar"></telerik:GridButtonColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="Panel2" runat="server" CssClass="commercial-client-related commercial-client-related--credentials">
                        <div id="seccion-credenciales" class="main-container-modern commercial-section commercial-section--credentials crm-section" data-commercial-section="credenciales">
                            <div class="main-card-service commercial-section-card crm-section-body" style="margin-top: 20px;">
                                <div class="section-header-modern commercial-section-header crm-section-header">
                                    <h3 class="label label-info" style="font-size: 14px">ACCESOS Y CREDENCIALES</h3>
                                </div>

                                <div style="padding: 20px;">
                                    <div class="credentials-form-grid">

                                        <div class="form-group">
                                            <label class="label-modern">Institución / Empresa:</label>
                                            <asp:DropDownList ID="ddlInstitucion" runat="server" CssClass="input-modern-full" Width="100%" onchange="actualizarCamposInstitucion(this, true);">
                                                <asp:ListItem Value="">Seleccione institución / empresa</asp:ListItem>
                                                <asp:ListItem Value="IESS Patronal">IESS Patronal</asp:ListItem>
                                                <asp:ListItem Value="IESS Domestico">IESS Domestico</asp:ListItem>
                                                <asp:ListItem Value="Servicio de Rentas Internas (SRI)">Servicio de Rentas Internas (SRI)</asp:ListItem>
                                                <asp:ListItem Value="Municipio del DMQ">Municipio del DMQ</asp:ListItem>
                                                <asp:ListItem Value="Superintendencia de Compañias">Superintendencia de Compañias</asp:ListItem>
                                                <asp:ListItem Value="Salarios en Linea">Salarios en Linea</asp:ListItem>
                                                <asp:ListItem Value="Ministerio de trabajo">Ministerio de trabajo</asp:ListItem>
                                                <asp:ListItem Value="__OTROS__">Otros</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div id="grupoOtraInstitucion" class="form-group" style="display:none;">
                                            <label class="label-modern">Nombre de la institución</label>
                                            <asp:TextBox ID="txtNomInst" runat="server" CssClass="input-modern-full" Width="100%" placeholder="Escriba la institución"></asp:TextBox>
                                        </div>

                                        <div id="grupoSistemaFacturacion" class="form-group" style="display:none;">
                                            <label class="label-modern">Sistema de facturación</label>
                                            <asp:DropDownList ID="ddlSistemaFacturacion" runat="server" CssClass="input-modern-full" Width="100%">
                                                <asp:ListItem Value="">Seleccione un sistema</asp:ListItem>
                                                <asp:ListItem Value="Iconta">Iconta</asp:ListItem>
                                                <asp:ListItem Value="Contifico">Contifico</asp:ListItem>
                                                <asp:ListItem Value="Perseo">Perseo</asp:ListItem>
                                                <asp:ListItem Value="Fenix">Fenix</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Usuario:</label>
                                            <asp:TextBox ID="txtUsuario" runat="server" CssClass="input-modern-full" Height="20px" Width="100%"></asp:TextBox>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Usuario Adicional:</label>
                                            <asp:TextBox ID="txtAdicional" runat="server" CssClass="input-modern-full" MaxLength="50" Width="100%"></asp:TextBox>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Datos adicionales:</label>
                                            <asp:TextBox ID="txtDatosAdicionales" runat="server" CssClass="input-modern-full" MaxLength="100" Width="100%"></asp:TextBox>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Contrasena:</label>
                                            <asp:TextBox ID="txtContrasena" runat="server" CssClass="input-modern-full" Width="100%"></asp:TextBox>
                                        </div>

                                        <div class="credentials-add-action">
                                            <asp:ImageButton ID="ImageButton3" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="ImageButton3_Click" CssClass="icon-action-button" AlternateText="Agregar credencial" ToolTip="Agregar credencial" />
                                        </div>
                                    </div>

                                    <div style="text-align: center;">
                                        <asp:Label ID="lblIdClaves" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="Label1" runat="server" Text="Categoria::" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="ddlServicio" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" Visible="False" Width="220px">
                                        </asp:DropDownList>
                                    </div>

                                    <div class="grid-box crm-scroll-region" style="margin-top: 20px;">
                                        <telerik:RadGrid ID="RadGrid2" runat="server" Culture="es-ES" OnItemCommand="RadGrid2_ItemCommand" AllowPaging="True" AllowSorting="True" PageSize="5" CssClass="modern-radgrid">
                                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                <Columns>
                                                    <telerik:GridBoundColumn Display="false" DataField="sec" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="institucion" FilterControlAltText="Filter institucion column" HeaderText="Institucion" SortExpression="institucion" UniqueName="institucion">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="nombreusuario" FilterControlAltText="Filter nombreusuario column" HeaderText="Nombre de Usuario" SortExpression="nombreusuario" UniqueName="nombreusuario">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="adicional" FilterControlAltText="Filter adicional column" HeaderText="Adicional" SortExpression="adicional" UniqueName="adicional">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="datosadicionales" FilterControlAltText="Filter datosadicionales column" HeaderText="Datos adicionales" SortExpression="datosadicionales" UniqueName="datosadicionales">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="password" FilterControlAltText="Filter password column" HeaderText="Contrasena" SortExpression="password" UniqueName="password">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridButtonColumn CommandName="Editar" Text="Cambiar contrasena" UniqueName="Editar" ButtonType="LinkButton">
                                                    </telerik:GridButtonColumn>

                                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar"
                                                        FilterControlAltText="Filter DeleteColumn column"
                                                        ImageUrl="~/imagenes/delete.png" Text="Eliminar"
                                                        UniqueName="DeleteColumn" Resizable="false" ConfirmText="Eliminar registro?">
                                                        <HeaderStyle CssClass="rgHeader ButtonColumnHeader"></HeaderStyle>
                                                        <ItemStyle CssClass="ButtonColumn" />
                                                    </telerik:GridButtonColumn>
                                                </Columns>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <div class="main-container-modern commercial-section commercial-section--services crm-section" data-commercial-section="servicios">
                        <div class="main-card-service commercial-section-card crm-section-body" style="margin-top: 20px;">
                            <div class="section-header-modern commercial-section-header crm-section-header">
                                <h3 class="label label-info" style="font-size: 14px; font-weight: bold">TIPO DE SERVICIO</h3>
                            </div>

                            <div style="padding: 20px;">
                                <div class="service-grid-layout crm-form-grid" style="grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; align-items: flex-end;">

                                    <div class="form-group">
                                        <asp:Label ID="lblPeriodicidad" runat="server" Text="Agregar periodicidad:" CssClass="label-modern"></asp:Label>
                                        <asp:DropDownList ID="ddlPeriodicidad" runat="server" CssClass="input-modern-full" ><%--OnSelectedIndexChanged="ddlPeriodicidad_SelectedIndexChanged"--%>
                                        </asp:DropDownList>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Servicio Solicitado:</label>
                                        <asp:DropDownList ID="cbxServicios" runat="server" CssClass="input-modern-full">
                                        </asp:DropDownList>
                                        <asp:Label ID="lblIdServ" runat="server" Visible="False"></asp:Label>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Fecha inicio servicio:</label>
                                        <telerik:RadDatePicker ID="txtInicioServicio" runat="server" AutoPostBack="True" Culture="es-ES" DateInput-DateFormat="dd/MM/yyyy" MinDate="1920-01-01" OnSelectedDateChanged="txtFechaNac_SelectedDateChanged" Width="100%">
                                            <Calendar Culture="es-ES" EnableWeekends="True" FastNavigationNextText="&amp;lt;&amp;lt;" UseColumnHeadersAsSelectors="False" UseRowHeadersAsSelectors="False"></Calendar>
                                            <DateInput AutoPostBack="True" DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy" LabelWidth="40%">
                                                <EmptyMessageStyle Resize="None" />
                                                <ReadOnlyStyle Resize="None" />
                                                <FocusedStyle Resize="None" />
                                                <DisabledStyle Resize="None" />
                                                <InvalidStyle Resize="None" />
                                                <HoveredStyle Resize="None" />
                                                <EnabledStyle Resize="None" />
                                            </DateInput>
                                            <DatePopupButton HoverImageUrl="" ImageUrl="" />
                                        </telerik:RadDatePicker>
                                    </div>

                                    <div style="text-align: center; padding-bottom: 10px;">
                                        <asp:ImageButton ID="ImageButton5" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="ImageButton5_Click" CssClass="icon-action-button" AlternateText="Agregar servicio" ToolTip="Agregar servicio" />
                                    </div>
                                </div>

                                <div class="form-group" style="margin-top: 15px;">
                                    <label class="label-modern">Observacion:</label>
                                    <asp:TextBox ID="txtObs" runat="server" CssClass="input-modern-full" Width="99%"></asp:TextBox>
                                </div>

                                <div class="grid-box crm-scroll-region" style="margin-top: 20px;">
                                    <telerik:RadGrid ID="RadGrid4" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" OnItemCommand="RadGrid4_ItemCommand" OnNeedDataSource="RadGrid4_NeedDataSource" PageSize="5" CssClass="modern-radgrid">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="periodicidad" FilterControlAltText="Filter periodicidad column" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="ServicioTipo" FilterControlAltText="Filter ServicioTipo column" HeaderText="ServicioTipo" SortExpression="ServicioTipo" UniqueName="ServicioTipo" Display="false">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="Servicio" FilterControlAltText="Filter Servicio column" HeaderText="Servicio" SortExpression="Servicio" UniqueName="Servicio">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="FechaInicioServicio" FilterControlAltText="Filter FechaInicioServicio column" HeaderText="Fecha Inicio Servicio" SortExpression="FechaInicioServicio" UniqueName="FechaInicioServicio">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                                </telerik:GridButtonColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                                    <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                                    <ItemStyle CssClass="ButtonColumn" />
                                                </telerik:GridButtonColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </div>
                            </div>

                            <div class="record-actions-sticky commercial-action-bar crm-action-bar" role="group" aria-label="Acciones finales del cliente" style="text-align: center; padding: 20px;">
                                <asp:ImageButton ID="ImageButton4" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" CssClass="icon-save-button" Style="margin: 0 10px;" AlternateText="Guardar cambios del cliente" ToolTip="Guardar cambios del cliente" />

                                <asp:Button ID="btnEliminar" runat="server" class="btn btn-primary" OnClick="btnEliminar_Click"
                                    OnClientClick="if (!confirm('Esta seguro?')) return false;" Text="Eliminar" Visible="False" Style="margin: 0 10px;" />

                                <asp:Button ID="btnLimpiar" runat="server" CausesValidation="False" class="btn btn-primary"
                                    OnClick="btnLimpiar_Click" Text="Nuevo" Visible="False" Style="margin: 0 10px;" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>
                </div>
                </div>

            </div>
        </ContentTemplate>
        <Triggers>
            <asp:AsyncPostBackTrigger ControlID="cbx_opcion" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="cbxTCliente" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlCanal" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtNIdentNat" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlPeriodicidad" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="txtNumIdSoc" EventName="TextChanged" />
            <asp:AsyncPostBackTrigger ControlID="ddlDiscapacidad" EventName="SelectedIndexChanged" />
            <asp:AsyncPostBackTrigger ControlID="cbxEstado" EventName="SelectedIndexChanged" /> 
        </Triggers>
    </asp:UpdatePanel>
    <asp:UpdateProgress ID="UpdateProgress1" runat="server">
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
