<%@ Page Title="" Language="C#" LCID="1033" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Clientes.aspx.cs" Inherits="AspxMvc.Formulario_web1" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content2" ContentPlaceHolderID="head" runat="server">
    <script type="text/javascript">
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
        }

        function inicializarCamposInstitucion() {
            var select = document.getElementById("<%= ddlInstitucion.ClientID %>");
            if (select) actualizarCamposInstitucion(select, false);
        }

        function bindIdentificacionValidation(ddlId, txtId) {
            var ddl = document.getElementById(ddlId);
            var txt = document.getElementById(txtId);
            if (!ddl || !txt) return;

            function applyValidation() {
                if (ddl.selectedIndex < 0) return;
                var selectedText = ddl.options[ddl.selectedIndex].text.toUpperCase();
                var valDropdown = ddl.options[ddl.selectedIndex].value;
                var val = txt.value;

                if (selectedText.indexOf('CED') !== -1 || valDropdown === '05' || valDropdown === '02') {
                    txt.maxLength = 10;
                    txt.value = val.replace(/[^0-9]/g, '').substring(0, 10);
                } else if (selectedText.indexOf('RUC') !== -1 || valDropdown === '04' || valDropdown === '01') {
                    txt.maxLength = 13;
                    txt.value = val.replace(/[^0-9]/g, '').substring(0, 13);
                } else if (selectedText.indexOf('PASAPORTE') !== -1 || valDropdown === '06') {
                    txt.maxLength = 20; 
                    txt.value = val.replace(/[^0-9a-zA-Z]/g, ''); 
                } else {
                    txt.maxLength = 13; 
                }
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
        function updateTabs(targetId, stepIndex) {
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
              if (target) {
                  target.scrollIntoView();
                  var inputs = target.querySelectorAll('input[type="text"], select');
                  if(inputs.length > 0) inputs[0].focus();
              }
              return false;
          }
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
                <div class="commercial-workflow crm-reference-layout commercial-workflow--clients commercial-page commercial-page--clients commercial-client-create" style="font-size: 13px; width: 95%; margin: 0 auto">

                    <div class="header-minimalist tw-admin-header crm-page-header">
                        <div class="header-content">
                            <nav class="commercial-breadcrumb crm-page-kicker" aria-label="Ruta de navegaci&oacute;n">
                                <span>Comercial</span>
                                <span aria-hidden="true">/</span>
                                <span aria-current="page">Nuevo cliente</span>
                            </nav>
                            <span class="header-subtitle">Administracion de Clientes</span>
                            <h1 id="client-create-title" class="main-title">Nuevo Cliente</h1>
                            <p class="commercial-page-description crm-page-description">Registra la informaci&oacute;n general, identificaci&oacute;n, contactos y servicios del cliente.</p>
                            <%-- <div class="status-badge">MÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³dulo de FacturaciÃƒÆ’Ã†â€™Ãƒâ€šÃ‚Â³n</div>--%>
                        </div>
                    </div>
                    <div class="record-actions-top tw-record-actions commercial-action-bar commercial-action-bar--top crm-action-bar" role="group" aria-label="Acciones del cliente">
                        <asp:Button ID="btnGuardarSuperior" runat="server" Text="Guardar y continuar" CssClass="tw-record-link" OnClick="btnGuardarSuperior_Click" />
                        <a class="tw-record-link" href="../GestionTributaria/ClientesReporte.aspx">Consultar clientes</a>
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
                                                <asp:DropDownList ID="ddlSistemaFacturacion" runat="server" CssClass="input-modern-full" Width="100%">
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
                                                <asp:TextBox ID="txtUsuario" runat="server" CssClass="input-modern-full" Height="20px" Width="100%"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoUsuarioAdicional">
                                                <label class="label-modern">Usuario Adicional:</label>
                                                <asp:TextBox ID="txtAdicional" runat="server" CssClass="input-modern-full" MaxLength="50" Width="100%"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoDatosAdicionales">
                                                <label id="lblDatosAdicionales" class="label-modern">Datos adicionales:</label>
                                                <asp:TextBox ID="txtDatosAdicionales" runat="server" CssClass="input-modern-full" MaxLength="100" Width="100%"></asp:TextBox>
                                            </div>

                                            <div class="form-group" id="grupoContrasena">
                                                <label class="label-modern">Contrasena:</label>
                                                <asp:TextBox ID="txtContrasena" runat="server" CssClass="input-modern-full" Width="100%"></asp:TextBox>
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
                                        <a href="javascript:void(0);" class="btn-modern btn-primary" style="text-decoration: none; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-servicios', 3)">Siguiente &rarr;</a>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        <div id="sec-servicios" class="main-container-modern tw-admin-shell commercial-section commercial-section--services crm-section" data-commercial-section="servicios" style="display:none;">
                            <div class="main-card-service commercial-section-card crm-section-body" style="margin-top: 20px;">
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
                                    <a href="javascript:void(0);" class="btn-modern btn-secondary" style="text-decoration: none; margin: 0 10px; background: #0056b3 !important; background-image: none !important; border-color: #0056b3 !important; color: white !important;" onclick="updateTabs('sec-credenciales', 2)">&larr; Regresar</a>
                                    
                                    <asp:ImageButton ID="ImageButton4" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" Width="35px" Style="margin: 0 10px;" CssClass="icon-save-button" AlternateText="Guardar cliente" ToolTip="Guardar cliente" />

                                    <asp:Button ID="btnEliminar" runat="server" CssClass="tw-record-link" OnClick="btnEliminar_Click"
                                        OnClientClick="if (!confirm('Esta seguro?')) return false;" Text="Eliminar" Visible="False" Style="margin: 0 10px;" />

                                    <asp:Button ID="btnLimpiar" runat="server" CausesValidation="False" CssClass="tw-record-link"
                                        OnClick="btnLimpiar_Click" Text="Nuevo" Visible="False" Style="margin: 0 10px;" />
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
                    <circle cx="12" cy="12" r="12" fill="#E6F4EA"/>
                    <path d="M16 8L10.5 13.5L8 11" stroke="#137333" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
                </svg>
            </div>
            <h2 style="color: #1a237e; font-size: 22px; font-weight: bold; margin-bottom: 10px;">Cliente creado exitosamente</h2>
            <p style="color: #5f6368; font-size: 15px; margin-bottom: 25px;">La información del cliente ha sido guardada correctamente.</p>
            <hr style="border-top: 1px solid #e0e0e0; margin-bottom: 25px;" />
            <p style="color: #3c4043; font-size: 15px; margin-bottom: 25px; font-weight: 500; display: flex; align-items: center; justify-content: center; gap: 10px;">
                <span style="display: inline-block; background-color: #E6F4EA; color: #137333; border-radius: 50%; width: 24px; height: 24px; text-align: center; line-height: 24px; font-weight: bold; font-size: 18px;">+</span> 
                ¿Desea agregar un servicio para este cliente?
            </p>
            <div style="display: flex; justify-content: center; gap: 15px;">
                <button type="button" id="btnFinalizarModal" class="btn-modern btn-secondary" style="background: white; color: #1a73e8; border: 1px solid #1a73e8; padding: 10px 30px; border-radius: 5px; cursor: pointer; font-weight: 500; font-size: 14px;">Finalizar</button>
                <button type="button" id="btnAgregarServicioModal" class="btn-modern btn-primary" style="background: #1a73e8; color: white; border: none; padding: 10px 30px; border-radius: 5px; cursor: pointer; font-weight: 500; font-size: 14px;">+ Agregar servicio</button>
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
    </style>

    <script>
        function mostrarModalExito(urlFinalizar, urlServicios) {
            var modal = document.getElementById('modalExito');
            if(modal) {
                modal.style.display = 'flex';
                document.getElementById('btnFinalizarModal').onclick = function() {
                    window.location.href = urlFinalizar;
                };
                document.getElementById('btnAgregarServicioModal').onclick = function() {
                    window.location.href = urlServicios;
                };
            }
        }
    </script>
</asp:Content>

