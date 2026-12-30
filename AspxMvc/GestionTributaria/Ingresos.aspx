<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Ingresos.aspx.cs" Inherits="AspxMvc.GestionTributaria.Ingresos" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <title>Información de ventas | Declaración de IVA</title>
    <meta name="description" content="" />
    <meta name="viewport" content="width=device-width" />

    <%--    <link href='http://fonts.googleapis.com/css?family=Open+Sans:300italic,400italic,600italic,700italic,800italic,400,300,600,700,800' rel='stylesheet' type='text/css' />

    <link rel="stylesheet" href="../css/bootstrap.css" />
    <link rel="stylesheet" href="../css/font-awesome.css" />
    <link rel="stylesheet" href="../css/templatemo_style.css" />
    <link rel="stylesheet" href="../css/templatemo_misc.css" />
    <link rel="stylesheet" href="../css/flexslider.css" />
    <link rel="stylesheet" href="../css/testimonails-slider.css" />

    <script src="../js/vendor/modernizr-2.6.1-respond-1.1.0.min.js"></script>--%>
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

        /* Ajuste para pantallas pequeÃ±as */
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
            background: #5f99cf;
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

        /* Estilos globales para inputs en modo edicion de Telerik (GridBoundColumn/GridTemplateColumn) */
        .modern-radgrid .rgEditRow > td > input[type="text"],
        .modern-radgrid .rgEditRow > td > span > input[type="text"],
        .modern-radgrid .rgEditRow > td > div > input[type="text"] {
            border: 1px solid #e2e8f0 !important;
            border-radius: 4px !important;
            padding: 4px 6px !important;
            font-size: 12px !important;
            color: #1e293b !important;
            width: calc(100% - 8px);
            box-sizing: border-box;
            background-color: #fff;
            box-shadow: inset 0 1px 2px rgba(0,0,0,0.05);
            transition: border-color 0.15s ease-in-out;
        }

            .modern-radgrid .rgEditRow > td > input[type="text"]:focus {
                border-color: #3b82f6 !important;
                outline: none !important;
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
        var activeFocusId = null;

        var forceFullPostBack = false;
        function DisableAjaxForExport() {
            forceFullPostBack = true;
            // Ocultar agresivamente cualquier overlay que intente aparecer
            var intervalId = setInterval(function () {
                var docs = [document];
                try { if (window.parent && window.parent !== window) docs.push(window.parent.document); } catch(e){}
                
                docs.forEach(function(doc) {
                    var overlays = doc.querySelectorAll(".raDiv, .RadAjax, .k-loading-mask, .k-overlay");
                    for (var i = 0; i < overlays.length; i++) {
                        overlays[i].style.setProperty("display", "none", "important");
                        overlays[i].style.setProperty("opacity", "0", "important");
                    }
                });
                for (var i = 0; i < overlays.length; i++) {
                    overlays[i].style.setProperty("display", "none", "important");
                    overlays[i].style.setProperty("opacity", "0", "important");
                }
            }, 200);

            // Detener el agresivo después de 5 segundos
            setTimeout(function () {
                clearInterval(intervalId);
            }, 5000);
        }

        function exportarExcel() {
    try {
        var lbl = document.querySelector('[id$=lblIdMovimiento]');
        if (!lbl) { alert('Error: No se encontro ID de movimiento'); return; }
        var idMov = (lbl.innerText || lbl.textContent).trim();
        if (!idMov) return;
        
        var url = window.location.pathname.toLowerCase().indexOf('compras') >= 0 
                  ? '/GestionTributaria/ExportComprasExcel.ashx?idMov=' 
                  : '/GestionTributaria/ExportIngresosExcel.ashx?idMov=';
        url += encodeURIComponent(idMov);
        
        // Usar FETCH API para descargar el blob silenciosamente (cero recargas, cero pensador)
        fetch(url)
        .then(function(response) {
            if (!response.ok) throw new Error('Error de red');
            var filename = "Exportacion.xlsx";
            var disposition = response.headers.get('content-disposition');
            if (disposition && disposition.indexOf('filename=') !== -1) {
                var matches = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/.exec(disposition);
                if (matches != null && matches[1]) filename = matches[1].replace(/['"]/g, '');
            }
            return response.blob().then(function(blob) { return { blob: blob, filename: filename }; });
        })
        .then(function(data) {
            var a = document.createElement('a');
            var objUrl = window.URL.createObjectURL(data.blob);
            a.href = objUrl;
            a.download = data.filename;
            document.body.appendChild(a);
            a.click();
            setTimeout(function() {
                window.URL.revokeObjectURL(objUrl);
                document.body.removeChild(a);
            }, 100);
        })
        .catch(function(err) { alert('Error exportando: ' + err.message); });
    } catch(ex) {
        alert('Error: ' + ex.message);
    }
}

        function onRequestStart(sender, args) {
            if (forceFullPostBack) {
                args.set_enableAjax(false);
                forceFullPostBack = false;
                return;
            }
            var target = args.get_eventTarget();
            var arg = args.get_eventArgument();
            if ((target != null && target.indexOf("Export") >= 0) || (arg != null && arg.indexOf("Export") >= 0)) {
                args.set_enableAjax(false);
            }
        }

        var prmInitialized = false;
        function pageLoad() {
            if (!prmInitialized) {
                var prm = Sys.WebForms.PageRequestManager.getInstance();
                prm.add_beginRequest(function (sender, args) {
                    if (document.activeElement && document.activeElement.id) {
                        activeFocusId = document.activeElement.id;
                    } else {
                        activeFocusId = null;
                    }
                });
                prm.add_endRequest(function (sender, args) {
                    if (activeFocusId) {
                        setTimeout(function () {
                            var el = document.getElementById(activeFocusId);
                            if (el) {
                                var x = window.scrollX, y = window.scrollY;
                                el.focus({ preventScroll: true });
                                window.scrollTo(x, y);
                            }
                        }, 50);
                    }
                });
                prmInitialized = true;
            }
        }

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Enter') {
                var target = e.target;
                if (target.tagName === 'INPUT' || target.tagName === 'SELECT') {
                    if (target.type !== 'submit' && target.type !== 'button' && target.type !== 'image') {
                        e.preventDefault();
                        var focusable = Array.from(document.querySelectorAll('input:not([type="hidden"]):not([disabled]):not([readonly]), select:not([disabled]), textarea:not([disabled])'))
                            .filter(el => el.offsetWidth > 0 && el.offsetHeight > 0);
                        var index = focusable.indexOf(target);
                        if (index > -1 && index + 1 < focusable.length) {
                            var nextEl = focusable[index + 1];
                            var x = window.scrollX, y = window.scrollY;
                            nextEl.focus({ preventScroll: true });
                            window.scrollTo(x, y);
                        }
                    }
                }
            }
        }, true);
    </script>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820-3" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .ixml-backdrop { display: none; position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); z-index: 10050; align-items: center; justify-content: center; padding: 18px; }
        .ixml-backdrop.open { display: flex; }
        .ixml-modal { background: #ffffff; border-radius: 12px; width: 100%; max-width: 1120px; max-height: 90vh; display: flex; flex-direction: column; box-shadow: 0 24px 48px rgba(15, 23, 42, 0.25); overflow: hidden; font-family: 'Inter', 'Segoe UI', sans-serif; color: #0f172a; }
        .ixml-head { display: flex; align-items: center; justify-content: space-between; padding: 16px 22px; border-bottom: 1px solid #e2e8f0; background: #f8fafc; }
        .ixml-head h4 { margin: 0; font-size: 1.05rem; font-weight: 700; color: #0f172a; }
        .ixml-head p { margin: 3px 0 0; font-size: 0.8rem; color: #64748b; }
        .ixml-close { background: none; border: 1px solid #cbd5e1; border-radius: 6px; width: 32px; height: 32px; font-size: 18px; color: #475569; cursor: pointer; line-height: 1; }
        .ixml-close:hover { background: #e2e8f0; color: #0f172a; }
        .ixml-body { padding: 18px 22px; overflow-y: auto; flex: 1; }
        .ixml-drop { border: 2px dashed #cbd5e1; border-radius: 10px; padding: 18px; text-align: center; background: #f8fafc; margin-bottom: 14px; transition: border-color .15s, background .15s; }
        .ixml-drop.drag { border-color: #2563eb; background: #eff6ff; }
        .ixml-drop-actions { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; justify-content: center; margin-top: 10px; }
        .ixml-btn { border: none; border-radius: 6px; padding: 8px 16px; font-weight: 600; font-size: 0.85rem; cursor: pointer; transition: opacity .15s, background .15s; }
        .ixml-btn:disabled { opacity: 0.55; cursor: not-allowed; }
        .ixml-btn-primary { background: #2563eb; color: #fff; }
        .ixml-btn-success { background: #059669; color: #fff; }
        .ixml-btn-secondary { background: #e2e8f0; color: #1e293b; }
        .ixml-summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(125px, 1fr)); gap: 10px; margin-bottom: 14px; }
        .ixml-kpi { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 10px 12px; }
        .ixml-kpi-label { font-size: 0.72rem; color: #64748b; text-transform: uppercase; font-weight: 600; }
        .ixml-kpi-val { font-size: 1.25rem; font-weight: 800; color: #0f172a; margin-top: 2px; }
        .ixml-table-wrap { border: 1px solid #e2e8f0; border-radius: 8px; overflow: auto; max-height: 360px; }
        .ixml-table { width: 100%; border-collapse: collapse; font-size: 0.78rem; min-width: 920px; }
        .ixml-table th { position: sticky; top: 0; background: #f1f5f9; color: #334155; font-weight: 700; text-align: left; padding: 8px 10px; border-bottom: 1px solid #cbd5e1; white-space: nowrap; }
        .ixml-table td { padding: 7px 10px; border-bottom: 1px solid #f1f5f9; vertical-align: top; }
        .ixml-badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-weight: 700; font-size: 0.68rem; white-space: nowrap; }
        .ixml-b-ok { background: #dcfce7; color: #166534; }
        .ixml-b-pend { background: #dbeafe; color: #1e40af; }
        .ixml-b-dup { background: #fef3c7; color: #92400e; }
        .ixml-b-err { background: #fee2e2; color: #991b1b; }
        .ixml-foot { display: flex; align-items: center; justify-content: space-between; gap: 12px; padding: 14px 22px; border-top: 1px solid #e2e8f0; background: #f8fafc; }
    </style>
</head>
<body class="flow-embedded-page flow-sales-page">
    <form id="form1" runat="server">
        <div class="flow-stage-header">
            <span class="flow-stage-icon" aria-hidden="true">
                <svg viewBox="0 0 24 24">
                    <path d="M4 19V9M10 19V5M16 19v-7M3 19h18" />
                    <path d="m16 7 3-3 2 2" />
                </svg></span>
            <div class="flow-stage-copy">
                <h1>Información de ventas</h1>
                <p>Registre y revise comprobantes emitidos, notas de crédito y retenciones del período.</p>
            </div>
            <span class="flow-stage-badge">Declaración de IVA</span>
        </div>
        <telerik:RadScriptManager ID="RadScriptManager1" runat="server" AsyncPostBackTimeout="3600">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>

        </telerik:RadScriptManager>
        <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
        <div style="width: 100%">
            <%--  <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">--%>
            <clientevents onrequeststart="onRequestStart" />


            <div class="header-minimalist" style="display: none">
                <div class="header-content">
                    <span class="header-subtitle">Cliente
            <asp:Label ID="Label1" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="Label2" runat="server" Visible="False"></asp:Label>
                    </span>

                    <h2 class="main-title"></h2>

                    <div style="margin-top: 15px; display: flex; justify-content: center; gap: 10px;">
                        <asp:ImageButton ID="ImageButton8" runat="server"
                            ImageUrl="~/imagenes/retroceder.png"
                            OnClick="ImageButton8_Click"
                            Visible="False"
                            Style="width: 30px; transition: transform 0.2s;"
                            onmouseover="this.style.transform='scale(1.1)'"
                            onmouseout="this.style.transform='scale(1)'" />

                        <asp:ImageButton ID="ImageButton7" runat="server"
                            ImageUrl="~/imagenes/avanzar.png"
                            OnClick="ImageButton1_Click"
                            Visible="False"
                            Style="width: 30px; transition: transform 0.2s;"
                            onmouseover="this.style.transform='scale(1.1)'"
                            onmouseout="this.style.transform='scale(1)'" />
                    </div>

                    <div class="status-badge">Información General</div>
                </div>
            </div>

            <div class="col-md-12">

                <telerik:RadTabStrip ID="RadTabStrip1" runat="server" CausesValidation="False" MultiPageID="RadMultiPage2" RenderMode="Lightweight" SelectedIndex="1" Skin="Windows7">
                    <Tabs>

                        <telerik:RadTab Selected="True" Text="Ventas y comprobantes" Width="200px">
                        </telerik:RadTab>
                        <telerik:RadTab Text="NOTAS DE CREDITO" Width="200px">
                        </telerik:RadTab>
                        <telerik:RadTab Text="Retenciones recibidas" Width="200px">
                        </telerik:RadTab>
                    </Tabs>
                </telerik:RadTabStrip>

            </div>

            <telerik:RadMultiPage ID="RadMultiPage2" runat="server" CssClass="innerMultiPage" SelectedIndex="1">
                <telerik:RadPageView ID="INGRESO" runat="server" Selected="true">
                    <div class="main-card-service" style="margin-bottom: 20px;">
                        <div class="section-header-modern" style="display: flex; justify-content: space-between; align-items: center; padding: 15px 20px;">
                            <div style="display: flex; align-items: center; gap: 12px;">
                                <span class="card-icon-modern" aria-hidden="true">
                                    <svg viewBox="0 0 24 24">
                                        <path d="M4 19V9M10 19V5M16 19v-7M3 19h18" />
                                        <path d="m16 7 3-3 2 2" />
                                    </svg></span>
                                <div>
                                    <h3 style="margin: 0; font-size: 1.15rem; font-weight: 700; color: #0f172a; text-transform: uppercase;">Ventas y comprobantes
                                            <asp:Label ID="lblNombre" runat="server"></asp:Label></h3>
                                    <p class="flow-section-copy">Registre sus facturas de venta.</p>
                                </div>
                            </div>
                            <div style="display: flex; gap: 10px; align-items: center;">
                                                                
                                
                                                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="exportarExcel(); return false;" class="flow-action-link" style="color: #1e527a; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/ms-excel.png" style="vertical-align: middle; margin-right: 5px;"/> Exportar a Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="document.getElementById('fileUpload_Ingresos').click(); return false;" class="flow-action-link" style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/import.png" style="vertical-align: middle; margin-right: 5px;"/> Importar Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="abrirModalImportarPdfVentas(); return false;" class="flow-action-link" style="color: #0369a1; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer; white-space: nowrap;">&#128196; Importar PDF</a>
                                </div>
                                <div class="flow-soft-action">
                                    <span class="flow-inline-icon" aria-hidden="true">
                                        <svg viewBox="0 0 24 24">
                                            <path d="M3 9h18L12 3 3 9Z" />
                                            <path d="M5 10v8m4-8v8m6-8v8m4-8v8M3 21h18" />
                                        </svg></span>
                                    <asp:LinkButton ID="btnConsultarSRI" runat="server" OnClick="btnConsultarSRI_Click" CssClass="flow-action-link">Consultar SRI</asp:LinkButton>
                                </div>
                                <asp:Button ID="btnMostrarFormulario" runat="server" Text="Registrar ingreso" OnClick="btnMostrarFormulario_Click"
                                    style="background: #2563eb; color: #ffffff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: 0.875rem; cursor: pointer;" />
                                <telerik:RadButton ID="RadButton1" runat="server" ButtonType="SkinnedButton" Skin="Silk"
                                    ConfirmSettings-ConfirmText="EstÃ¡ seguro de registrar facturas faltantes?"
                                    OnClick="RadButton1_Click" Text="Verificar Facturas Faltantes">
                                </telerik:RadButton>
                            </div>
                        </div>

                        <%-- Top New Record Form (toggle visibility) --%>
                        <asp:Panel ID="pnlFormularioNuevo" runat="server" Visible="false" Style="background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 20px;">
                            <div style="background: #fff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                                <div style="font-weight: 700; font-size: 0.95rem; color: #1e293b; margin-bottom: 15px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">Datos de la Factura de Venta</div>

                                <%-- Row 1: Fecha de emisiï¿½n, No. Factura, RUC, Razï¿½n Social, Concepto --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                    <div class="form-group" style="margin-bottom: 0; width: 140px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Fecha de Emisión</label>
                                        <telerik:RadDatePicker ID="txtFechaEmi0" runat="server" RenderMode="Lightweight" Width="100%" AutoPostBack="True" OnSelectedDateChanged="txtFechaEmi0_SelectedDateChanged" ClientEvents-OnDateSelected="function(s,e){ var t = document.getElementById(s.get_element().id.replace('txtFechaEmi0', 'txtSerie')); if(t) t.focus(); }">
                                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                        </telerik:RadDatePicker>
                                        <asp:Label ID="lblValidaFecha" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 170px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">No. Factura</label>
                                        <div style="display: flex; gap: 4px;">
                                            <asp:TextBox ID="txtSerie" runat="server" CssClass="input-modern" placeholder="Serie" MaxLength="6" Width="50px"></asp:TextBox>
                                            <asp:TextBox ID="txtNumFac" runat="server" CssClass="input-modern" placeholder="Número" MaxLength="9" Width="80px"></asp:TextBox>
                                            <asp:Label ID="lblNumFacInt" runat="server" Visible="False"></asp:Label>
                                        </div>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 150px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">RUC</label>
                                        <asp:TextBox ID="txtRuc" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnTextChanged="txtRuc_TextChanged" placeholder="Ej: 123456789001" Width="90%"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Razón Social</label>
                                        <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="input-modern-full" placeholder="Buscar cliente" Width="90%"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Concepto</label>
                                        <asp:TextBox ID="txtConcepto" runat="server" CssClass="input-modern-full" placeholder="Concepto" Width="90%"></asp:TextBox>
                                        <asp:ListBox ID="lstConcepto" runat="server" Visible="False"></asp:ListBox>
                                    </div>
                                </div>

                                <%-- Row 2: Base, Tarifa, IVA, Casilla, Actividad aplicada, Venta a crï¿½dito --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; align-items: flex-end; margin-bottom: 15px;">
                                    <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base ($)</label>
                                        <asp:TextBox ID="txtBase" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBase_TextChanged" placeholder="0.00"></asp:TextBox>

                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 90px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tarifa (%)</label>
                                        <asp:DropDownList ID="ddlTarifa" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlTarifa_SelectedIndexChanged"></asp:DropDownList>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 110px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">IVA ($)</label>
                                        <asp:TextBox ID="txtIva" runat="server" CssClass="input-price" placeholder="0.00"></asp:TextBox>
                                        <asp:TextBox ID="txtValorIva" runat="server" CssClass="input-price" placeholder="0.00" Style="display: none;"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 100px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Casilla</label>
                                        <asp:DropDownList ID="ddlCasilla" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlCasilla_SelectedIndexChanged"></asp:DropDownList>

                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Actividad aplicada</label>
                                        <asp:DropDownList ID="ddlTipoFac" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFac_SelectedIndexChanged" Width="100%"></asp:DropDownList>
                                        <asp:Label ID="lblMensajeTipoAct" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; display: flex; align-items: center; gap: 6px; height: 38px;">
                                        <asp:CheckBox ID="chkVentasCredito" runat="server" AutoPostBack="True" OnCheckedChanged="chkVentasCredito_CheckedChanged" Style="transform: scale(1.2); cursor: pointer;" />
                                        <label class="label-modern" style="font-size: .85rem; font-weight: 600; margin-bottom: 0;">Venta a crédito</label>
                                        <asp:TextBox ID="txtVentasCredito" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtVentasCredito_TextChanged" Style="display: none;"></asp:TextBox>
                                        <asp:CheckBox ID="chkAnulado" runat="server" Style="display: none;" />
                                    </div>
                                </div>
                                <asp:Label ID="lblCasilla" runat="server"></asp:Label>
                                <div style="display: flex; justify-content: flex-end; gap: 10px; border-top: 1px solid #f1f5f9; padding-top: 12px;">
                                    <asp:Button ID="btnOcultarFormulario" runat="server" Text="Cancelar" OnClick="btnOcultarFormulario_Click" Style="background: #64748b; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: .85rem; cursor: pointer;" />
                                    <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabarFac_Click" Width="34px" ToolTip="Guardar Registro" />
                                </div>
                            </div>

                        </asp:Panel>
                    </div>

                    <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblIdIngreso" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblIdMovimiento" runat="server" Text="0" Style="display:none;"></asp:Label>




                    <%-- Hidden summary labels --%>
                    <div id="pnlTotalesResumen" runat="server" style="display: none;" visible="false">
                        <asp:Label ID="lblSumaBaseConIva" runat="server" Text="0.00" Visible="false"></asp:Label>
                        <asp:Label ID="lblSumaIva" runat="server" Text="0.00" Visible="false"></asp:Label>
                        <asp:Label ID="lblSumaBaseSinIva" runat="server" Text="0.00" Visible="false"></asp:Label>
                    </div>

                    <asp:Panel ID="Panel1" runat="server">
                        <%--ScrollBars="Auto" Height="500px"--%>
                        <div class="summary-container-modern">
                            <div class="modern-grid-wrapper">
                                <div class="flow-grid-heading">
                                    <div class="flow-grid-heading-main">
                                        <span class="flow-grid-heading-icon" aria-hidden="true">
                                            <svg viewBox="0 0 24 24">
                                                <path d="M4 5h16v14H4z" />
                                                <path d="M4 10h16M9 10v9M15 10v9" />
                                            </svg></span>
                                        <div>
                                            <strong>Comprobantes del período</strong>
                                            <small>Ordene, filtre y revise cada registro antes de continuar.</small>
                                        </div>
                                    </div>
                                    <span class="flow-grid-hint">Edición disponible desde Acciones</span>
                                </div>
                                <div class="flow-grid-toolbar">
                                    <span class="label-modern" style="font-weight: bold; color: #475569; margin-bottom: 0;">Ordenar por:</span>
                                    <div style="display: flex; align-items: center; gap: 5px;">
                                        <asp:CheckBox ID="chkOrdenarRuc" runat="server" AutoPostBack="true" OnCheckedChanged="chkOrdenar_CheckedChanged" Text=" RUC" Checked="true" CssClass="label-modern" />
                                        <asp:DropDownList ID="ddlDirRuc" runat="server" AutoPostBack="true" OnSelectedIndexChanged="chkOrdenar_CheckedChanged" CssClass="grid-select" Style="padding: 2px 5px; font-size: 13px; height: auto;">
                                            <asp:ListItem Value="ASC">Ascendente</asp:ListItem>
                                            <asp:ListItem Value="DESC" Selected="True">Descendente</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>
                                    <div style="display: flex; align-items: center; gap: 5px;">
                                        <asp:CheckBox ID="chkOrdenarFecha" runat="server" AutoPostBack="true" OnCheckedChanged="chkOrdenar_CheckedChanged" Text=" Fecha" Checked="true" CssClass="label-modern" />
                                        <asp:DropDownList ID="ddlDirFecha" runat="server" AutoPostBack="true" OnSelectedIndexChanged="chkOrdenar_CheckedChanged" CssClass="grid-select" Style="padding: 2px 5px; font-size: 13px; height: auto;">
                                            <asp:ListItem Value="ASC" Selected="True">Ascendente</asp:ListItem>
                                            <asp:ListItem Value="DESC">Descendente</asp:ListItem>
                                        </asp:DropDownList>
                                    </div>

                                    <div class="form-group" style="margin-bottom: 0; display: flex; align-items: center; gap: 10px;">
                                        <span class="label-modern" style="margin-bottom: 0;">Filtros:</span>
                                        <div class="flex-row-wrap flow-filter-pills">
                                            <asp:RadioButton ID="chkTodas" runat="server" AutoPostBack="True" Checked="True" GroupName="1" OnCheckedChanged="chkTodas_CheckedChanged" Text="Todas" />
                                            <%--   <asp:RadioButton ID="chkSinRegistro" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkSinRegistro_CheckedChanged" Text="Sin Registro" />--%>
                                            <asp:RadioButton ID="chkRevisados" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkRevisados_CheckedChanged" Text="Revisadas" />
                                            <asp:RadioButton ID="chkSinRevisar" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkSinRevisar_CheckedChanged" Text="Sin Revisar" />
                                        </div>
                                    </div>
                                </div>

                                <%-- <asp:Panel ID="PanelScrollFactura" runat="server" ScrollBars="Auto" Height="500px" Width="100%">--%>
                                <div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;" data-filtros-auto="1">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Concepto</label>
        <asp:TextBox ID="txtFiltroConcepto_Fac" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div>
        <asp:Button ID="btnBuscarFac" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscarFac_Click"  data-consultar-auto="1" CausesValidation="false"/>
        <asp:Button ID="btnLimpiarFac" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiarFac_Click" />
    </div>
</div>
<telerik:RadGrid ID="rdgFactura" runat="server" Culture="es-ES" OnItemDataBound="rdgFactura_ItemDataBound"
                                    OnItemCommand="rdgFactura_ItemCommand"
                                    OnUpdateCommand="rdgFactura_UpdateCommand"
                                    OnCancelCommand="rdgFactura_CancelCommand"
                                    OnNeedDataSource="rdgFactura_NeedDataSource"
                                    OnPageIndexChanged="rdgFactura_PageIndexChanged"
                                    OnPageSizeChanged="rdgFactura_PageSizeChanged"
                                    AllowSorting="False"
                                    RenderMode="Lightweight"
                                    CssClass="modern-radgrid" Font-Size="Small" MasterTableView-PageSize="50">

                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />

                                    <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="false">
                                        <Excel Format="Biff" />
                                    </ExportSettings>
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" EditMode="InPlace" CommandItemDisplay="Top">
                                        <NoRecordsTemplate>
                                            <div class="flow-empty-state">
                                                <span class="flow-empty-state-icon" aria-hidden="true">
                                                    <svg viewBox="0 0 24 24">
                                                        <path d="M4 7h16v12H4z" />
                                                        <path d="M8 7V5h8v2M8 12h8m-8 4h5" />
                                                    </svg>
                                                </span>
                                                <strong>No hay registros en esta sección</strong>
                                                <span>Use las acciones superiores para registrar o importar Información del período.</span>
                                            </div>
                                        </NoRecordsTemplate>
                                        <CommandItemSettings ShowExportToExcelButton="false" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                                        <Columns>
                                            <%-- Hidden Keys --%>
                                            <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec" ReadOnly="True" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idMovimiento" DataType="System.Int32" Display="false" UniqueName="idMovimiento" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idServicio" DataType="System.Int32" Display="false" UniqueName="idServicio" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idCliente" DataType="System.Int32" Display="false" UniqueName="idCliente" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="numDocumento" DataType="System.Int32" Display="false" UniqueName="numDocumento" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion" AllowFiltering="false"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla" AllowFiltering="false"></telerik:GridBoundColumn>

                                            <%-- Column 1: Fecha de emisiï¿½n --%>
                                            <telerik:GridTemplateColumn DataField="fechaEmision" HeaderText="Fecha de Emisión" SortExpression="fechaEmision" UniqueName="fechaEmision">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblFechaEmisionGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.fechaEmision") %>'></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <telerik:RadDatePicker ID="dtpFechaEmisionEdit" runat="server" RenderMode="Lightweight" Width="105px" SelectedDate='<%# Eval("fechaEmision") != DBNull.Value && Eval("fechaEmision") != null ? Convert.ToDateTime(Eval("fechaEmision")) : (DateTime?)null %>'>
                                                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                                    </telerik:RadDatePicker>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 2: No. Factura --%>
                                            <telerik:GridTemplateColumn DataField="numFactura" HeaderText="No. Factura" SortExpression="numFactura">
                                                <ItemTemplate>
                                                    <asp:Label ID="txtSerieGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.serie") %>'></asp:Label>-<asp:Label ID="txtnumFacturaGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.numFactura") %>'></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <div style="display: flex; gap: 2px;">
                                                        <asp:TextBox ID="txtSerieGridEdit" runat="server" Text='<%# Eval("serie") %>' Width="42px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                        <asp:TextBox ID="txtnumFacturaGridEdit" runat="server" Text='<%# Eval("numFactura") %>' Width="72px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    </div>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 3: RUC --%>
                                            <telerik:GridTemplateColumn DataField="ruc" HeaderText="RUC" SortExpression="ruc" HeaderStyle-Width="110px">
                                                <ItemTemplate>
                                                    <asp:Label ID="txtRucGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.ruc") %>'></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:TextBox ID="txtRucGridEdit" runat="server" Text='<%# Eval("ruc") %>' Width="100px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 4: Razï¿½n Social --%>
                                            <telerik:GridTemplateColumn DataField="razonSocial" HeaderText="Razón Social" SortExpression="razonSocial">
                                                <ItemTemplate>
                                                    <asp:Label ID="txtRazonSocialGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.razonSocial") %>' Width="130px"></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:TextBox ID="txtRazonSocialGridEdit" runat="server" Text='<%# Eval("razonSocial") %>' Width="130px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 5: Concepto --%>
                                            <telerik:GridTemplateColumn DataField="concepto" HeaderText="Concepto" SortExpression="concepto" HeaderStyle-Width="150px">
                                                <ItemTemplate>
                                                    <asp:LinkButton ID="txtconceptoGrid" runat="server" CommandName="concepto" Font-Underline="true" ForeColor="#006699" Text='<%# DataBinder.Eval(Container, "DataItem.concepto") %>' Width="120px"></asp:LinkButton>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:TextBox ID="txtconceptoGridEdit" runat="server" Text='<%# Eval("concepto") %>' Width="120px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 6: Base ($) --%>
                                            <telerik:GridTemplateColumn DataField="base" SortExpression="base">
                                                <HeaderTemplate>
                                                    <div style="text-align: center;">
                                                        Base<br />
                                                        <span style="font-weight: normal; font-size: 11px; color: #64748b;">$</span>
                                                    </div>
                                                </HeaderTemplate>
                                                <ItemTemplate>
                                                    <asp:Label ID="txtBaseGrid" runat="server" Text='<%# Convert.ToDecimal(Eval("base") == DBNull.Value || Eval("base") == null ? 0 : Eval("base")) > 0 ? DataBinder.Eval(Container, "DataItem.base") : DataBinder.Eval(Container, "DataItem.base") %>'></asp:Label>
                                                    <asp:Label ID="txtBaseGridCred" runat="server" Text='<%# Convert.ToDecimal(Eval("ventasCredIva") == DBNull.Value || Eval("ventasCredIva") == null ? 0 : Eval("ventasCredIva")) > 0 ? DataBinder.Eval(Container, "DataItem.ventasCredIva") : DataBinder.Eval(Container, "DataItem.ventasCredIva") %>' Visible="false"></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:TextBox ID="txtBaseGridEdit" runat="server" Text='<%# (Eval("base") != DBNull.Value && Convert.ToDecimal(Eval("base")) > 0) ? Eval("base") : Eval("base") %>' Width="60px" CssClass="input-price" Style="padding: 2px 4px; font-size: 12px;" AutoPostBack="true" OnTextChanged="txtBaseGridEdit_TextChanged"></asp:TextBox>
                                                    <asp:TextBox ID="txtBaseGridEditCred" runat="server" Text='<%# (Eval("ventasCredIva") != DBNull.Value && Convert.ToDecimal(Eval("ventasCredIva")) > 0) ? Eval("ventasCredIva") : Eval("ventasCredIva") %>' Width="60px" CssClass="input-price" Style="padding: 2px 4px; font-size: 12px;" Visible="false" AutoPostBack="true" OnTextChanged="txtBaseGridEdit_TextChanged"></asp:TextBox>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 7: Tarifa (%) --%>
                                            <telerik:GridTemplateColumn DataField="tarifa" SortExpression="tarifa" UniqueName="tarifa_template">
                                                <HeaderTemplate>
                                                    <div style="text-align: center;">
                                                        Tarifa<br />
                                                        <span style="font-weight: normal; font-size: 11px; color: #64748b;">%</span>
                                                    </div>
                                                </HeaderTemplate>
                                                <ItemTemplate>
                                                    <asp:Label ID="lblTarifaGrid" runat="server" Text='<%# Eval("tarifa") != DBNull.Value && Eval("tarifa") != null ? (Eval("tarifa").ToString() + "%") : "0%" %>'></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:DropDownList ID="ddlTarifaGridEdit" runat="server" Width="55px" Style="font-size: 12px;" AutoPostBack="True" OnSelectedIndexChanged="ddlTarifaGridEdit_SelectedIndexChanged"></asp:DropDownList>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 8: IVA ($) --%>
                                            <telerik:GridTemplateColumn DataField="valorIva" SortExpression="valorIva">
                                                <HeaderTemplate>
                                                    <div style="text-align: center;">
                                                        IVA<br />
                                                        <span style="font-weight: normal; font-size: 11px; color: #64748b;">$</span>
                                                    </div>
                                                </HeaderTemplate>
                                                <ItemTemplate>
                                                    <asp:Label ID="txtValorAlIvaGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.valorAlIva") %>'></asp:Label>
                                                    <asp:Label ID="txtValorIvaCredGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.valorIva") %>' Visible="false"></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:TextBox ID="txtValorAlIvaGridEdit" runat="server" Text='<%# (Eval("valorAlIva") != DBNull.Value && Convert.ToDecimal(Eval("valorAlIva")) > 0) ? Eval("valorAlIva") : Eval("valorAlIva") %>' Width="60px"></asp:TextBox>
                                                    <asp:TextBox ID="txtValorIvaCredGridEdit" runat="server" Text='<%# Eval("valorIva") %>' Width="60px" CssClass="input-price" Style="padding: 2px 4px; font-size: 12px" Visible="false"></asp:TextBox>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 9: Casilla --%>
                                            <telerik:GridTemplateColumn DataField="casilla" HeaderText="Casilla" SortExpression="casilla" UniqueName="casilla_template">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlcasillaGrid" Font-Size="Small" runat="server" AutoPostBack="True" DataSourceID="SqlCasilla" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGrid_SelectedIndexChanged" Width="60px"></asp:DropDownList>
                                                    <asp:Label ID="lblCasillaGrid" runat="server" Visible="false"></asp:Label>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:DropDownList ID="ddlcasillaGridEdit" runat="server" Width="60px" Style="font-size: 12px;"></asp:DropDownList>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 10: Actividad aplicada --%>
                                            <telerik:GridTemplateColumn DataField="tipoFacturacion" HeaderText="Actividad aplicada" SortExpression="tipoFacturacion" UniqueName="tipoFacturacion_template">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddlTipoFacturacionGrid" Font-Size="Small" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged" Width="120px"></asp:DropDownList>
                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:DropDownList ID="ddlTipoFacturacionGridEdit" runat="server" Width="120px" Style="font-size: 12px;"></asp:DropDownList>
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 11: Venta a crï¿½dito --%>
                                            <telerik:GridTemplateColumn DataField="chkventasCredIva" HeaderText="Venta a crédito" SortExpression="chkventasCredIva">
                                                <ItemTemplate>
                                                    <asp:CheckBox ID="chkGridVentaCredito" runat="server" AutoPostBack="True" OnCheckedChanged="chkGridVentaCredito_CheckedChanged" Checked='<%# Convert.ToDecimal(Eval("ventasCredIva") == DBNull.Value || Eval("ventasCredIva") == null ? 0 : Eval("ventasCredIva")) > 0 %>' Style="transform: scale(1.1); cursor: pointer;" />

                                                </ItemTemplate>
                                                <EditItemTemplate>
                                                    <asp:CheckBox ID="chkGridVentaCreditoEdit" runat="server" Checked='<%# Convert.ToDecimal(Eval("ventasCredIva") == DBNull.Value || Eval("ventasCredIva") == null ? 0 : Eval("ventasCredIva")) > 0 %>' Style="transform: scale(1.1); cursor: pointer;" />
                                                </EditItemTemplate>
                                            </telerik:GridTemplateColumn>

                                            <%-- Column 12: Acciones --%>
                                            <telerik:GridEditCommandColumn ButtonType="ImageButton" UniqueName="EditCommandColumn"
                                                EditImageUrl="~/imagenes/editar.png" UpdateImageUrl="~/imagenes/GRABAR.png" CancelImageUrl="~/imagenes/retorno.png"
                                                HeaderText="Acciones" EditText="Editar" UpdateText="Guardar" CancelText="Cancelar">
                                            </telerik:GridEditCommandColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="¿Está seguro de eliminar el registro?" ImageUrl="~/imagenes/delete.png" UniqueName="Eliminar" HeaderText="">
                                            </telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                                <%-- </asp:Panel>--%>
                            </div>

                            <%-- DataSources --%>
                            <asp:SqlDataSource ID="SqlTipoFac" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idActividad], [descripcion] FROM [GTACTIVIDADESPARAM] where estado = 'true' and tipo in('I','T') order by descripcion"></asp:SqlDataSource>
                            <asp:SqlDataSource ID="sqlTarifa" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [valor], [descripcion] FROM [PORCENTAJEIVA] where estadoTributario = 'A' ORDER BY valor"></asp:SqlDataSource>
                            <asp:Label ID="lblErrores" runat="server" ForeColor="red"></asp:Label>
                            <asp:SqlDataSource ID="SqlCasilla" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idCasilla] FROM [GTCASILLAS] where ventas = 'true' ORDER BY idCasilla"></asp:SqlDataSource>
                        </div>
                    </asp:Panel>
                </telerik:RadPageView>
                <telerik:RadPageView ID="RadPageView1" runat="server">
                    <div class="main-card-service" style="margin-top: 25px;">
                        <div class="section-header-modern" style="display: flex; justify-content: space-between; align-items: center; padding: 15px 20px;">
                            <div style="display: flex; align-items: center; gap: 12px;">
                                <span class="card-icon-modern" aria-hidden="true">
                                    <svg viewBox="0 0 24 24">
                                        <path d="M6 3h9l3 3v15H6Z" />
                                        <path d="M14 3v4h4M14 13H9m0 0 2-2m-2 2 2 2" />
                                    </svg></span>
                                <div>
                                    <h3 style="margin: 0; font-size: 1.15rem; font-weight: 700; color: #0f172a; text-transform: uppercase;">Notas de crédito emitidas</h3>
                                    <p style="margin: 2px 0 0 0; font-size: 0.85rem; color: white">Registre sus notas de crédito.</p>
                                </div>
                            </div>
                            <div style="display: flex; gap: 10px; align-items: center;">
                                                                                                
                                
                                
                                
                                                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="exportarExcel(); return false;" class="flow-action-link" style="color: #1e527a; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/ms-excel.png" style="vertical-align: middle; margin-right: 5px;"/> Exportar a Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="document.getElementById('fileUpload_Ingresos').click(); return false;" class="flow-action-link" style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/import.png" style="vertical-align: middle; margin-right: 5px;"/> Importar Excel</a>
                                </div>
                                <asp:Button ID="btnMostrarFormularioNC" runat="server" Text="Registrar nota de crédito" OnClick="btnMostrarFormularioNC_Click"
                                    style="background: #2563eb; color: #ffffff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: 0.875rem; cursor: pointer;" />
                            </div>
                        </div>

                        <asp:Panel ID="pnlFormularioNuevoNC" runat="server" Visible="false" Style="background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 20px;">
                            <div style="background: #fff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                                <div style="font-weight: 700; font-size: 0.95rem; color: #1e293b; margin-bottom: 15px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">Datos de la Nota de crédito</div>

                                <%-- Row 1: Tipo Fac, Serie/NC, Fecha, Fac Afectada, N° Iden, Razón Social, Concepto --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                    <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tipo de Facturación</label>
                                        <asp:DropDownList ID="ddlTipoFac0" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 170px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Serie / No. NC</label>
                                        <div style="display: flex; gap: 4px;">
                                            <asp:TextBox ID="txtSerieNC" runat="server" CssClass="input-modern" MaxLength="6" Width="50px" placeholder="Serie"></asp:TextBox>
                                            <asp:TextBox ID="txtNumNC" runat="server" CssClass="input-modern" Width="80px" placeholder="Número"></asp:TextBox>
                                        </div>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 140px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Fecha de Emisión</label>
                                        <telerik:RadDatePicker ID="txtFechaNC" runat="server" RenderMode="Lightweight" Width="100%">
                                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                        </telerik:RadDatePicker>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">N° FACT (Serie/N°Fac)</label>
                                        <div style="display: flex; gap: 4px; align-items: center;">
                                            <asp:TextBox ID="txtSerieFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="6" OnTextChanged="txtSerieFacNC_TextChanged" Width="50px"></asp:TextBox>
                                            <span>/</span>
                                            <asp:TextBox ID="txtNumFacNC" runat="server" AutoPostBack="True" CssClass="input-modern" MaxLength="9" OnTextChanged="txtNumFacNC_TextChanged" Width="80px"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="lblVerificaFac" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 150px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">N° Identificación</label>
                                        <asp:TextBox ID="txtNumIdenNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnTextChanged="txtNumIdenNC_TextChanged" Width="90%"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Razón Social</label>
                                        <asp:TextBox ID="txtRazonNC" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Concepto</label>
                                        <asp:TextBox ID="txtConceptoNC" runat="server" CssClass="input-modern-full" Width="90%"></asp:TextBox>
                                        <asp:ListBox ID="lstConceptoNC" runat="server" Visible="False"></asp:ListBox>
                                    </div>
                                </div>

                                <%-- Row 2: Casilla, Tarifa, Base, IVA --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; align-items: flex-end; margin-bottom: 15px;">
                                    <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Casilla</label>
                                        <asp:DropDownList ID="ddlCasillaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlCasillaNC_SelectedIndexChanged"></asp:DropDownList>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 100px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tarifa (%)</label>
                                        <asp:DropDownList ID="ddlTarifaNC" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnSelectedIndexChanged="ddlTarifaNC_SelectedIndexChanged"></asp:DropDownList>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base ($)</label>
                                        <asp:TextBox ID="txtBaseNC" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBaseNC_TextChanged"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">IVA ($)</label>
                                        <asp:TextBox ID="txtIvaNC" runat="server" CssClass="input-price"></asp:TextBox>
                                    </div>
                                    <div style="margin-bottom: 0; margin-left: auto;">
                                        <asp:Label ID="lblCasillaNC" runat="server" CssClass="text-help" Style="display: block; font-style: italic; font-size: .75rem;"></asp:Label>
                                        <asp:Label ID="lblErroresNC" runat="server" ForeColor="Red" Font-Bold="true"></asp:Label>
                                    </div>
                                </div>

                                <div style="display: flex; justify-content: flex-end; gap: 10px; border-top: 1px solid #f1f5f9; padding-top: 12px;">
                                    <asp:Button ID="btnOcultarFormularioNC" runat="server" Text="Cancelar" OnClick="btnOcultarFormularioNC_Click" Style="background: #64748b; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: .85rem; cursor: pointer;" />
                                    <asp:ImageButton ID="btnGranaNC" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGranaNC_Click" Width="25px" ToolTip="Grabar NC" />
                                </div>
                            </div>
                        </asp:Panel>

                        <div class="modern-grid-wrapper" style="padding: 15px;">
                            <div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;" data-filtros-auto="1">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Concepto</label>
        <asp:TextBox ID="txtFiltroConcepto_NC" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div>
        <asp:Button ID="btnBuscarNC" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscarNC_Click"  data-consultar-auto="1" CausesValidation="false"/>
        <asp:Button ID="btnLimpiarNC" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiarNC_Click" />
    </div>
</div>
<telerik:RadGrid ID="rdgNC" runat="server" OnNeedDataSource="rdgNC_NeedDataSource" Culture="es-ES" OnItemCommand="rdgNC_ItemCommand" RenderMode="Lightweight" Skin="Silk"
                                OnUpdateCommand="rdgNC_UpdateCommand" OnCancelCommand="rdgNC_CancelCommand" OnItemDataBound="rdgNC_ItemDataBound" CssClass="modern-radgrid" Font-Size="Small">
                                <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="false">
                                    <Excel Format="Biff" />
                                </ExportSettings>
                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" EditMode="InPlace" CommandItemDisplay="Top">
                                    <NoRecordsTemplate>
                                        <div class="flow-empty-state">
                                            <span class="flow-empty-state-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24">
                                                    <path d="M4 7h16v12H4z" />
                                                    <path d="M8 7V5h8v2M8 12h8m-8 4h5" />
                                                </svg>
                                            </span>
                                            <strong>no hay registros en esta sección</strong>
                                            <span>Use las acciones superiores para registrar o importar Información del período.</span>
                                        </div>
                                    </NoRecordsTemplate>
                                    <CommandItemSettings ShowExportToExcelButton="false" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idMovimiento" Display="false" UniqueName="idMovimiento" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idServicio" Display="false" UniqueName="idServicio" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idCliente" Display="false" UniqueName="idCliente" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numDocumento" Display="false" UniqueName="numDocumento" AllowFiltering="false"></telerik:GridBoundColumn>

                                        <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Fecha Emisión" UniqueName="fechaEmision"></telerik:GridBoundColumn>

                                        <telerik:GridTemplateColumn HeaderText="N° NC">
                                            <ItemTemplate>
                                                <asp:Label ID="txtSerieGridNC" runat="server" Text='<%# Eval("serie") %>'></asp:Label>
                                                <asp:Label ID="txtnumCredGridNC" runat="server" Text='<%# Eval("numNotaCred") %>'></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <div style="display: flex; gap: 2px;">
                                                    <asp:TextBox ID="txtSerieGridNCEdit" runat="server" Text='<%# Eval("serie") %>' Width="42px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                    <asp:TextBox ID="txtnumFacturaGriNCdEdit" runat="server" Text='<%# Eval("numNotaCred") %>' Width="72px" CssClass="input-modern" Style="padding: 2px 4px; font-size: 12px;"></asp:TextBox>
                                                </div>
                                            </EditItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridTemplateColumn HeaderText="RUC" HeaderStyle-Width="110px">
                                            <ItemTemplate>
                                                <asp:Label ID="txtRucGridNC" runat="server" Text='<%# Eval("ruc") %>'></asp:Label>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridTemplateColumn HeaderText="Razón Social">
                                            <ItemTemplate>
                                                <asp:Label ID="txtRazonSocialGridNC" runat="server" Text='<%# Eval("razonSocial") %>'></asp:Label>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridTemplateColumn HeaderText="Concepto" HeaderStyle-Width="150px">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="txtconceptoGridNC" runat="server" Text='<%# Eval("concepto") %>' CssClass="link-modern"></asp:LinkButton>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridTemplateColumn HeaderText="Base" HeaderStyle-Width="70px">
                                            <ItemTemplate>
                                                <asp:Label ID="txtBaseGridNC" runat="server" Text='<%# Eval("base", "{0:N2}") %>'></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtBaseGridEditNC" runat="server" Text='<%# Eval("base") %>' Style="padding: 2px 4px; font-size: 12px;" CssClass="input-modern input-price" Width="60px" AutoPostBack="true"></asp:TextBox>
                                            </EditItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridTemplateColumn DataField="tarifa" HeaderText="Tarifa" UniqueName="tarifa_template" HeaderStyle-Width="60px">
                                            <ItemTemplate>
                                                <asp:Label ID="lblTarifaGridNC" runat="server" Text='<%# Eval("tarifa") %>'></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:DropDownList ID="ddlTarifaGridEditNC" runat="server" Width="55px" AutoPostBack="True" Style="font-size: 12px;"></asp:DropDownList>
                                            </EditItemTemplate>
                                        </telerik:GridTemplateColumn>


                                        <telerik:GridTemplateColumn HeaderText="IVA" HeaderStyle-Width="70px">
                                            <ItemTemplate>
                                                <asp:Label ID="txtValorAlIvaGridNC" runat="server" Text='<%# Eval("valorIva", "{0:N2}") %>'></asp:Label>
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtValorIvaGridEditNC" runat="server" Text='<%# Eval("valorIva") %>' Style="padding: 2px 4px; font-size: 12px;" CssClass="input-modern input-price" Width="60px"></asp:TextBox>
                                            </EditItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridTemplateColumn HeaderText="Casilla" HeaderStyle-Width="65px">
                                            <ItemTemplate>
                                                <asp:DropDownList ID="ddlcasillaGridNC" runat="server" AutoPostBack="True" DataSourceID="SqlDataSource3" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGridNC_SelectedIndexChanged" Width="60px" Style="font-size: 12px;"></asp:DropDownList>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridTemplateColumn HeaderText="Actividad Aplicada" UniqueName="colTipoFac" HeaderStyle-Width="120px">
                                            <ItemTemplate>
                                                <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid0_SelectedIndexChanged" Width="100%" Style="font-size: 12px;"></asp:DropDownList>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" UniqueName="tipoFacturacion" AllowFiltering="false"></telerik:GridBoundColumn>






                                        <telerik:GridTemplateColumn HeaderText="Casilla Detalle" HeaderStyle-Width="150px" Display="false" AllowFiltering="false">
                                            <ItemTemplate>
                                                <asp:Label ID="lblCasillaGridNC" runat="server" Width="100%"></asp:Label>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridBoundColumn DataField="casilla" Display="false" UniqueName="casilla" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="serieFac" HeaderText="Serie Fac." UniqueName="serieFac" HeaderStyle-Width="70px"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numFactura" HeaderText="N° Factura" UniqueName="numFactura"></telerik:GridBoundColumn>


                                        <telerik:GridEditCommandColumn ButtonType="ImageButton" UniqueName="EditCommandColumn" EditImageUrl="~/imagenes/editar.png" UpdateImageUrl="~/imagenes/GRABAR.png" CancelImageUrl="~/imagenes/cancelar.png"></telerik:GridEditCommandColumn>
                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eliminar la NC?" ImageUrl="~/imagenes/delete.png" UniqueName="Eliminar"></telerik:GridButtonColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                        </div>

                        <asp:SqlDataSource ID="SqlDataSource3" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idCasilla] FROM [GTCASILLAS] where notasCredVentas = 'true' ORDER BY idCasilla"></asp:SqlDataSource>
                    </div>
                </telerik:RadPageView>
                <telerik:RadPageView ID="RadPageView2" runat="server">
                    <div class="main-card-service" style="margin-top: 25px;">
                        <div class="section-header-modern" style="display: flex; justify-content: space-between; align-items: center; padding: 15px 20px;">
                            <div style="display: flex; align-items: center; gap: 12px;">
                                <span class="card-icon-modern" aria-hidden="true">
                                    <svg viewBox="0 0 24 24">
                                        <path d="M6 3h12v18l-3-2-3 2-3-2-3 2Z" />
                                        <path d="m9 14 6-6M9 9h.01M15 13h.01" />
                                    </svg></span>
                                <div>
                                    <h3 style="margin: 0; font-size: 1.15rem; font-weight: 700; color: #0f172a; text-transform: uppercase;">Retenciones recibidas</h3>
                                    <p style="margin: 2px 0 0 0; font-size: 0.85rem; color: white">Registre sus retenciones.</p>
                                </div>
                            </div>
                            <div style="display: flex; gap: 10px; align-items: center;">
                                <div class="flow-soft-action">
                                    <span class="flow-inline-icon" aria-hidden="true">
                                        <svg viewBox="0 0 24 24">
                                            <path d="M3 9h18L12 3 3 9Z" />
                                            <path d="M5 10v8m4-8v8m6-8v8m4-8v8M3 21h18" />
                                        </svg></span>
                                    <asp:LinkButton ID="btnConsultarSRIRet" runat="server" OnClick="btnConsultarSRIRet_Click" Style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none;">Consultar SRI (Retenciones)</asp:LinkButton>
                                </div>
                                                                                                
                                
                                
                                
                                                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="exportarExcel(); return false;" class="flow-action-link" style="color: #1e527a; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/ms-excel.png" style="vertical-align: middle; margin-right: 5px;"/> Exportar a Excel</a>
                                </div>
                                <div class="flow-soft-action" style="margin-right: 10px;">
                                    <a href="javascript:void(0);" onclick="document.getElementById('fileUpload_Ingresos').click(); return false;" class="flow-action-link" style="color: #2563eb; font-weight: 600; font-size: 0.875rem; text-decoration: none; cursor: pointer;"><img src="https://img.icons8.com/color/16/000000/import.png" style="vertical-align: middle; margin-right: 5px;"/> Importar Excel</a>
                                </div>
                                <asp:Button ID="btnMostrarFormularioRet" runat="server" Text="Registrar Retención" OnClick="btnMostrarFormularioRet_Click"
                                    style="background: #2563eb; color: #ffffff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: 0.875rem; cursor: pointer;" />
                            </div>
                        </div>

                        <asp:Panel ID="pnlFormularioNuevoRet" runat="server" Visible="false" Style="background: #f8fafc; border-top: 1px solid #e2e8f0; padding: 20px;">
                            <div style="background: #fff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 20px; box-shadow: 0 2px 8px rgba(0,0,0,0.04);">
                                <div style="font-weight: 700; font-size: 0.95rem; color: #1e293b; margin-bottom: 15px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">Datos de la Retención</div>

                                <%-- Row 1: Factura, Agente, Comprobante, Autorizacion, Fecha, Razon Social --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                    <div class="form-group" style="margin-bottom: 0; width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Factura Asociada</label>
                                        <div style="display: flex; gap: 4px; align-items: center;">
                                            <asp:TextBox ID="txtSerieFacRet" runat="server" AutoPostBack="True" CssClass="input-modern" OnTextChanged="txtSerieFacRet_TextChanged" Width="50px" placeholder="Serie"></asp:TextBox>
                                            <span>/</span>
                                            <asp:TextBox ID="txtFacturaAsociadaRet" runat="server" AutoPostBack="True" CssClass="input-modern" OnTextChanged="txtFacturaAsociadaRet_TextChanged" Width="80px" placeholder="Número"></asp:TextBox>
                                        </div>
                                        <asp:Label ID="lblVerificaFacRet" runat="server" CssClass="text-help" ForeColor="Red"></asp:Label>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 150px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">RUC Agente Ret.</label>
                                        <asp:TextBox ID="txtRucAgenteRet" runat="server" AutoPostBack="True" CssClass="input-modern-full" OnTextChanged="txtRucAgenteRet_TextChanged"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 170px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Comprob. Retención</label>
                                        <div style="display: flex; gap: 4px;">
                                            <asp:TextBox ID="txtSerieRet" runat="server" CssClass="input-modern" MaxLength="6" Width="50px" placeholder="Serie"></asp:TextBox>
                                            <asp:TextBox ID="txtNumCompr" runat="server" CssClass="input-modern" MaxLength="9" Width="80px" placeholder="Número"></asp:TextBox>
                                        </div>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 160px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">No. Autorización</label>
                                        <asp:TextBox ID="txtNumAut" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; width: 140px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Fecha Emisión</label>
                                        <telerik:RadDatePicker ID="txtFechaEmi" runat="server" RenderMode="Lightweight" Width="100%">
                                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                        </telerik:RadDatePicker>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; flex: 1; min-width: 180px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Razón Social</label>
                                        <asp:TextBox ID="txtRazonSocialRet" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                    </div>
                                </div>

                                <%-- Row 2: Renta, IVA, Tipo Ingreso --%>
                                <div style="display: flex; flex-wrap: wrap; gap: 15px; margin-bottom: 15px;">
                                    <div style="display: flex; gap: 10px; background: #f1f5f9; padding: 10px; border-radius: 6px;">
                                        <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base Renta ($)</label>
                                            <asp:TextBox ID="txtBaseImp" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBaseImp_TextChanged"></asp:TextBox>
                                        </div>
                                        <div class="form-group" style="margin-bottom: 0; width: 90px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">% Renta</label>
                                            <asp:TextBox ID="txtPorRetRenta" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtPorRetRenta_TextChanged"></asp:TextBox>
                                        </div>
                                        <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Valor Ret. ($)</label>
                                            <asp:TextBox ID="txtValorRet" runat="server" AutoPostBack="True" CssClass="input-price"></asp:TextBox>
                                        </div>
                                    </div>
                                    <div style="display: flex; gap: 10px; background: #f1f5f9; padding: 10px; border-radius: 6px;">
                                        <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Base IVA ($)</label>
                                            <asp:TextBox ID="txtBaseIva" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtBaseIva_TextChanged"></asp:TextBox>
                                        </div>
                                        <div class="form-group" style="margin-bottom: 0; width: 90px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">% IVA</label>
                                            <asp:TextBox ID="txtPorRetIva" runat="server" AutoPostBack="True" CssClass="input-price" OnTextChanged="txtPorRetIva_TextChanged"></asp:TextBox>
                                        </div>
                                        <div class="form-group" style="margin-bottom: 0; width: 120px;">
                                            <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Valor Ret. IVA</label>
                                            <asp:TextBox ID="txtValorRetIva" runat="server" CssClass="input-price"></asp:TextBox>
                                        </div>
                                    </div>
                                    <div class="form-group" style="margin-bottom: 0; min-width: 200px;">
                                        <label class="label-modern" style="font-size: .8rem; font-weight: 600;">Tipo Ingreso Asociado</label>
                                        <asp:DropDownList ID="ddlTipoIngreso" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                    </div>
                                </div>

                                <div style="display: flex; justify-content: flex-end; gap: 10px; border-top: 1px solid #f1f5f9; padding-top: 12px;">
                                    <asp:Button ID="btnOcultarFormularioRet" runat="server" Text="Cancelar" OnClick="btnOcultarFormularioRet_Click" Style="background: #64748b; color: #fff; border: none; padding: 8px 18px; border-radius: 6px; font-weight: 600; font-size: .85rem; cursor: pointer;" />
                                    <asp:ImageButton ID="btnGrabaRet" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabaRet_Click" Width="25px" ToolTip="Grabar Retención" />
                                </div>
                            </div>
                        </asp:Panel>

                        <div style="padding: 15px;">
                            <div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;" data-filtros-auto="1">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_Ret" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_Ret" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div>
        <asp:Button ID="btnBuscarRet" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscarRet_Click"  data-consultar-auto="1" CausesValidation="false"/>
        <asp:Button ID="btnLimpiarRet" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiarRet_Click" />
    </div>
</div>
<telerik:RadGrid ID="rdgRet" runat="server" OnNeedDataSource="rdgRet_NeedDataSource" OnItemDataBound="rdgRet_ItemDataBound" Culture="es-ES" OnItemCommand="rdgRet_ItemCommand" RenderMode="Lightweight" OnUpdateCommand="rdgRet_UpdateCommand" OnCancelCommand="rdgRet_CancelCommand" CssClass="modern-radgrid" Font-Size="Small">
                                <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="false">
                                    <Excel Format="Biff" />
                                </ExportSettings>
                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" EditMode="InPlace" CommandItemDisplay="Top">
                                    <NoRecordsTemplate>
                                        <div class="flow-empty-state">
                                            <span class="flow-empty-state-icon" aria-hidden="true">
                                                <svg viewBox="0 0 24 24">
                                                    <path d="M4 7h16v12H4z" />
                                                    <path d="M8 7V5h8v2M8 12h8m-8 4h5" />
                                                </svg>
                                            </span>
                                            <strong>No hay registros en esta sección</strong>
                                            <span>Use las acciones superiores para registrar o importar Información del período.</span>
                                        </div>
                                    </NoRecordsTemplate>
                                    <CommandItemSettings ShowExportToExcelButton="false" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idMovimiento" DataType="System.Int32" Display="false" UniqueName="idMovimiento" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idServicio" DataType="System.Int32" Display="false" UniqueName="idServicio" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idCliente" DataType="System.Int32" Display="false" UniqueName="idCliente" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idFactura" DataType="System.Int32" Display="false" UniqueName="idFactura" AllowFiltering="false"></telerik:GridBoundColumn>

                                        <telerik:GridBoundColumn DataField="numFactura" HeaderText="N° Factura" UniqueName="numFactura"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="serieFac" HeaderText="Serie Fac." UniqueName="serieFac" HeaderStyle-Width="70px"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="ruc" HeaderText="RUC Agent." UniqueName="ruc"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="razonSocial" HeaderText="Razón Social" UniqueName="razonSocial"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="serie" HeaderText="Serie Ret." UniqueName="serie"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numComprobRetencion" HeaderText="N° Ret." UniqueName="numComprobRetencion"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numAutorizacion" HeaderText="Autorización" UniqueName="numAutorizacion"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="fechaEmision" HeaderText="Emisión" UniqueName="fechaEmision"></telerik:GridBoundColumn>

                                        <telerik:GridBoundColumn DataField="baseRet" HeaderText="Base Rent." UniqueName="baseRet"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="porRete" HeaderText="% Rent." UniqueName="porRete"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="valorRetRenta" HeaderText="Val. Rent." UniqueName="valorRetRenta"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="baseIva" HeaderText="Base IVA" UniqueName="baseIva" HeaderStyle-Width="70px"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="porRetIva" HeaderText="% IVA" UniqueName="porRetIva"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="valorRetIva" HeaderText="Val. IVA" UniqueName="valorRetIva" HeaderStyle-Width="70px"></telerik:GridBoundColumn>

                                        <telerik:GridBoundColumn DataField="tipoIngresoAsociado" Display="false" UniqueName="tipoIngresoAsociado" AllowFiltering="false"></telerik:GridBoundColumn>
                                        <telerik:GridTemplateColumn HeaderText="Tipo Ingreso" HeaderStyle-Width="120px">
                                            <ItemTemplate>
                                                <asp:DropDownList ID="ddltipoIngresoAsociadoGrid" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddltipoIngresoAsociadoGrid_SelectedIndexChanged" Width="100px" Style="font-size: 12px;"></asp:DropDownList>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>

                                        <telerik:GridEditCommandColumn ButtonType="ImageButton" UniqueName="EditCommandColumn" EditImageUrl="~/imagenes/editar.png" UpdateImageUrl="~/imagenes/GRABAR.png" CancelImageUrl="~/imagenes/cancelar.png"></telerik:GridEditCommandColumn>
                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Â¿¿Está seguro de eliminar el registro?" ImageUrl="~/imagenes/delete.png" UniqueName="Eliminar"></telerik:GridButtonColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                        </div>

                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" EnableCaching="true" CacheDuration="60" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idTipoIngresoAsociado],descripcion FROM [GTTIPOINGRESOASOCIADOPARAM] where estado = 'true' ORDER BY descripcion"></asp:SqlDataSource>
                        <asp:Label ID="lblErroresRet" runat="server" ForeColor="Red" Style="padding: 10px; display: block; text-align: center;"></asp:Label>
                    </div>
                </telerik:RadPageView>
            </telerik:RadMultiPage>

            <telerik:RadWindow ID="RadWindow1" runat="server"
                Height="500px"
                Width="1000px"
                Modal="true"
                RenderMode="Lightweight"
                CenterIfModal="false"
                Top="10px"
                KeepInScreenBounds="true">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td colspan="3">
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer ID="RadFileExplorer1" runat="server" Configuration-MaxUploadFileSize="40000000" EnableCreateNewFolder="false" EnableOpenFile="true" Height="400px" RenderMode="Lightweight">
                                    </telerik:RadFileExplorer>
                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="4">
                                <asp:Button ID="btnEjecutar" runat="server" OnClick="btnEjecutar_Click" Text="Ejecutar" />
                            </td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>

            <telerik:RadWindow ID="RadWindow2" runat="server" Height="500px" Modal="true" RenderMode="Lightweight" Width="1000px">
                <ContentTemplate>
                    <table style="width: 50%; margin: 0 auto">
                        <tr>
                            <td style="width: 25%">Nuevo concepto:</td>
                            <td style="width: 75%">
                                <asp:TextBox ID="txtConceptoAct" runat="server" Width="100%"></asp:TextBox>
                            </td>
                        </tr>
                        <tr>
                            <td>Listado:</td>
                            <td>
                                <asp:ListBox ID="lstConceptoAct" runat="server" AutoPostBack="True" OnSelectedIndexChanged="lstConceptoAct_SelectedIndexChanged"></asp:ListBox>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2" style="text-align: center">
                                <asp:Button ID="btnActualizar" runat="server" OnClick="btnActualizar_Click2" Text="Actualizar Concepto" />
                            </td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>

            <telerik:RadWindow ID="RadWindow3" runat="server" Height="500px" Modal="true" RenderMode="Lightweight" Width="1000px">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td>
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer ID="RadFileExplorer2" runat="server" Configuration-MaxUploadFileSize="40000000" EnableCreateNewFolder="false" EnableOpenFile="true" Height="400px" RenderMode="Lightweight">
                                    </telerik:RadFileExplorer>
                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2">
                                <asp:Button ID="btnEjecutarNC" runat="server" OnClick="btnEjecutarNC_Click" Text="Ejecutar" />
                            </td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>

            <telerik:RadWindow ID="RadWindow4" runat="server" Height="500px" Modal="true" RenderMode="Lightweight" Width="1000px">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td>
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer ID="RadFileExplorer3" runat="server" Configuration-MaxUploadFileSize="40000000" EnableCreateNewFolder="false" EnableOpenFile="true" Height="400px" RenderMode="Lightweight">
                                    </telerik:RadFileExplorer>
                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2">
                                <asp:Button ID="btnEjecutarRet" runat="server" OnClick="btnEjecutarRet_Click" Text="Ejecutar" />
                            </td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>

            <%-- </telerik:RadAjaxPanel>--%>
            
        </div>
            <input type="file" id="fileUpload_Ingresos" accept=".xlsx" style="display:none" onchange="importarExcelArchivo(this)" />
            <input type="file" id="fileUpload_XmlZip" accept=".pdf" multiple style="display:none" onchange="ixmlArchivosSeleccionados(this.files)" />

            <div id="ixmlBackdrop" class="ixml-backdrop" role="dialog" aria-modal="true" aria-labelledby="ixmlTitle">
                <div class="ixml-modal">
                    <div class="ixml-head">
                        <div>
                            <h4 id="ixmlTitle">Importar Facturas de Venta (PDF)</h4>
                            <p>Seleccione uno o varios archivos PDF digitales (RIDE del SRI). Ventas no admite XML ni ZIP.</p>
                        </div>
                        <button type="button" class="ixml-close" onclick="cerrarModalImportarXml()" aria-label="Cerrar">&times;</button>
                    </div>
                    <div class="ixml-body">
                        <div id="ixmlDrop" class="ixml-drop" ondragover="ixmlDragOver(event)" ondragleave="ixmlDragLeave(event)" ondrop="ixmlDrop(event)">
                            <div style="font-weight: 600; font-size: 0.9rem; color: #1e293b;">Arrastre sus archivos .pdf aquí, o selecciónelos desde su equipo</div>
                            <div id="ixmlFilesLabel" style="font-size: 0.8rem; color: #64748b; margin-top: 4px;">Ningún archivo seleccionado</div>
                            <div class="ixml-drop-actions">
                                <button type="button" class="ixml-btn ixml-btn-secondary" onclick="document.getElementById('fileUpload_XmlZip').click()">Seleccionar PDF</button>
                                <button type="button" id="ixmlBtnPreview" class="ixml-btn ixml-btn-primary" onclick="ixmlProcesar('preview')" disabled>Analizar / Vista previa</button>
                            </div>
                        </div>

                        <div id="ixmlSummary" class="ixml-summary" style="display:none;"></div>

                        <div id="ixmlTableWrap" class="ixml-table-wrap" style="display:none;">
                            <table class="ixml-table">
                                <thead>
                                    <tr>
                                        <th>Archivo origen</th>
                                        <th>Tipo</th>
                                        <th>RUC Emisor</th>
                                        <th>ID Comprador</th>
                                        <th>Razón Social</th>
                                        <th>Fecha Emisión</th>
                                        <th>N° Factura</th>
                                        <th>Clave Acceso</th>
                                        <th style="text-align:right;">Base</th>
                                        <th style="text-align:right;">IVA</th>
                                        <th style="text-align:right;">Total</th>
                                        <th>Estado</th>
                                        <th>Detalle</th>
                                    </tr>
                                </thead>
                                <tbody id="ixmlTbody"></tbody>
                            </table>
                        </div>
                    </div>
                    <div class="ixml-foot">
                        <div id="ixmlStatusMsg" style="font-size: 0.82rem; color: #475569;"></div>
                        <div style="display: flex; gap: 10px;">
                            <button type="button" class="ixml-btn ixml-btn-secondary" onclick="cerrarModalImportarXml()">Cerrar</button>
                            <button type="button" id="ixmlBtnConfirm" class="ixml-btn ixml-btn-success" onclick="ixmlProcesar('confirm')" disabled>Confirmar e Importar</button>
                        </div>
                    </div>
                </div>
            </div>

        <script type="text/javascript">
            var ixmlFiles = [];
            var ixmlDebeRecargar = false;

            function abrirModalImportarPdfVentas() {
                ixmlFiles = [];
                ixmlDebeRecargar = false;
                document.getElementById('fileUpload_XmlZip').value = '';
                document.getElementById('ixmlFilesLabel').textContent = 'Ningún archivo seleccionado';
                document.getElementById('ixmlBtnPreview').disabled = true;
                document.getElementById('ixmlBtnConfirm').disabled = true;
                document.getElementById('ixmlSummary').style.display = 'none';
                document.getElementById('ixmlTableWrap').style.display = 'none';
                document.getElementById('ixmlTbody').innerHTML = '';
                document.getElementById('ixmlStatusMsg').textContent = '';
                document.getElementById('ixmlBackdrop').classList.add('open');
            }

            function cerrarModalImportarXml() {
                document.getElementById('ixmlBackdrop').classList.remove('open');
                if (ixmlDebeRecargar) {
                    window.location.reload();
                }
            }

            function ixmlDragOver(e) {
                e.preventDefault();
                document.getElementById('ixmlDrop').classList.add('drag');
            }

            function ixmlDragLeave(e) {
                e.preventDefault();
                document.getElementById('ixmlDrop').classList.remove('drag');
            }

            function ixmlDrop(e) {
                e.preventDefault();
                document.getElementById('ixmlDrop').classList.remove('drag');
                if (e.dataTransfer && e.dataTransfer.files) {
                    ixmlArchivosSeleccionados(e.dataTransfer.files);
                }
            }

            function ixmlArchivosSeleccionados(fileList) {
                var all = Array.prototype.slice.call(fileList || []);
                var noPdf = all.filter(function (f) { return !/\.pdf$/i.test(f.name || ''); });
                if (noPdf.length > 0) {
                    Swal.fire({ icon: 'warning', title: 'Tipo no admitido', text: 'Información de ventas admite exclusivamente archivos PDF. No se permiten XML ni ZIP.' });
                }
                ixmlFiles = all.filter(function (f) { return /\.pdf$/i.test(f.name || ''); });
                var lbl = document.getElementById('ixmlFilesLabel');
                if (ixmlFiles.length === 0) {
                    lbl.textContent = 'Ningún archivo seleccionado';
                    document.getElementById('ixmlBtnPreview').disabled = true;
                } else {
                    var nombres = ixmlFiles.slice(0, 3).map(function (f) { return f.name; }).join(', ');
                    lbl.textContent = ixmlFiles.length + ' archivo(s): ' + nombres + (ixmlFiles.length > 3 ? '...' : '');
                    document.getElementById('ixmlBtnPreview').disabled = false;
                }
                document.getElementById('ixmlBtnConfirm').disabled = true;
                document.getElementById('ixmlStatusMsg').textContent = 'Presione "Analizar / Vista previa" para validar los documentos.';
            }

            function ixmlEscape(str) {
                if (str === null || str === undefined) return '';
                return String(str).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
            }

            function ixmlBadgeClass(estado) {
                if (estado === 'PROCESADO') return 'ixml-b-ok';
                if (estado === 'PENDIENTE DE VALIDACIÓN' || estado === 'VALIDO') return 'ixml-b-pend';
                if (estado === 'DUPLICADO') return 'ixml-b-dup';
                return 'ixml-b-err';
            }

            function ixmlRenderResultado(data) {
                var r = data.Resumen || {};
                var sumHtml =
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">Archivos</div><div class="ixml-kpi-val">' + (r.ArchivosSeleccionados || 0) + '</div></div>' +
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">XML</div><div class="ixml-kpi-val">' + (r.XmlIdentificados || 0) + '</div></div>' +
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">Válidas</div><div class="ixml-kpi-val" style="color:#2563eb;">' + (r.FacturasValidas || 0) + '</div></div>' +
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">Incorporadas</div><div class="ixml-kpi-val" style="color:#059669;">' + (r.FacturasIncorporadas || 0) + '</div></div>' +
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">Duplicados</div><div class="ixml-kpi-val" style="color:#b45309;">' + (r.Duplicados || 0) + '</div></div>' +
                    '<div class="ixml-kpi"><div class="ixml-kpi-label">Rechazados / Err.</div><div class="ixml-kpi-val" style="color:#b91c1c;">' + ((r.Rechazados || 0) + (r.ErroresLectura || 0) + (r.NoAutorizados || 0) + (r.TiposNoAdmitidos || 0)) + '</div></div>';
                var sumEl = document.getElementById('ixmlSummary');
                sumEl.innerHTML = sumHtml;
                sumEl.style.display = 'grid';

                var items = data.Items || [];
                var rowsHtml = '';
                for (var i = 0; i < items.length; i++) {
                    var it = items[i];
                    var clave = it.ClaveAcceso || '';
                    var claveShort = clave.length > 14 ? clave.substring(0, 6) + '…' + clave.substring(clave.length - 6) : clave;
                    rowsHtml += '<tr>' +
                        '<td title="' + ixmlEscape(it.ArchivoOrigen) + '">' + ixmlEscape(it.ArchivoOrigen) + '</td>' +
                        '<td>' + ixmlEscape(it.TipoDocumento || '-') + (it.VersionXml ? ' v' + ixmlEscape(it.VersionXml) : '') + '</td>' +
                        '<td>' + ixmlEscape(it.RucEmisor || '-') + '</td>' +
                        '<td>' + ixmlEscape(it.IdentificacionComprador || '-') + '</td>' +
                        '<td>' + ixmlEscape(it.RazonSocial || '-') + '</td>' +
                        '<td style="white-space:nowrap;">' + ixmlEscape(it.FechaEmision || '-') + '</td>' +
                        '<td style="white-space:nowrap;">' + ixmlEscape(it.NumeroFactura || '-') + '</td>' +
                        '<td title="' + ixmlEscape(clave) + '" style="white-space:nowrap;font-family:monospace;">' + ixmlEscape(claveShort || '-') + '</td>' +
                        '<td style="text-align:right;">' + (Number(it.BaseImponible || 0)).toFixed(2) + '</td>' +
                        '<td style="text-align:right;">' + (Number(it.Iva || 0)).toFixed(2) + '</td>' +
                        '<td style="text-align:right;">' + (Number(it.Total || 0)).toFixed(2) + '</td>' +
                        '<td><span class="ixml-badge ' + ixmlBadgeClass(it.Estado) + '">' + ixmlEscape(it.Estado) + '</span></td>' +
                        '<td>' + ixmlEscape(it.Detalle || '') + '</td>' +
                        '</tr>';
                }
                document.getElementById('ixmlTbody').innerHTML = rowsHtml;
                document.getElementById('ixmlTableWrap').style.display = items.length > 0 ? 'block' : 'none';
                document.getElementById('ixmlStatusMsg').textContent = data.Mensaje || '';
            }

            function ixmlProcesar(action) {
                if (!ixmlFiles || ixmlFiles.length === 0) return;
                var lbl = document.querySelector('[id$=lblIdMovimiento]');
                var idMov = (lbl ? (lbl.innerText || lbl.textContent).trim() : '');
                if (!idMov || idMov === '0') {
                    Swal.fire({ icon: 'warning', title: 'Período no válido', text: 'No hay movimiento seleccionado.' });
                    return;
                }

                var btnPrev = document.getElementById('ixmlBtnPreview');
                var btnConf = document.getElementById('ixmlBtnConfirm');
                btnPrev.disabled = true;
                btnConf.disabled = true;
                document.getElementById('ixmlStatusMsg').textContent = action === 'confirm' ? 'Importando facturas...' : 'Analizando archivos XML / ZIP...';

                var formData = new FormData();
                for (var i = 0; i < ixmlFiles.length; i++) {
                    formData.append('files', ixmlFiles[i]);
                }

                var url = '/GestionTributaria/ImportIngresosPdf.ashx?action=' + encodeURIComponent(action) + '&idMov=' + encodeURIComponent(idMov);
                fetch(url, { method: 'POST', body: formData })
                    .then(function (resp) {
                        return resp.json().then(function (json) { return { ok: resp.ok, data: json }; });
                    })
                    .then(function (res) {
                        if (!res.ok || !res.data || res.data.Exitoso === false) {
                            Swal.fire({ icon: 'error', title: 'Error', text: (res.data && res.data.Mensaje) || 'No se pudo procesar el lote.' });
                            btnPrev.disabled = false;
                            return;
                        }
                        ixmlRenderResultado(res.data);
                        btnPrev.disabled = false;
                        if (action === 'preview') {
                            var validas = (res.data.Resumen && res.data.Resumen.FacturasValidas) || 0;
                            btnConf.disabled = validas <= 0;
                        } else {
                            var inc = (res.data.Resumen && res.data.Resumen.FacturasIncorporadas) || 0;
                            if (inc > 0) ixmlDebeRecargar = true;
                            Swal.fire({
                                icon: inc > 0 ? 'success' : 'info',
                                title: inc > 0 ? 'Importación completada' : 'Sin nuevos registros',
                                text: res.data.Mensaje
                            });
                        }
                    })
                    .catch(function (err) {
                        Swal.fire({ icon: 'error', title: 'Error de red', text: String(err) });
                        btnPrev.disabled = false;
                    });
            }
        </script>
        <script type="text/javascript">
            function importarExcelArchivo(input) {
                if (!input.files || input.files.length === 0) return;
                var lbl = document.querySelector('[id$=lblIdMovimiento]');
                var idMov = (lbl ? (lbl.innerText || lbl.textContent).trim() : '');
                if (!idMov || idMov === '') { alert('No hay movimiento seleccionado'); return; }
                
                var file = input.files[0];
                var formData = new FormData();
                formData.append("file", file);
                
                var url = '/GestionTributaria/ImportIngresosExcel.ashx?idMov=' + encodeURIComponent(idMov);
                
                fetch(url, { method: 'POST', body: formData })
                .then(function(response) { return response.text().then(function(text) { return { status: response.status, text: text }; }); })
                .then(function(res) {
                    if (res.status === 200) {
                        alert('Importacion completada correctamente');
                        window.location.reload();
                    } else {
                        alert('Error al importar: ' + res.text);
                    }
                })
                .catch(function(err) {
                    alert('Error de red: ' + err);
                }).finally(function() {
                    input.value = ''; // Reset
                });
            }
        </script>
</form>
</body>
</html>


