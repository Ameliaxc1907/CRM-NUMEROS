<%@ Page Title="" Language="C#" LCID="1033" Async="true" AsyncTimeout="45" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Clientes.aspx.cs" Inherits="AspxMvc.Formulario_web1" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content2" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src='<%= ResolveUrl("~/Scripts/referidos-autocomplete.js?v=4") %>'></script>
    <style type="text/css">
        .swal2-container { z-index: 20000 !important; }
    </style>
    <script type="text/javascript">
        var accesosFacturacion = <%= AspxMvc.Clases.AccesosFacturacion.Json %>;
        function actualizarLinkFacturacion() {
            var institucion = document.getElementById('<%= ddlInstitucion.ClientID %>');
            var sistema = document.getElementById('<%= ddlSistemaFacturacion.ClientID %>');
            var campo = document.getElementById('<%= txtDatosAdicionales.ClientID %>');
            if (!campo || !sistema || !institucion) return;
            var url = institucion.value === '__OTROS__' ? accesosFacturacion[sistema.value] : '';
            campo.readOnly = !!url;
            if (url) campo.value = url;
        }

        function actualizarCamposInstitucion(select, limpiar) {
            var esOtros = select && select.value === "__OTROS__";
            var grupoNombre = document.getElementById("grupoOtraInstitucion");
            var grupoSistema = document.getElementById("grupoSistemaFacturacion");
            var nombre = document.getElementById("<%= txtNomInst.ClientID %>");
            var sistema = document.getElementById("<%= ddlSistemaFacturacion.ClientID %>");

            var grupoUsuarioAdic = document.getElementById("grupoUsuarioAdicional");
            var lblDatosAdic = document.getElementById("lblDatosAdicionales");
            var usuarioAdic = document.getElementById("<%= txtAdicional.ClientID %>");
            var grid = document.querySelector(".credentials-form-grid");

            if (grid) {
                if (esOtros) {
                    grid.classList.add("credenciales-modo-otros");
                } else {
                    grid.classList.remove("credenciales-modo-otros");
                }
            }

            if (grupoNombre) grupoNombre.style.display = "none";
            if (grupoSistema) grupoSistema.style.display = esOtros ? "block" : "none";
            if (grupoUsuarioAdic) grupoUsuarioAdic.style.display = esOtros ? "none" : "block";
            if (lblDatosAdic) lblDatosAdic.textContent = esOtros ? "Link:" : "Datos adicionales:";
            if (!nombre || !sistema) return;

            if (esOtros) {
                nombre.value = "FACTURADOR";
                if (limpiar) {
                    nombre.value = "FACTURADOR";
                    if (usuarioAdic) usuarioAdic.value = "";
                    sistema.selectedIndex = 0;
                }
                if (limpiar && sistema) sistema.focus();
            } else {
                nombre.value = select ? select.value : "";
                sistema.selectedIndex = 0;
            }
            actualizarUsuarioSri();
            actualizarContrasenaEfact();
        }

        var usuarioSriSugerido = "";

        function actualizarUsuarioSri() {
            var usuario = document.getElementById("<%= txtUsuario.ClientID %>");
            var institucion = document.getElementById("<%= ddlInstitucion.ClientID %>");
            if (!usuario || !institucion) return;

            var eraSugerido = usuarioSriSugerido && usuario.value === usuarioSriSugerido;
            usuarioSriSugerido = "";
            if (eraSugerido) usuario.value = "";
            if (institucion.value !== "Servicio de Rentas Internas (SRI)" || usuario.value.trim()) return;

            var tipo = document.getElementById("<%= cbxTCliente.ClientID %>");
            if (!tipo || (tipo.value !== "1" && tipo.value !== "2")) return;

            var sociedad = tipo.value === "2";
            var identificacion = document.getElementById(sociedad ? "<%= txtNumIdSoc.ClientID %>" : "<%= txtNIdentNat.ClientID %>");
            var tipoId = document.getElementById(sociedad ? "<%= ddlTipoIdSoc.ClientID %>" : "<%= cbxTIdentNat.ClientID %>");
            if (!identificacion || !tipoId) return;

            var numero = identificacion.value.trim();
            var claseDocumento = tipoDocumento(tipoId);
            if ((claseDocumento === "cedula" && /^\d{10}$/.test(numero)) || (claseDocumento === "ruc" && /^\d{13}$/.test(numero))) {
                usuarioSriSugerido = numero;
                usuario.value = numero;
            }
        }

        function registroEfactSeleccionado() {
            var institucion = document.getElementById("<%= ddlInstitucion.ClientID %>");
            var sistema = document.getElementById("<%= ddlSistemaFacturacion.ClientID %>");
            return <%= AspxMvc.Clases.EfactApiFabrica.IntegracionHabilitada ? "true" : "false" %> && institucion && sistema && institucion.value === "__OTROS__" && sistema.value.toLowerCase() === "efact";
        }

        function actualizarContrasenaEfact() {
            actualizarLinkFacturacion();
            var efact = registroEfactSeleccionado();
            var etiqueta = document.getElementById("lblContrasenaCliente");
            if (etiqueta) etiqueta.textContent = efact ? "Contraseña para crear usuario en Efact (obligatoria):" : "Contrasena:";
            var usuario = document.getElementById("<%= txtUsuario.ClientID %>");
            if (usuario) {
                usuario.readOnly = false;
                if (efact) {
                    var tipo = document.getElementById("<%= cbxTCliente.ClientID %>");
                    var identificacion = document.getElementById(tipo && tipo.value === "2" ? "<%= txtNumIdSoc.ClientID %>" : "<%= txtNIdentNat.ClientID %>");
                    var campoCorreo = document.getElementById(tipo && tipo.value === "2" ? "<%= txtEmailSoc.ClientID %>" : "<%= txtCorreoNat.ClientID %>");
                    var correo = campoCorreo && campoCorreo.value.trim() ? campoCorreo.value.trim()
                        : <%= HttpUtility.JavaScriptStringEncode(CorreoFormularioEfact(RegistroEfactSeleccionado()), true) %>;
                    if (!usuario.value.trim() || (identificacion && usuario.value === identificacion.value)) usuario.value = correo;
                }
            }
        }

        function inicializarCamposInstitucion() {
            var select = document.getElementById("<%= ddlInstitucion.ClientID %>");
            if (select) actualizarCamposInstitucion(select, false);
            actualizarLinkFacturacion();
        }

        function tipoDocumento(select) {
            if (select.selectedIndex < 0) return "";
            var texto = select.options[select.selectedIndex].text.toUpperCase();
            var valor = select.value;
            if (texto.indexOf("CED") !== -1 || valor === "05" || valor === "02") return "cedula";
            if (texto.indexOf("RUC") !== -1 || valor === "04" || valor === "01") return "ruc";
            if (texto.indexOf("PASAPORTE") !== -1 || valor === "06") return "pasaporte";
            return "";
        }

        function bindIdentificacionValidation(ddlId, txtId) {
            var ddl = document.getElementById(ddlId);
            var txt = document.getElementById(txtId);
            if (!ddl || !txt) return;

            function applyValidation() {
                if (ddl.selectedIndex < 0) return;
                var claseDocumento = tipoDocumento(ddl);
                var val = txt.value;

                if (claseDocumento === "cedula") {
                    txt.maxLength = 10;
                    txt.value = val.replace(/[^0-9]/g, '').substring(0, 10);
                } else if (claseDocumento === "ruc") {
                    txt.maxLength = 13;
                    txt.value = val.replace(/[^0-9]/g, '').substring(0, 13);
                } else if (claseDocumento === "pasaporte") {
                    txt.maxLength = 20; 
                    txt.value = val.replace(/[^0-9a-zA-Z]/g, ''); 
                } else {
                    txt.maxLength = 13; 
                }
                actualizarUsuarioSri();
            }

            // Remove previous event listeners if they exist to prevent duplicates
            ddl.removeEventListener('change', applyValidation);
            txt.removeEventListener('input', applyValidation);

            ddl.addEventListener('change', applyValidation);
            txt.addEventListener('input', applyValidation);
            
            // Apply immediately
            applyValidation();
        }

        window.addEventListener('load', function() {
            // Initial load binding
            bindIdentificacionValidation('<%= cbxTIdentNat.ClientID %>', '<%= txtNIdentNat.ClientID %>');
            bindIdentificacionValidation('<%= ddlTipoIdSoc.ClientID %>', '<%= txtNumIdSoc.ClientID %>');

            // Re-bind after ASP.NET AJAX UpdatePanel partial postbacks
            if (typeof Sys !== 'undefined' && Sys.Application) {
                Sys.Application.add_load(function() {
                    bindIdentificacionValidation('<%= cbxTIdentNat.ClientID %>', '<%= txtNIdentNat.ClientID %>');
                    bindIdentificacionValidation('<%= ddlTipoIdSoc.ClientID %>', '<%= txtNumIdSoc.ClientID %>');
                    inicializarCamposInstitucion();
                });
            }

            inicializarCamposInstitucion();
        });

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
            document.addEventListener("DOMContentLoaded", inicializarReferidos);
        } else {
            inicializarReferidos();
        }
        if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(inicializarReferidos);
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

        /* Ajuste para pantallas pequeÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â±as */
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

        .credentials-form-grid.credenciales-modo-otros {
            display: grid !important;
            grid-template-columns: repeat(3, minmax(0, 1fr)) !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoOtraInstitucion {
            display: none !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoInstitucion {
            order: 1 !important;
            grid-column: 1 !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoSistemaFacturacion {
            display: block !important;
            order: 2 !important;
            grid-column: 2 !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoUsuario {
            order: 3 !important;
            grid-column: 1 !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoUsuarioAdicional {
            display: none !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoContrasena {
            order: 4 !important;
            grid-column: 2 !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoDatosAdicionales {
            order: 5 !important;
            grid-column: 3 !important;
        }

        .credentials-form-grid.credenciales-modo-otros #grupoAccionCredencial,
        .credentials-form-grid.credenciales-modo-otros .credentials-add-action {
            order: 6 !important;
            grid-column: 1 !important;
            justify-content: flex-start !important;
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
        var accesosFacturacion = <%= AspxMvc.Clases.AccesosFacturacion.Json %>;
        function actualizarLinkFacturacion() {
            var institucion = document.getElementById('<%= ddlInstitucion.ClientID %>');
            var sistema = document.getElementById('<%= ddlSistemaFacturacion.ClientID %>');
            var campo = document.getElementById('<%= txtDatosAdicionales.ClientID %>');
            if (!campo || !sistema || !institucion) return;
            var url = institucion.value === '__OTROS__' ? accesosFacturacion[sistema.value] : '';
            campo.readOnly = !!url;
            if (url) campo.value = url;
        }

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
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <%-- <div style="width: 95%; margin: 0 auto">
            <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" Skin="Silk" SelectedIndex="1" CausesValidation="False" OnTabClick="RadTabStrip1_TabClick">
                <Tabs>
                    <telerik:RadTab Text="Agregar cliente" Width="200px" Height="30px" Selected="True"></telerik:RadTab>
                    <telerik:RadTab Text="Editar cliente" Width="200px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="Consulta cliente" Width="200px" Height="30px"></telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
        </div>--%>
    <script type="text/javascript">
        var accesosFacturacion = <%= AspxMvc.Clases.AccesosFacturacion.Json %>;
        function actualizarLinkFacturacion() {
            var institucion = document.getElementById('<%= ddlInstitucion.ClientID %>');
            var sistema = document.getElementById('<%= ddlSistemaFacturacion.ClientID %>');
            var campo = document.getElementById('<%= txtDatosAdicionales.ClientID %>');
            if (!campo || !sistema || !institucion) return;
            var url = institucion.value === '__OTROS__' ? accesosFacturacion[sistema.value] : '';
            campo.readOnly = !!url;
            if (url) campo.value = url;
        }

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
                        //alert('Los tres ÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Âºltimos dÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â­gitos no tienen el cÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³digo del RUC 001.');
                alert('Verifique que la cedula o RUC sea correcto, de ser asi continue con el proceso.');
                        //document.getElementById('MainContent_txtTIdentificacion').value = '';
                        //document.getElementById('MainContent_txtDireccionC').focus();
                        return false;
                    }
                    while (number.substring(0, 2) > 24) {
                        //alert('Los dos primeros dÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â­gitos no pueden ser mayores a 24.');
                        alert('RUC incorrecto');
                        //document.getElementById('MainContent_txtTIdentificacion').value = '';
                        //document.getElementById('MainContent_txtDireccionC').focus();
                        return false;
                    }

                }
            }
            else {
                alert("Verifique que la cedula o RUC sea correcto, de ser asi continue con el proceso.");
                return false;
            }
        }
        function updateTabs(targetId, stepIndex, conservarPosicion) {
              if (conservarPosicion && document.querySelector('.crm-reference-tabs')) return false;
              var pasoActual = document.getElementById('<%= hdnPasoCliente.ClientID %>');
              if (pasoActual) {
                  pasoActual.value = targetId + '|' + stepIndex;
              }
              var sections = ['sec-informacion-general', 'sec-credenciales', 'sec-servicios'];
              var sectionByTarget = {
                  'sec-informacion-general': 'informacion-general',
                  'sec-credenciales': 'credenciales',
                  'sec-servicios': 'servicios'
              };
              var section = sectionByTarget[targetId];
              var tab = section ? document.querySelector('.crm-reference-tab[data-reference-tab="' + section + '"]') : null;
              if (tab) {
                  tab.click();
                  return false;
              }

              for(var j = 0; j < sections.length; j++) {
                  var el = document.getElementById(sections[j]);
                  if (el) {
                      el.style.display = (sections[j] === targetId) ? 'block' : 'none';
                  }
              }

              var steps = document.querySelectorAll('.commercial-step');
              for(var i=0; i<steps.length; i++) {
                  if(i <= stepIndex) steps[i].className = 'crm-stage-item commercial-step is-active';
                  else steps[i].className = 'crm-stage-item commercial-step';
              }
              
              var target = document.getElementById(targetId);
              if (target && !conservarPosicion) {
                  target.scrollIntoView();
                  var inputs = target.querySelectorAll('input[type="text"], select');
                  if(inputs.length > 0) inputs[0].focus();
              }
              return false;
          }
    </script>

    <style type="text/css">
        /* Rediseño visual exclusivo de Comercial > Clientes > Nuevo Cliente. */
        #client-create-shell {
            --client-navy: #0b2b52;
            --client-blue: #0d65c2;
            --client-blue-dark: #074f9c;
            --client-blue-soft: #eaf3ff;
            --client-surface: #f6f9fd;
            --client-border: #d9e4ef;
            --client-border-strong: #bfd0e1;
            --client-ink: #13283d;
            --client-muted: #61758a;
            width: 100% !important;
            max-width: 1500px !important;
            margin: 0 auto !important;
            padding: 4px 12px 28px;
            color: var(--client-ink);
            font-family: "Segoe UI", Inter, Arial, sans-serif;
        }

        #client-create-shell *,
        #client-create-shell *::before,
        #client-create-shell *::after { box-sizing: border-box; }

        #client-create-shell > .crm-page-header {
            position: relative;
            display: grid !important;
            grid-template-columns: minmax(0, 1fr) auto !important;
            align-items: center !important;
            column-gap: 24px !important;
            min-height: 116px !important;
            margin: 0 0 14px !important;
            padding: 21px 24px 20px 28px !important;
            overflow: hidden;
            border: 1px solid var(--client-border) !important;
            border-radius: 16px !important;
            background: radial-gradient(circle at 94% 0%, rgba(13,101,194,.12), transparent 34%),
                        linear-gradient(135deg, #fff 0%, #f5f9ff 100%) !important;
            box-shadow: 0 7px 22px rgba(24,61,96,.07) !important;
        }

        #client-create-shell > .crm-page-header::before {
            position: absolute;
            inset: 0 auto 0 0;
            display: block !important;
            width: 4px;
            background: linear-gradient(180deg, var(--client-blue), #d69b2d);
            content: "";
        }

        #client-create-shell > .crm-page-header > .header-content {
            position: relative;
            display: block !important;
            width: 100% !important;
            min-width: 0 !important;
            max-width: none !important;
            text-align: left !important;
        }
        #client-create-shell .commercial-breadcrumb {
            display: flex;
            gap: 7px;
            margin-bottom: 7px !important;
            color: var(--client-muted) !important;
            font-size: 11px !important;
            font-weight: 650 !important;
            letter-spacing: 0 !important;
            text-transform: none !important;
        }
        #client-create-shell .commercial-breadcrumb span:last-child,
        #client-create-shell .header-subtitle { color: var(--client-blue-dark) !important; }
        #client-create-shell .header-subtitle {
            margin: 0 0 4px !important;
            font-size: 10px !important;
            font-weight: 800 !important;
            letter-spacing: .1em !important;
        }
        #client-create-shell .main-title {
            margin: 0 !important;
            color: var(--client-ink) !important;
            font-size: clamp(26px,2.2vw,34px) !important;
            font-weight: 800 !important;
            letter-spacing: -.03em !important;
        }
        #client-create-shell .crm-page-description {
            max-width: 760px !important;
            margin: 7px 0 0 !important;
            color: var(--client-muted) !important;
            font-size: 13px !important;
            line-height: 1.5 !important;
        }

        #client-create-shell > .crm-page-header .record-actions-top {
            display: flex !important;
            flex: 0 0 auto;
            align-self: center;
            justify-content: flex-end !important;
            gap: 9px !important;
            margin: 0 !important;
            padding: 0 !important;
            border: 0 !important;
            background: transparent !important;
            box-shadow: none !important;
        }

        #client-create-shell > .crm-page-header .record-actions-top input,
        #client-create-shell > .crm-page-header .record-actions-top a,
        #client-create-shell .crm-action-bar input,
        #client-create-shell .crm-action-bar a,
        #client-create-shell .btn-modern {
            display: inline-flex !important;
            min-height: 40px !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 9px 15px !important;
            border: 1px solid var(--client-border-strong) !important;
            border-radius: 9px !important;
            background: #fff !important;
            color: var(--client-navy) !important;
            font-size: 12px !important;
            font-weight: 750 !important;
            text-decoration: none !important;
            box-shadow: none !important;
        }
        #client-create-shell > .crm-page-header .record-actions-top input:first-child,
        #client-create-shell .crm-action-bar .btn-primary {
            border-color: var(--client-blue) !important;
            background: var(--client-blue) !important;
            color: #fff !important;
        }
        #client-create-shell .crm-action-bar .btn-secondary {
            border-color: var(--client-border-strong) !important;
            background: #fff !important;
            color: var(--client-navy) !important;
        }

        #client-create-shell > .crm-stepper {
            grid-template-columns: repeat(3,minmax(0,1fr)) !important;
            gap: 8px !important;
            margin: 0 0 16px !important;
            padding: 8px !important;
            overflow: visible !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 14px !important;
            background: #fff !important;
            box-shadow: 0 5px 18px rgba(24,61,96,.05) !important;
        }
        #client-create-shell > .crm-stepper .crm-stage-item {
            min-height: 58px !important;
            padding: 11px 12px 10px 45px !important;
            border: 1px solid transparent !important;
            border-radius: 10px !important;
            background: transparent !important;
            box-shadow: none !important;
        }
        #client-create-shell > .crm-stepper .crm-stage-item::before {
            left: 12px !important;
            width: 25px !important;
            height: 25px !important;
            border-color: var(--client-border-strong) !important;
            border-radius: 8px !important;
            background: #f5f8fb !important;
        }
        #client-create-shell > .crm-stepper .crm-stage-item.is-active {
            border-color: #b9d6f4 !important;
            background: var(--client-blue-soft) !important;
            box-shadow: inset 0 -2px 0 var(--client-blue) !important;
        }
        #client-create-shell > .crm-stepper .crm-stage-item.is-active::before {
            border-color: var(--client-blue) !important;
            background: var(--client-blue) !important;
            color: #fff !important;
        }

        #client-create-shell .crm-reference-tabs {
            gap: 6px !important;
            margin: 0 0 16px !important;
            padding: 6px !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 12px !important;
            background: #fff !important;
        }
        #client-create-shell .crm-reference-tabs .crm-reference-tab {
            min-height: 38px !important;
            padding: 8px 12px !important;
            border: 1px solid transparent !important;
            border-radius: 8px !important;
            background: transparent !important;
            color: var(--client-muted) !important;
            font-size: 11px !important;
            box-shadow: none !important;
        }
        #client-create-shell .crm-reference-tabs .crm-reference-tab.is-active {
            border-color: var(--client-blue) !important;
            background: var(--client-blue) !important;
            color: #fff !important;
            box-shadow: 0 5px 12px rgba(13,101,194,.18) !important;
        }

        #client-create-shell .crm-section,
        #client-create-shell .main-container-modern {
            margin: 0 0 16px !important;
            padding: 0 !important;
            overflow: visible !important;
            border: 0 !important;
            background: transparent !important;
            box-shadow: none !important;
        }
        #client-create-shell .main-card-service,
        #client-create-shell .commercial-section-card {
            margin: 0 !important;
            overflow: hidden !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 16px !important;
            background: #fff !important;
            box-shadow: 0 7px 22px rgba(24,61,96,.06) !important;
        }
        #client-create-shell .crm-section-header,
        #client-create-shell .section-header-modern {
            position: relative;
            justify-content: flex-start !important;
            min-height: 50px !important;
            padding: 13px 17px 13px 20px !important;
            border: 0 !important;
            border-bottom: 1px solid #cbdced !important;
            border-radius: 0 !important;
            background: linear-gradient(90deg,#e7f2ff 0%,#f4f8fd 100%) !important;
            text-align: left !important;
        }
        #client-create-shell .crm-section-header::before,
        #client-create-shell .section-header-modern::before {
            position: absolute !important;
            inset: 0 auto 0 0 !important;
            width: 4px !important;
            height: auto !important;
            background: var(--client-blue) !important;
        }
        #client-create-shell .crm-section-header h3,
        #client-create-shell .section-header-modern h3 {
            margin: 0 !important;
            color: var(--client-navy) !important;
            font-size: 12px !important;
            font-weight: 800 !important;
            letter-spacing: .035em !important;
        }

        #client-create-shell .crm-section-body > .service-grid-layout,
        #client-create-shell .main-card-service > .service-grid-layout,
        #client-create-shell .crm-form-grid,
        #client-create-shell .credentials-form-grid { gap: 18px 16px !important; padding: 20px !important; }
        #client-create-shell .commercial-section--selection .service-grid-layout {
            grid-template-columns: minmax(180px,.55fr) minmax(300px,1.45fr) !important;
            align-items: end !important;
        }
        #client-create-shell .commercial-section--general .service-grid-layout {
            grid-template-columns: repeat(3,minmax(0,1fr)) !important;
        }
        #client-create-shell .commercial-section--natural .service-grid-layout,
        #client-create-shell .commercial-section--company .service-grid-layout {
            grid-template-columns: repeat(4,minmax(0,1fr)) !important;
        }
        #client-create-shell .commercial-section-card--contacts > .service-grid-layout {
            grid-template-columns: repeat(2,minmax(0,1fr)) !important;
        }

        #client-create-shell label,
        #client-create-shell .label-modern {
            min-height: 16px;
            margin: 0 0 6px !important;
            color: #36516a !important;
            font-size: 10.5px !important;
            font-weight: 800 !important;
            letter-spacing: .035em !important;
            text-transform: uppercase !important;
        }
        #client-create-shell input[type="text"],
        #client-create-shell input[type="number"],
        #client-create-shell input[type="email"],
        #client-create-shell input[type="password"],
        #client-create-shell select,
        #client-create-shell textarea,
        #client-create-shell .input-modern-full,
        #client-create-shell .input-modern-mid {
            width: 100% !important;
            max-width: 100% !important;
            min-height: 42px !important;
            padding: 9px 11px !important;
            border: 1px solid var(--client-border-strong) !important;
            border-radius: 8px !important;
            background: #fff !important;
            color: var(--client-ink) !important;
            font-family: inherit !important;
            font-size: 12px !important;
            box-shadow: inset 0 1px 2px rgba(24,61,96,.025) !important;
        }
        #client-create-shell textarea,
        #client-create-shell textarea.input-modern-full { min-height: 72px !important; resize: vertical !important; }
        #client-create-shell input:focus,
        #client-create-shell select:focus,
        #client-create-shell textarea:focus {
            border-color: var(--client-blue) !important;
            outline: 3px solid rgba(13,101,194,.12) !important;
            outline-offset: 0 !important;
            box-shadow: none !important;
        }

        #client-create-shell .RadPicker,
        #client-create-shell .RadDatePicker,
        #client-create-shell .RadInput,
        #client-create-shell .RadAutoCompleteBox { width: 100% !important; min-height: 42px !important; }
        #client-create-shell .RadPicker .riTextBox,
        #client-create-shell .RadDatePicker .riTextBox,
        #client-create-shell .RadInput .riTextBox,
        #client-create-shell .RadAutoCompleteBox .racInput,
        #client-create-shell .RadAutoCompleteBox .racTokenList {
            min-height: 42px !important;
            height: 42px !important;
            padding: 9px 11px !important;
            border-color: var(--client-border-strong) !important;
            border-radius: 8px !important;
            background: #fff !important;
            font-size: 12px !important;
            box-shadow: none !important;
        }
        #client-create-shell .RadPicker .rcCalPopup,
        #client-create-shell .RadDatePicker .rcCalPopup { height: 42px !important; background-color: #f4f8fd !important; }

        #client-create-shell .crm-client-type-option {
            min-height: 58px !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 10px !important;
            background: #fff !important;
            color: var(--client-ink) !important;
            box-shadow: none !important;
        }
        #client-create-shell .crm-client-type-option strong,
        #client-create-shell .crm-client-type-option small,
        #client-create-shell .crm-client-type-icon {
            background: #f1f7fd !important;
            color: var(--client-blue) !important;
        }
        #client-create-shell .crm-client-type-icon svg {
            display: block;
            width: 19px;
            height: 19px;
            fill: none;
            stroke: currentColor;
            stroke-width: 1.8;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        #client-create-shell .crm-client-type-option.is-active {
            border-color: var(--client-blue) !important;
            background: var(--client-blue-soft) !important;
            color: var(--client-blue-dark) !important;
            box-shadow: inset 0 -2px 0 var(--client-blue) !important;
        }
        #client-create-shell .crm-client-type-option.is-active .crm-client-type-icon {
            background: #d7eaff !important;
            color: var(--client-blue-dark) !important;
        }

        #client-create-shell .select-link {
            display: inline-flex;
            min-height: 40px;
            align-items: center;
            padding: 9px 13px;
            border: 1px solid #b9d6f4;
            border-radius: 8px;
            background: var(--client-blue-soft);
            color: var(--client-blue-dark) !important;
            text-decoration: none !important;
        }
        #client-create-shell .icon-action-button,
        #client-create-shell .commercial-add-referido {
            width: 40px !important;
            height: 40px !important;
            flex: 0 0 40px;
            padding: 9px !important;
            border: 1px solid #b9d6f4 !important;
            border-radius: 9px !important;
            background: var(--client-blue-soft) !important;
            background-image: none !important;
            color: var(--client-blue-dark) !important;
            object-fit: contain;
            box-shadow: none !important;
        }
        #client-create-shell .icon-action-button:hover,
        #client-create-shell .commercial-add-referido:hover {
            border-color: var(--client-blue) !important;
            background: var(--client-blue) !important;
            background-image: none !important;
            color: #fff !important;
        }
        #client-create-shell .icon-save-button {
            width: 44px !important;
            height: 44px !important;
            padding: 10px !important;
            border: 1px solid var(--client-blue-dark) !important;
            border-radius: 10px !important;
            background: var(--client-blue) !important;
            object-fit: contain;
        }

        #client-create-shell .summary-container-modern {
            margin: 16px 0 0 !important;
            padding: 16px !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 12px !important;
            background: var(--client-surface) !important;
        }
        #client-create-shell .section-divider-center { margin: 2px 0 18px !important; border-bottom-color: var(--client-border) !important; }
        #client-create-shell .section-divider-center span {
            padding: 0 14px !important;
            background: var(--client-surface) !important;
            color: var(--client-navy) !important;
            font-size: 11px !important;
        }
        #client-create-shell .grid-box,
        #client-create-shell .crm-scroll-region { width: 100% !important; max-width: 100% !important; overflow-x: auto !important; }
        #client-create-shell .RadGrid,
        #client-create-shell .modern-radgrid {
            width: 100% !important;
            border: 1px solid var(--client-border) !important;
            border-radius: 9px !important;
            background: #fff !important;
            box-shadow: none !important;
        }
        #client-create-shell .RadGrid .rgHeader,
        #client-create-shell .RadGrid th {
            padding: 9px 10px !important;
            border-color: var(--client-border) !important;
            background: var(--client-blue-soft) !important;
            color: var(--client-navy) !important;
            font-weight: 800 !important;
        }

        #client-create-shell .record-actions-sticky,
        #client-create-shell .commercial-section-card > div[style*="border-top"] {
            display: flex !important;
            align-items: center !important;
            justify-content: flex-end !important;
            gap: 9px !important;
            margin: 0 !important;
            padding: 14px 20px !important;
            border-top: 1px solid var(--client-border) !important;
            background: #fbfdff !important;
        }

        @media (max-width: 1180px) {
            #client-create-shell .commercial-section--general .service-grid-layout,
            #client-create-shell .commercial-section--natural .service-grid-layout,
            #client-create-shell .commercial-section--company .service-grid-layout,
            #client-create-shell .credentials-form-grid,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros {
                grid-template-columns: repeat(2,minmax(0,1fr)) !important;
            }
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoInstitucion,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoUsuario,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoDatosAdicionales { grid-column: 1 !important; }
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoSistemaFacturacion,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoContrasena,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoAccionCredencial { grid-column: 2 !important; }
        }

        @media (max-width: 760px) {
            #client-create-shell { padding: 2px 4px 20px; }
            #client-create-shell > .crm-page-header {
                grid-template-columns: minmax(0, 1fr) !important;
                row-gap: 14px !important;
                min-height: 0 !important;
                align-items: stretch !important;
                padding: 18px 18px 17px 22px !important;
            }
            #client-create-shell > .crm-page-header .record-actions-top {
                width: 100%;
            }
            #client-create-shell > .crm-page-header .record-actions-top,
            #client-create-shell .record-actions-sticky,
            #client-create-shell .commercial-section-card > div[style*="border-top"] {
                flex-direction: column !important;
                align-items: stretch !important;
            }
            #client-create-shell > .crm-page-header .record-actions-top > *,
            #client-create-shell .record-actions-sticky > *,
            #client-create-shell .commercial-section-card > div[style*="border-top"] > * {
                width: 100% !important;
                margin: 0 !important;
            }
            #client-create-shell > .crm-stepper,
            #client-create-shell .commercial-section--selection .service-grid-layout,
            #client-create-shell .commercial-section--general .service-grid-layout,
            #client-create-shell .commercial-section--natural .service-grid-layout,
            #client-create-shell .commercial-section--company .service-grid-layout,
            #client-create-shell .commercial-section-card--contacts > .service-grid-layout,
            #client-create-shell .credentials-form-grid,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros {
                grid-template-columns: minmax(0,1fr) !important;
            }
            #client-create-shell .service-grid-layout > [style*="grid-column"],
            #client-create-shell .credentials-form-grid > [style*="grid-column"],
            #client-create-shell .credentials-form-grid.credenciales-modo-otros > *,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoInstitucion,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoSistemaFacturacion,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoUsuario,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoContrasena,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoDatosAdicionales,
            #client-create-shell .credentials-form-grid.credenciales-modo-otros #grupoAccionCredencial {
                grid-column: 1 !important;
            }
            #client-create-shell .crm-reference-tabs { overflow-x: auto !important; }
            #client-create-shell .crm-reference-tabs .crm-reference-tab { flex: 0 0 180px !important; }
            #client-create-shell .crm-form-grid,
            #client-create-shell .credentials-form-grid { padding: 15px !important; }
        }</style>
    <script type="text/javascript">
        var accesosFacturacion = <%= AspxMvc.Clases.AccesosFacturacion.Json %>;
        function actualizarLinkFacturacion() {
            var institucion = document.getElementById('<%= ddlInstitucion.ClientID %>');
            var sistema = document.getElementById('<%= ddlSistemaFacturacion.ClientID %>');
            var campo = document.getElementById('<%= txtDatosAdicionales.ClientID %>');
            if (!campo || !sistema || !institucion) return;
            var url = institucion.value === '__OTROS__' ? accesosFacturacion[sistema.value] : '';
            campo.readOnly = !!url;
            if (url) campo.value = url;
        }

        (function () {
            var personIcon = '<svg viewBox="0 0 24 24" focusable="false" aria-hidden="true">' +
                '<circle cx="12" cy="8" r="3.5"></circle>' +
                '<path d="M5.5 20c.5-4 2.7-6 6.5-6s6 2 6.5 6"></path>' +
                '</svg>';
            var companyIcon = '<svg viewBox="0 0 24 24" focusable="false" aria-hidden="true">' +
                '<rect x="5" y="3" width="14" height="18" rx="1.5"></rect>' +
                '<path d="M9 7h1M14 7h1M9 11h1M14 11h1M9 15h1M14 15h1M10 21v-3h4v3"></path>' +
                '</svg>';

            function aplicarIconosTipoCliente() {
                var root = document.getElementById("client-create-shell");
                if (!root) return;

                var options = root.querySelectorAll(".crm-client-type-option");
                for (var i = 0; i < options.length; i++) {
                    var icon = options[i].querySelector(".crm-client-type-icon");
                    if (!icon) continue;
                    icon.innerHTML = options[i].getAttribute("data-client-type") === "2" ? companyIcon : personIcon;
                }
            }

            function programarIconosTipoCliente() {
                window.setTimeout(aplicarIconosTipoCliente, 0);
            }

            if (document.readyState === "loading") {
                document.addEventListener("DOMContentLoaded", programarIconosTipoCliente);
            } else {
                programarIconosTipoCliente();
            }

            if (window.Sys && Sys.Application) {
                Sys.Application.add_load(programarIconosTipoCliente);
            }
            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(programarIconosTipoCliente);
            }
        }());
    </script>

    <%--    <telerik:RadMultiPage runat="server" ID="RadMultiPage2" CssClass="innerMultiPage" SelectedIndex="1">
            <telerik:RadPageView runat="server" ID="AnulaciÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³nReimpresiÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³n" Selected="true">--%>

    <div style="background-color: white">
        <%--  <asp:SqlDataSource ID="SqlProdEmp" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT sec, idCliente, Institucion, NombreUsuario, Password FROM CLIENTEPASSWORD where idCliente = @idCli">
                            <SelectParameters>
                                <asp:ControlParameter ControlID="lblIdCliente" DefaultValue="0" Name="idCli" PropertyName="Text" />
                            </SelectParameters>
                        </asp:SqlDataSource>--%>    <%--      </telerik:RadPageView>

            <telerik:RadPageView runat="server" ID="RadPageView1" Height="800">
                <asp:Literal ID="ltrCliente" runat="server"></asp:Literal>
            </telerik:RadPageView>
            <telerik:RadPageView runat="server" ID="RadPageView2" Height="800" ContentUrl="~/GestionTributaria/GTReporteClientesGeneral.aspx">
            </telerik:RadPageView>
        </telerik:RadMultiPage>--%>
        <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
            <ContentTemplate>
                <div id="client-create-shell" class="commercial-workflow crm-reference-layout commercial-workflow--clients commercial-page commercial-page--clients commercial-client-create" style="font-size: 13px; width: 95%; margin: 0 auto">

                    <asp:Panel ID="pnlRegistroEfact" runat="server" Visible="false" CssClass="alert alert-warning" role="alert" style="margin-bottom:16px;">
                        <div style="margin-bottom:8px;">
                            <asp:Label ID="lblRegistroEfact" runat="server" />
                        </div>
                        <div style="display:flex;flex-wrap:wrap;gap:8px;align-items:center;">
                            <asp:TextBox ID="txtBuscarUsuarioEfact" runat="server" CssClass="input-modern" placeholder="Cédula, RUC o Correo para buscar en Efact" Width="300px" />
                            <asp:Button ID="btnBuscarUsuarioEfact" runat="server" Text="Buscar en Efact" OnClick="BuscarUsuarioEfact_Click" CausesValidation="false" CssClass="btn-modern" />
                            <asp:Button ID="btnReintentarEfact" runat="server" Text="Revisar registro Efact" OnClick="ReintentarRegistroEfact" CausesValidation="false" CssClass="btn-modern" />
                        </div>
                        <asp:Panel ID="pnlResultadoBusquedaEfact" runat="server" Visible="false" style="margin-top:10px;padding:10px;background:#fff;border:1px solid #cbd5e1;border-radius:6px;color:#1e293b;">
                            <asp:Literal ID="litResultadoBusquedaEfact" runat="server" Mode="PassThrough" />
                            <asp:HiddenField ID="hfCandidatoIdUsuarioEfact" runat="server" />
                            <div style="margin-top:8px;">
                                <asp:Button ID="btnAsociarUsuarioEfact" runat="server" Text="Asociar cuenta externa a este cliente" OnClick="AsociarUsuarioEfact_Click" CausesValidation="false" CssClass="btn-modern" Visible="false" OnClientClick="return confirm('¿Confirma asociar este usuario de Efact al cliente local?');" />
                            </div>
                        </asp:Panel>
                    </asp:Panel>

                    <div class="header-minimalist tw-admin-header crm-page-header">
                        <div class="header-content">
                            <nav class="commercial-breadcrumb crm-page-kicker" aria-label="Ruta de navegaci&oacute;n">
                                <span>Comercial</span>
                                <span aria-hidden="true">/</span>
                                <span aria-current="page">Nuevo cliente</span>
                            </nav>
                            <span class="header-subtitle">Administracion de Clientes</span>
                            <h1 id="client-create-title" class="main-title">Nuevo Cliente</h1>
                            <p class="commercial-page-description crm-page-description">Registra la informaci&oacute;n general, identificaci&oacute;n, contactos<%= string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? " y credenciales" : " y servicios" %> del cliente.</p>
                            <%-- <div class="status-badge">MÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³dulo de FacturaciÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³n</div>--%>
                        </div>
                         <div class="record-actions-top tw-record-actions commercial-action-bar commercial-action-bar--top crm-action-bar" role="group" aria-label="Acciones del cliente">
                             <asp:Button ID="btnGuardarSuperior" runat="server" Text="Guardar y continuar" CssClass="tw-record-link" OnClick="btnGuardarSuperior_Click" />
                             <a class="tw-record-link" href="../GestionTributaria/ClientesReporte.aspx">Consultar clientes</a>
                         </div>
                    </div>
                    <div class="crm-stage-flow commercial-stepper crm-stepper" role="list" aria-label="Etapas del registro de cliente">
                        <asp:HiddenField ID="hdnPasoCliente" runat="server" Value="sec-informacion-general|1" />
                        <div class="crm-stage-item commercial-step is-active" role="listitem" aria-current="step"><strong>1 Selecci&oacute;n</strong><span>Tipo de cliente</span></div>
                        <div class="crm-stage-item commercial-step" role="listitem"><strong>2 Informaci&oacute;n</strong><span>Datos comerciales</span></div>
                        <div class="crm-stage-item commercial-step" role="listitem"><strong>3 Identificaci&oacute;n</strong><span>Persona o sociedad</span></div>
                        <div class="crm-stage-item commercial-step" role="listitem" style="display:none;"><strong>4 Servicios</strong><span>Accesos y contratos</span></div>
                    </div>
                    <div class="main-container-modern tw-admin-shell commercial-section commercial-section--selection crm-section" data-commercial-section="seleccion">
                        <div class="main-card-service commercial-section-card crm-section-body">
                            <div class="section-header-modern commercial-section-header crm-section-header">
                                <h3>DATOS DE SELECCION</h3>
                            </div>

                            <div class="service-grid-layout crm-form-grid">

                                <div class="form-group">
                                    <label class="label-modern">Acciones de Orden</label>
                                    <asp:LinkButton ID="LinkButton1" runat="server" OnClick="LinkButton1_Click" CssClass="select-link">Seleccionar Orden</asp:LinkButton>
                                </div>
                                <%--  <div class="form-group">
                                &nbsp;
                            </div>--%>

                                <div class="form-group">
                                    <label class="label-modern">Tipo Cliente:</label>
                                    <asp:DropDownList ID="cbxTCliente" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbxTCliente_SelectedIndexChanged" CssClass="input-modern-full">
                                    </asp:DropDownList>
                                </div>

                                <div class="form-group" style="display: none">
                                    <label class="label-modern">Buscar Cliente Existente:</label>
                                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" AutoPostBack="True" AllowCustomEntry="False" InputType="Token" OnClientEntryAdding="commercialSingleClientEntryAdding" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Escriba nombre del cliente..." OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Visible="False" Width="100%" DropDownWidth="300px">
                                    </telerik:RadAutoCompleteBox>

                                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>

                                    <div style="margin-top: 5px;">
                                        <span class="text-help">ID Interno: </span>
                                        <asp:Label ID="lblIdCliente" runat="server" Text="0" Font-Bold="true" ForeColor="#4B6D80"></asp:Label>
                                    </div>
                                </div>

                                <div class="form-group" style="display:none">
                                    <label class="label-modern">Agregar Nuevo Cliente:</label>
                                    <div class="flex-row-wrap">
                                        <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="ImageButton1_Click" Width="35px" Height="35px" AlternateText="Iniciar registro de cliente" ToolTip="Iniciar registro de cliente" />
                                        <span class="text-help">(Clic para iniciar registro)</span>
                                    </div>
                                </div>

                                <div class="form-group" style="display: none">
                                    <label class="label-modern">Opcion de Filtro:</label>
                                    <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbx_opcion_SelectedIndexChanged" Visible="false" CssClass="input-modern-full">
                                        <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                        <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                    </asp:DropDownList>
                                </div>

                            </div>
                        </div>
                    </div>
                    <asp:Panel ID="Panel1" runat="server" Visible="false" CssClass="commercial-client-form">
                        <div id="sec-informacion-general" class="main-container-modern tw-admin-shell commercial-section commercial-section--general crm-section" data-commercial-section="informacion-general">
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
                                        <div style="display:flex; gap:10px; align-items:center;">
                                            <asp:DropDownList ID="txtGrupo" runat="server" CssClass="input-modern-full" Style="flex: 1;"></asp:DropDownList>
                                            <asp:TextBox ID="txtNuevoGrupo" runat="server" CssClass="input-modern-full" Style="flex: 1; display:none;" placeholder="Escriba el nuevo grupo"></asp:TextBox>
                                            <asp:ImageButton ID="btnToggleGrupo" runat="server" ImageUrl="~/imagenes/agregar.png" Width="20px" Height="20px" OnClientClick="var d = document.getElementById(this.id.replace('btnToggleGrupo', 'txtGrupo')); var t = document.getElementById(this.id.replace('btnToggleGrupo', 'txtNuevoGrupo')); if (d.style.display != 'none') { d.style.display = 'none'; t.style.display = 'block'; t.focus(); } else { d.style.display = 'block'; t.style.display = 'none'; t.value = ''; }; return false;" CssClass="icon-action-button" AlternateText="Agregar nuevo grupo" ToolTip="Agregar nuevo grupo" />
                                        </div>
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
                                        <asp:Label ID="lblReferidoFecIng" runat="server" Text="F. Ingreso Referido:" Visible="False" CssClass="label-modern"></asp:Label>
                                        <telerik:RadDatePicker ID="txtFechaReferido" runat="server" Visible="False"></telerik:RadDatePicker>
                                        <asp:Label ID="lblIngReferido" runat="server" ForeColor="Red" Font-Size="XX-Small" Visible="False"></asp:Label>
                                        <asp:Label ID="fecCad" runat="server" Text="F. Caducidad Referido:" Visible="False" CssClass="label-modern"></asp:Label>
                                        <telerik:RadDatePicker ID="txtFechaCaducidad" runat="server" Visible="False"></telerik:RadDatePicker>
                                        <asp:Label ID="lblCaducidad" runat="server" ForeColor="Red" Font-Size="XX-Small" Visible="False"></asp:Label>
                                    </div>

                                    <div class="form-group">
                                        <label class="label-modern">Tipo Cliente:</label>
                                        <asp:Label ID="lblTipoCliente" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
                                    </div>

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
                                            <telerik:RadDatePicker ID="txtFechaDevIva1" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                        </div>

                                        <div class="form-group">
                                            <asp:DropDownList ID="ddlContabilidad" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <telerik:RadDatePicker ID="txtFechaConta" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                        </div>

                                        <div class="form-group">
                                            <asp:DropDownList ID="ddlDevolucion2" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <telerik:RadDatePicker ID="txtFechaDevIva2" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                        </div>

                                        <div class="form-group">
                                            <asp:DropDownList ID="ddlIngEgr" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <telerik:RadDatePicker ID="txtFechaIngEgr" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                        </div>

                                        <div class="form-group">
                                            <asp:DropDownList ID="ddlNomina" runat="server" Visible="False" CssClass="input-modern-full"></asp:DropDownList>
                                        </div>
                                        <div class="form-group">
                                            <telerik:RadDatePicker ID="txtFechaNomina" runat="server" Visible="False" Width="100%"></telerik:RadDatePicker>
                                        </div>
                                    </div>

                                    <div class="form-group crm-field-wide" style="grid-column: 1 / -1;">
                                        <label class="label-modern">Observaciones:</label>
                                        <asp:TextBox ID="txtObservacion" runat="server" Width="100%" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                    </div>

                                    <asp:Panel ID="pnlReferidoUnificado" runat="server" Visible="false" CssClass="ref-card-modern" style="grid-column: 1 / -1; order: 99 !important; margin: 10px 0 4px; position: relative; z-index: 45; overflow: visible;">
                                        <asp:HiddenField ID="hfRefTipoUni" runat="server" />
                                        <asp:HiddenField ID="hfRefIdUni" runat="server" />
                                        <asp:HiddenField ID="hfRefNombreUni" runat="server" />
                                        <div id="pnlRefUniData"
                                            data-buscar-url="/GestionTributaria/BuscarReferidos.ashx"
                                            data-hf-tipo="<%= hfRefTipoUni.ClientID %>"
                                            data-hf-id="<%= hfRefIdUni.ClientID %>"
                                            data-hf-nombre="<%= hfRefNombreUni.ClientID %>"
                                            data-lbl-cliente="<%= lblIdCliente.ClientID %>"
                                            data-txt-ext-nombre="<%= txtRefExtNombreUni.ClientID %>"
                                            data-txt-ext-id="<%= txtRefExtIdUni.ClientID %>"
                                            data-txt-ext-tel="<%= txtRefExtTelUni.ClientID %>"
                                            data-txt-ext-correo="<%= txtRefExtCorreoUni.ClientID %>"
                                            data-txt-ext-obs="<%= txtRefExtObsUni.ClientID %>">
                                            <div class="ref-card-kicker"><i class="fa fa-users" aria-hidden="true"></i> Información del referido (opcional)</div>
                                            <div style="display:grid; grid-template-columns: minmax(210px, 1fr) minmax(280px, 2fr); gap: 14px; align-items: start;">
                                                <div class="form-group" style="margin:0;">
                                                    <label class="label-modern">PARENTESCO DEL REFERIDO:</label>
                                                    <asp:DropDownList ID="ddlRefParentescoUni" runat="server" CssClass="input-modern-full">
                                                        <asp:ListItem Value="">ninguno</asp:ListItem>
                                                        <asp:ListItem Value="AMISTAD">AMISTAD</asp:ListItem>
                                                        <asp:ListItem Value="FAMILIAR">FAMILIAR</asp:ListItem>
                                                        <asp:ListItem Value="CONOCIDO">CONOCIDO</asp:ListItem>
                                                        <asp:ListItem Value="RECOMENDACION">RECOMENDACIÓN</asp:ListItem>
                                                        <asp:ListItem Value="OTRO">OTRO</asp:ListItem>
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
                                                        <asp:ListItem Value="amigo de">amigo de</asp:ListItem>
                                                        <asp:ListItem Value="amiga de">amiga de</asp:ListItem>
                                                    </asp:DropDownList>
                                                </div>
                                                <div class="form-group" style="margin:0;">
                                                    <label class="label-modern">NOMBRE DEL REFERIDO:</label>
                                                    <div class="ref-search-wrap">
                                                        <i class="fa fa-search ref-search-icon" aria-hidden="true"></i>
                                                        <input type="text" id="txtRefBuscarUni" class="input-modern-full ref-search-input" autocomplete="off"
                                                            placeholder="Clic para ver clientes o escriba nombre / cédula..." />
                                                        <button type="button" id="btnRefLimpiarUni" class="ref-search-clear" title="Limpiar selección">&times;</button>
                                                    </div>
                                                </div>
                                            </div>
                                            <div id="divRefNuevoExterno" class="ref-ext-box" style="display:none;">
                                                <div style="font-size:12px;font-weight:700;color:#92400e;margin-bottom:10px;"><i class="fa fa-user-plus" aria-hidden="true"></i> Registrar nuevo referido externo (NO se crea registro en CLIENTES)</div>
                                                <div style="display:grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 10px;">
                                                    <div class="form-group" style="margin:0;">
                                                        <label class="label-modern">Nombre completo *:</label>
                                                        <asp:TextBox ID="txtRefExtNombreUni" runat="server" CssClass="input-modern-full client-name-uppercase" MaxLength="200" placeholder="Obligatorio" />
                                                    </div>
                                                    <div class="form-group" style="margin:0;">
                                                        <label class="label-modern">Cédula / RUC (opcional):</label>
                                                        <asp:TextBox ID="txtRefExtIdUni" runat="server" CssClass="input-modern-full" MaxLength="20" />
                                                    </div>
                                                    <div class="form-group" style="margin:0;">
                                                        <label class="label-modern">Teléfono (opcional):</label>
                                                        <asp:TextBox ID="txtRefExtTelUni" runat="server" CssClass="input-modern-full" MaxLength="50" />
                                                    </div>
                                                    <div class="form-group" style="margin:0;">
                                                        <label class="label-modern">Correo (opcional):</label>
                                                        <asp:TextBox ID="txtRefExtCorreoUni" runat="server" CssClass="input-modern-full" MaxLength="150" />
                                                    </div>
                                                    <div class="form-group" style="margin:0; grid-column: 1 / -1;">
                                                        <label class="label-modern">Observación (opcional):</label>
                                                        <asp:TextBox ID="txtRefExtObsUni" runat="server" CssClass="input-modern-full" MaxLength="500" />
                                                    </div>
                                                </div>
                                                <div style="display:flex;gap:8px;margin-top:10px;flex-wrap:wrap;">
                                                    <button type="button" id="btnConfirmarExtUni" class="ref-ext-btn">Confirmar y seleccionar</button>
                                                    <button type="button" id="btnCancelarExtUni" class="ref-ext-cancel">Cancelar</button>
                                                </div>
                                            </div>
                                            <div style="margin-top: 12px;">
                                                <label class="label-modern">REFERIDOS AGREGADOS:</label>
                                                <asp:TextBox ID="txtReferidosResumenUni" runat="server" CssClass="input-modern-full textarea-style" TextMode="MultiLine" Rows="2" ReadOnly="true" placeholder="Sin referido seleccionado (opcional). Las fechas de ingreso y caducidad (+365 días) se calculan automáticamente al guardar." />
                                                <asp:Label ID="lblRefVigenciaAutoUni" runat="server" style="display:block; margin-top:4px; font-size:12px; color:#475569;" />
                                            </div>
                                        </div>
                                    </asp:Panel>

                                </div>
                            </div>
                        </div>
                        <asp:Panel ID="Panel4" runat="server" Visible="False" CssClass="commercial-client-variant commercial-client-variant--natural">
                            <div class="main-container-modern tw-admin-shell commercial-section commercial-section--natural crm-section" data-commercial-section="persona-natural">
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
                                            <asp:TextBox ID="txtNIdentNat" runat="server" AutoPostBack="True" CssClass="input-modern-full" MaxLength="13" OnTextChanged="txtNIdentNat_TextChanged" autocomplete="nope"></asp:TextBox>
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
                                            <telerik:RadDatePicker ID="txtFechaNac" runat="server" Width="100%" AutoPostBack="True" Culture="es-ES" OnSelectedDateChanged="txtFechaNac_SelectedDateChanged" MinDate="1910-01-01">
                                                <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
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

                                        <div class="form-group" style="display:none;">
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

                                        <div class="form-group" style="display:none;">
                                            <label class="label-modern">Nombre del referido:</label>
                                            <div style="display: flex; gap: 6px; align-items: center;">
                                                <asp:TextBox ID="txtReferenciaNombreNat" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                                <button type="button" class="icon-action-button commercial-add-referido" style="width: 30px; height: 30px;" aria-label="Agregar referido de persona natural" title="Agregar referido" onclick="return agregarReferido('<%= ddlReferenciaRelacionNat.ClientID %>', '<%= txtReferenciaNombreNat.ClientID %>', '<%= txtReferidoGT.ClientID %>', 'txtReferidosListaNat');">+</button>
                                            </div>
                                        </div>

                                        <div class="form-group" style="display:none;">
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
                                                <asp:ImageButton ID="btnCorreo" runat="server" ImageUrl="~/imagenes/agregar.png" Width="24px" Height="24px" OnClick="btnCorreo_Click" CssClass="icon-action-button" AlternateText="Agregar correo electr&oacute;nico" ToolTip="Agregar correo electr&oacute;nico" />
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
                                                <asp:ImageButton ID="btnTelfFijo" runat="server" ImageUrl="~/imagenes/agregar.png" Width="24px" Height="24px" OnClick="btnTelfFijo_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono fijo" ToolTip="Agregar tel&eacute;fono fijo" />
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
                                                <asp:ImageButton ID="btnTelfMovil" runat="server" ImageUrl="~/imagenes/agregar.png" Width="24px" Height="24px" OnClick="btnTelfMovil_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono m&oacute;vil" ToolTip="Agregar tel&eacute;fono m&oacute;vil" />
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

                                    <div style="display: flex; justify-content: flex-end; padding: 20px; border-top: 1px solid #e2e8f0; margin-top: 20px;">
                                        <a href="javascript:void(0);" class="btn-modern btn-primary" style="text-decoration: none; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-credenciales', 2)">Siguiente &rarr;</a>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="Panel3" runat="server" Visible="False" CssClass="commercial-client-variant commercial-client-variant--company">
                            <div class="main-container-modern tw-admin-shell commercial-section commercial-section--company crm-section" data-commercial-section="sociedad">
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
                                                <asp:TextBox ID="txtNumIdSoc" runat="server" AutoPostBack="True" CssClass="input-modern-full" MaxLength="13" OnTextChanged="txtNumIdSoc_TextChanged" autocomplete="nope"></asp:TextBox>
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

                                        <div class="row-grid" style="grid-template-columns: 1fr 2fr; display:none;">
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
                                        <h3>PERSONAS DE CONTACTO</h3>
                                    </div>

                                    <div class="service-grid-layout crm-form-grid">
                                        <div>
                                            <div class="form-group">
                                                <label class="label-modern">Cargo</label>
                                                <asp:DropDownList ID="ddlCargoSoc" runat="server" CssClass="input-modern-full">
                                                    <asp:ListItem Text="Representante Legal" Value="Representante Legal" Selected="True"></asp:ListItem>
                                                    <asp:ListItem Text="Contador" Value="Contador"></asp:ListItem>
                                                    <asp:ListItem Text="Otra persona" Value="Otra persona"></asp:ListItem>
                                                </asp:DropDownList>
                                            </div>
                                            <div style="display:flex; gap:15px; margin-bottom:15px;">
                                                <div class="form-group" style="flex:1; margin-bottom:0;">
                                                    <label class="label-modern">Nombres</label>
                                                    <asp:TextBox ID="txtNombresContactoSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                                </div>
                                                <div class="form-group" style="flex:1; margin-bottom:0;">
                                                    <label class="label-modern">Apellidos</label>
                                                    <asp:TextBox ID="txtApellidosContactoSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="form-group">
                                                <label class="label-modern">Dirección</label>
                                                <asp:TextBox ID="txtDireccionSoc" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            </div>
                                        </div>

                                        <div>
                                            <div class="form-group">
                                                <label class="label-modern">Correo Electronico</label>
                                                <div class="flex-row-wrap" style="margin-bottom: 5px;">
                                                    <asp:TextBox ID="txtEmailSoc" runat="server" CssClass="input-modern-mid" Style="flex: 1"></asp:TextBox>
                                                    <asp:ImageButton ID="btnCorreo0" runat="server" ImageUrl="~/imagenes/agregar.png" Width="20px" Height="20px" OnClick="btnCorreo0_Click" CssClass="icon-action-button" AlternateText="Agregar correo del contacto" ToolTip="Agregar correo del contacto" />
                                                </div>
                                                <telerik:RadGrid ID="rdgCorreo0" runat="server" OnItemCommand="rdgCorreo0_ItemCommand" ShowHeader="false">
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
                                                    <asp:ImageButton ID="btnTelfFijo0" runat="server" ImageUrl="~/imagenes/agregar.png" Width="20px" Height="20px" OnClick="btnTelfFijo0_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono fijo del contacto" ToolTip="Agregar tel&eacute;fono fijo del contacto" />
                                                </div>
                                                <telerik:RadGrid ID="rdgTelfFijo0" runat="server" OnItemCommand="rdgTelfFijo0_ItemCommand" ShowHeader="false">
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
                                                    <asp:ImageButton ID="btnTelfMovil0" runat="server" ImageUrl="~/imagenes/agregar.png" Width="20px" Height="20px" OnClick="btnTelfMovil0_Click" CssClass="icon-action-button" AlternateText="Agregar tel&eacute;fono m&oacute;vil del contacto" ToolTip="Agregar tel&eacute;fono m&oacute;vil del contacto" />
                                                </div>
                                                <telerik:RadGrid ID="rdgTelfMovil0" runat="server" OnItemCommand="rdgTelfMovil0_ItemCommand" ShowHeader="false">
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

                                      <div style="text-align: center; padding: 20px; border-top: 1px solid #f1f5f9; width: 100%;">
                                          <asp:Label ID="lblIdContacto" runat="server" Visible="False"></asp:Label>
                                          <asp:LinkButton ID="ImageButton2" runat="server" OnClick="btnAgregar0_Click" CssClass="btn-modern" Style="background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important; padding: 8px 16px; border-radius: 4px; text-decoration: none;"><i class="fa fa-plus"></i> Agregar Persona</asp:LinkButton>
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
                                    <div style="display: flex; justify-content: flex-end; padding: 20px; border-top: 1px solid #e2e8f0; margin-top: 20px;">
                                        <a href="javascript:void(0);" class="btn-modern btn-primary" style="text-decoration: none; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-credenciales', 2)">Siguiente &rarr;</a>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="Panel2" runat="server" CssClass="commercial-client-related commercial-client-related--credentials">
                            <div id="sec-credenciales" class="main-container-modern tw-admin-shell commercial-section commercial-section--credentials crm-section" data-commercial-section="credenciales" style="display:none;">
                                <div class="main-card-service commercial-section-card crm-section-body" style="margin-top: 20px;">
                                    <div class="section-header-modern commercial-section-header crm-section-header">
                                        <h3 class="label label-info" style="font-size: 14px">CLAVES Y CONTRASENAS</h3>
                                    </div>

                                    <div style="padding: 20px;">
                                        <div class="credentials-form-grid">

                                            <div class="form-group" id="grupoInstitucion">
                                                <label class="label-modern">Institución / Empresa</label>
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
                                                <asp:DropDownList ID="ddlSistemaFacturacion" runat="server" CssClass="input-modern-full" Width="100%" onchange="actualizarContrasenaEfact();">
                                                    <asp:ListItem Value="">Seleccione un sistema</asp:ListItem>
                                                    <asp:ListItem Value="Efact">Efact</asp:ListItem>
                                                    <asp:ListItem Value="Iconta">Iconta</asp:ListItem>
                                                    <asp:ListItem Value="Contifico">Contifico</asp:ListItem>
                                                    <asp:ListItem Value="Perseo">Perseo</asp:ListItem>
                                                    <asp:ListItem Value="Fenix">Fenix</asp:ListItem>
                                                </asp:DropDownList>
                                            </div>

                                            <div class="form-group" id="grupoUsuario">
                                                <label class="label-modern">Usuario:</label>
                                                <asp:TextBox ID="txtUsuario" runat="server" CssClass="input-modern-full" Height="20px" Width="100%" oninput="usuarioSriSugerido = '';"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoContrasena">
                                                <label id="lblContrasenaCliente" class="label-modern">Contrasena:</label>
                                                <asp:TextBox ID="txtContrasena" runat="server" CssClass="input-modern-full" Width="100%"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoUsuarioAdicional">
                                                <label class="label-modern">Usuario Adicional:</label>
                                                <asp:TextBox ID="txtAdicional" runat="server" CssClass="input-modern-full" MaxLength="50" Width="100%"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoDatosAdicionales">
                                                <label id="lblDatosAdicionales" class="label-modern">Datos adicionales:</label>
                                                <asp:TextBox ID="txtDatosAdicionales" runat="server" CssClass="input-modern-full" MaxLength="100" Width="100%"></asp:TextBox>
                                            </div>


                                            <div class="credentials-add-action" id="grupoAccionCredencial">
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

                                                        <telerik:GridButtonColumn CommandName="Editar" Text="Editar" UniqueName="Editar" ButtonType="ImageButton" ImageUrl="~/imagenes/editar.png">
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
                                    <div style="display: flex; justify-content: space-between; padding: 20px; border-top: 1px solid #e2e8f0; margin-top: 20px;">
                                        <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-informacion-general', 1)">&larr; Regresar</a>
                                        <a href="javascript:void(0);" class="btn-modern btn-primary" style='<%= string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? "display:none;" : "" %>text-decoration: none; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;' onclick="updateTabs('sec-servicios', 3)">Siguiente &rarr;</a>
                                        <asp:Button ID="btnGuardarDesdeCredenciales" runat="server" Text="Guardar y continuar" CssClass="btn-modern btn-primary" OnClick="btnGuardarSuperior_Click" OnPreRender="MostrarGuardadoComercial" />
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        <div id='<%= string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? "client-final-actions" : "sec-servicios" %>' class="main-container-modern tw-admin-shell commercial-section commercial-section--services crm-section" data-commercial-section='<%= string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? "" : "servicios" %>' style='<%= string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase) ? "" : "display:none;" %>'>
                            <div class="main-card-service commercial-section-card crm-section-body" style="margin-top: 20px;">
                                <asp:PlaceHolder ID="pnlServiciosClienteEnDesuso" runat="server" OnPreRender="OcultarServiciosClienteEnComercial">
                                <div class="section-header-modern commercial-section-header crm-section-header">
                                    <h3 class="label label-info" style="font-size: 14px; font-weight: bold">TIPO DE SERVICIO</h3>
                                </div>

                                <div style="padding: 20px;">
                                    <div class="service-grid-layout crm-form-grid" style="grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; align-items: flex-end;">

                                        <div class="form-group">
                                            <asp:Label ID="lblPeriodicidad" runat="server" Text="Agregar periodicidad:" CssClass="label-modern"></asp:Label>
                                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" CssClass="input-modern-full">
                                                <%--AutoPostBack="True" OnSelectedIndexChanged="ddlPeriodicidad_SelectedIndexChanged"--%>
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
                                            <telerik:RadDatePicker ID="txtInicioServicio" runat="server" AutoPostBack="False" Culture="es-ES" DateInput-DateFormat="dd/MM/yyyy" MinDate="1920-01-01" Width="100%">
                                                <Calendar Culture="es-ES" EnableWeekends="True" FastNavigationNextText="&amp;lt;&amp;lt;" UseColumnHeadersAsSelectors="False" UseRowHeadersAsSelectors="False"></Calendar>
                                                <DateInput AutoPostBack="False" DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy" LabelWidth="40%">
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
                                            <asp:ImageButton ID="ImageButton5" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="ImageButton5_Click" Width="30px" CssClass="icon-action-button" AlternateText="Agregar servicio" ToolTip="Agregar servicio" />
                                        </div>
                                    </div>

                                    <div class="form-group" style="margin-top: 15px;">
                                        <label class="label-modern">Observacion:</label>
                                        <asp:TextBox ID="txtObs" runat="server" CssClass="input-modern-full" Width="99%"></asp:TextBox>
                                    </div>

                                    <div style="margin-top: 16px; padding: 14px 16px; background: #f8fafc; border: 1px solid #cbd5e1; border-radius: 10px;">
                                        <div style="font-size: 11px; font-weight: 800; letter-spacing: .06em; text-transform: uppercase; color: #0369a1; margin-bottom: 10px;">Tarifas de servicios recurrentes (USD)</div>
                                        <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(175px, 1fr)); gap: 12px;">
                                            <div class="form-group" style="margin: 0;">
                                                <label class="label-modern">Nómina:</label>
                                                <asp:TextBox ID="txtTarifaNomina" runat="server" CssClass="input-modern-full" placeholder="0.00" type="number" step="0.01" min="0"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin: 0;">
                                                <label class="label-modern">IVA mensual:</label>
                                                <asp:TextBox ID="txtTarifaDevIva1" runat="server" CssClass="input-modern-full" placeholder="0.00" type="number" step="0.01" min="0"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin: 0;">
                                                <label class="label-modern">IVA semestral:</label>
                                                <asp:TextBox ID="txtTarifaDevIva2" runat="server" CssClass="input-modern-full" placeholder="0.00" type="number" step="0.01" min="0"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin: 0;">
                                                <label class="label-modern">Reporte ingresos y egresos:</label>
                                                <asp:TextBox ID="txtTarifaIngEgr" runat="server" CssClass="input-modern-full" placeholder="0.00" type="number" step="0.01" min="0"></asp:TextBox>
                                            </div>
                                            <div class="form-group" style="margin: 0;">
                                                <label class="label-modern">Gestión contable:</label>
                                                <asp:TextBox ID="txtTarifaConta" runat="server" CssClass="input-modern-full" placeholder="0.00" type="number" step="0.01" min="0"></asp:TextBox>
                                            </div>
                                        </div>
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

                                </asp:PlaceHolder>
                                <div class="record-actions-sticky commercial-action-bar crm-action-bar" role="group" aria-label="Acciones finales del cliente" style="text-align: center; padding: 20px;">
                                    <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none; margin: 0 10px; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-credenciales', 2)">&larr; Regresar</a>
                                    
                                    <asp:ImageButton ID="ImageButton4" runat="server" Visible="false" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" Width="35px" CssClass="icon-save-button" AlternateText="Guardar cliente" />

                                    <asp:Button ID="btnEliminar" runat="server" CssClass="tw-record-link" OnClick="btnEliminar_Click"
                                        OnClientClick="if (!confirm('Esta seguro?')) return false;" Text="Eliminar" Visible="False" style="margin: 0 10px;" />

                                    <asp:Button ID="btnLimpiar" runat="server" CausesValidation="False" CssClass="tw-record-link"
                                        OnClick="btnLimpiar_Click" Text="Nuevo" Visible="False" style="margin: 0 10px;" />
                                </div>
                            </div>
                        </div>
                    </asp:Panel>

                </div>
                <telerik:RadWindow ID="RadWindow1" runat="server" Width="800px" Height="500px">
                    <ContentTemplate>
                        <asp:Label ID="lblIdOrden" runat="server"></asp:Label>
                        <div class="summary-container-modern" style="width: 95%; margin: 20px auto;">
                            <div style="text-align: center; background-color: cornflowerblue; color: white; padding: 15px; border-radius: 8px 8px 0 0; box-shadow: 0 2px 4px rgba(0,0,0,0.1);">
                                <h2 style="margin: 0; font-size: 1.5rem; font-weight: bold; letter-spacing: 1px;">ORDENES REGISTRADAS</h2>
                            </div>

                            <div class="grid-box" style="background-color: white; padding: 10px; border: 1px solid #e2e8f0; border-radius: 0 0 8px 8px;">
                                <telerik:RadGrid ID="rdgOrdenes" runat="server" Culture="es-ES" OnItemCommand="rdgOrdenes_ItemCommand" CssClass="modern-radgrid">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False">
                                        <Columns>
                                            <%-- COLUMNAS OCULTAS (Mantienen la lÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³gica del Code Behind) --%>
                                            <telerik:GridBoundColumn Display="false" DataField="sec" FilterControlAltText="Filter sec column" HeaderText="sec" SortExpression="sec" UniqueName="sec"></telerik:GridBoundColumn>

                                            <%-- COLUMNAS VISIBLES --%>
                                            <telerik:GridBoundColumn DataField="ASESOR" FilterControlAltText="Filter ASESOR column" HeaderText="ASESOR" SortExpression="ASESOR" UniqueName="ASESOR"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="AGENCIA" FilterControlAltText="Filter AGENCIA column" HeaderText="AGENCIA" SortExpression="AGENCIA" UniqueName="AGENCIA"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="apellidoPaterno" FilterControlAltText="Filter apellidoPaterno column" HeaderText="APELLIDO PATERNO" SortExpression="apellidoPaterno" UniqueName="apellidoPaterno"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="apellidoMaterno" FilterControlAltText="Filter apellidoMaterno column" HeaderText="APELLIDO MATERNO" SortExpression="apellidoMaterno" UniqueName="apellidoMaterno"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Nombre1" FilterControlAltText="Filter Nombre1 column" HeaderText="Nombre1" SortExpression="PRIMER NOMBRE" UniqueName="Nombre1"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Nombre2" FilterControlAltText="Filter Nombre2 column" HeaderText="Nombre2" SortExpression="SEGUNDO NOMBRE" UniqueName="Nombre2"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="fecha" DataType="System.DateTime" FilterControlAltText="Filter fecha column" HeaderText="FECHA" SortExpression="fecha" UniqueName="fecha"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Servicio" FilterControlAltText="Filter Servicio column" HeaderText="SERVICIO" SortExpression="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodos" FilterControlAltText="Filter periodos column" HeaderText="PERIODOS" SortExpression="periodos" UniqueName="periodos"></telerik:GridBoundColumn>

                                            <telerik:GridBoundColumn DataField="valor" DataType="System.Decimal" FilterControlAltText="Filter valor column" HeaderText="VALOR" SortExpression="valor" UniqueName="valor"></telerik:GridBoundColumn>

                                            <%-- BLOQUE DE DATOS TÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã‚Â°CNICOS OCULTOS (Absolutamente necesarios para el servidor) --%>
                                            <telerik:GridBoundColumn DataField="estado" Display="false" FilterControlAltText="Filter estado column" HeaderText="estado" SortExpression="estado" UniqueName="estado"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="obs" Display="false" FilterControlAltText="Filter obs column" HeaderText="obs" SortExpression="obs" UniqueName="obs"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaObs" Display="false" DataType="System.DateTime" FilterControlAltText="Filter fechaObs column" HeaderText="fechaObs" SortExpression="fechaObs" UniqueName="fechaObs"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="horaObs" Display="false" FilterControlAltText="Filter horaObs column" HeaderText="horaObs" SortExpression="horaObs" UniqueName="horaObs"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Obs2" Display="false" FilterControlAltText="Filter Obs2 column" HeaderText="Obs2" SortExpression="Obs2" UniqueName="Obs2"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="cargadoSRI" Display="false" FilterControlAltText="Filter cargadoSRI column" HeaderText="cargadoSRI" SortExpression="cargadoSRI" UniqueName="cargadoSRI"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaCarga" Display="false" DataType="System.DateTime" FilterControlAltText="Filter fechaCarga column" HeaderText="fechaCarga" SortExpression="fechaCarga" UniqueName="fechaCarga"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="pagoRealizado" Display="false" DataType="System.Decimal" FilterControlAltText="Filter pagoRealizado column" HeaderText="pagoRealizado" SortExpression="pagoRealizado" UniqueName="pagoRealizado"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="usu_nombre" Display="false" FilterControlAltText="Filter usu_nombre column" HeaderText="usu_nombre" SortExpression="usu_nombre" UniqueName="usu_nombre"></telerik:GridBoundColumn>

                                            <%-- COLUMNA DE ACCIÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…â€œN --%>
                                            <telerik:GridButtonColumn ButtonType="LinkButton" Text="Seleccionar" CommandName="Seleccionar" UniqueName="SeleccionarColumn">
                                                <ItemStyle ForeColor="CornflowerBlue" Font-Bold="true" />
                                            </telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                            </div>
                        </div>

                    </ContentTemplate>
                </telerik:RadWindow>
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
    </div>

    <!-- Modal Exito Creacion Cliente -->
    <div id="modalExito" class="modal-exito-overlay" style="display: none;">
        <div class="modal-exito-content">
            <div class="modal-exito-icon">
                <svg viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg" style="width: 60px; height: 60px;">
                    <circle cx="12" cy="12" r="12" fill="#e8f2ff"/>
                    <path d="M16 8L10.5 13.5L8 11" stroke="#1e527a" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
            </div>
            <h2 style="color: #1a237e; font-size: 22px; font-weight: bold; margin-bottom: 10px;">Cliente creado exitosamente</h2>
            <p id="mensajeExitoCliente" style="color: #5f6368; font-size: 15px; margin-bottom: 25px;">La información del cliente ha sido guardada correctamente.</p>
            <hr style="border-top: 1px solid #e0e0e0; margin-bottom: 25px;" />
            <asp:PlaceHolder ID="pnlAccesoServicioModal" runat="server" OnPreRender="OcultarServiciosClienteEnComercial">
            <p style="color: #3c4043; font-size: 15px; margin-bottom: 25px; font-weight: 500; display: flex; align-items: center; justify-content: center; gap: 10px;">
                <span style="display: inline-block; background-color: #e8f2ff; color: #1e527a; border-radius: 50%; width: 24px; height: 24px; text-align: center; line-height: 24px; font-weight: bold; font-size: 18px;">+</span>
                ¿Desea agregar un servicio para este cliente?
            </p>
            </asp:PlaceHolder>
            <div style="display: flex; justify-content: center; gap: 15px;">
                <button type="button" id="btnFinalizarModal" class="btn-modern btn-secondary" style="background: white; color: #1a73e8; border: 1px solid #1a73e8; padding: 10px 30px; border-radius: 5px; cursor: pointer; font-weight: 500; font-size: 14px;">Finalizar</button>
                <asp:PlaceHolder ID="pnlBotonServicioModal" runat="server" OnPreRender="OcultarServiciosClienteEnComercial">
                <button type="button" id="btnAgregarServicioModal" class="btn-modern btn-primary" style="background: #1a73e8; color: white; border: none; padding: 10px 30px; border-radius: 5px; cursor: pointer; font-weight: 500; font-size: 14px;">+ Agregar servicio</button>
                </asp:PlaceHolder>
            </div>
        </div>
    </div>

    <style>
    .modal-exito-overlay {
        position: fixed;
        top: 0; left: 0; width: 100%; height: 100%;
        background-color: rgba(0,0,0,0.5);
        z-index: 10000;
        display: flex;
        align-items: center;
        justify-content: center;
    }
    .modal-exito-content {
        background-color: white;
        padding: 40px;
        border-radius: 10px;
        text-align: center;
        box-shadow: 0 4px 25px rgba(0,0,0,0.2);
        width: 450px;
        max-width: 90%;
        font-family: 'Inter', sans-serif;
    }
    .modal-exito-icon {
        margin-bottom: 20px;
    }
    #modalExito button {
        background: #e8f2ff !important;
        color: #1e527a !important;
        border: 1px solid #b8d3eb !important;
        box-shadow: none !important;
    }
    #modalExito button:hover {
        background: #d8eaff !important;
    }
    </style>

    <script>
        function mostrarModalExito(urlFinalizar, urlServicios, confirmacionEfact) {
            var modal = document.getElementById('modalExito');
            if(modal) {
                document.getElementById('mensajeExitoCliente').textContent = confirmacionEfact || 'La información del cliente ha sido guardada correctamente.';
                modal.style.display = 'flex';
                document.getElementById('btnFinalizarModal').onclick = function() {
                    window.location.href = urlFinalizar;
                };
                var agregarServicio = document.getElementById('btnAgregarServicioModal');
                if (agregarServicio) agregarServicio.onclick = function() {
                    window.location.href = urlServicios;
                };
            }
        }
    </script>
    <script src="<%= ResolveUrl("~/Scripts/clientes-navegacion.js?v=20261015") %>"></script>
</asp:Content>

