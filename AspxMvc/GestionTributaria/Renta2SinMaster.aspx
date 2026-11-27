﻿<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Renta2SinMaster.aspx.cs" Inherits="AspxMvc.GestionTributaria.Renta2SinMaster" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <meta charset="utf-8" />
    <title>Renta</title>
    <meta name="description" content="" />
    <meta name="viewport" content="width=device-width" />
    <style>
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0; /* Un borde gris muy suave */
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); /* Sombra casi imperceptible */
            width: 100%;
            max-width: 98%;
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
            max-width: 98%;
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
    <style>
        /* Ajustes de refinamiento visual */
        .main-container-modern {
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
        }

        .nav-justified {
            margin-bottom: 0px !important;
        }

        /* Mejoras en el estilo de los Checkbox cuando se habilitan */
        #chkListaDecIva td {
            padding: 5px 10px !important;
            transition: all 0.3s;
        }

        /* Estilo horizontal para el selector mensual de ingresos */
        .rdg-meses-horizontal {
            border: none !important;
            background: transparent !important;
        }

        .rdg-meses-horizontal .rgMasterTable {
            width: 100% !important;
            border-collapse: separate !important;
            border-spacing: 0 !important;
        }

        .rdg-meses-horizontal thead {
            display: none !important;
        }

        .rdg-meses-horizontal tbody {
            display: grid !important;
            grid-template-columns: repeat(6, 1fr) !important;
            gap: 10px !important;
            padding: 4px 0 !important;
        }

        @media (min-width: 1200px) {
            .rdg-meses-horizontal tbody {
                grid-template-columns: repeat(12, 1fr) !important;
            }
        }

        .rdg-meses-horizontal tbody tr {
            display: flex !important;
            flex-direction: column !important;
            align-items: center !important;
            justify-content: space-between !important;
            background: #ffffff !important;
            border: 1px solid #e2e8f0 !important;
            border-radius: 8px !important;
            padding: 8px 4px !important;
            min-height: 75px !important;
            box-sizing: border-box !important;
            transition: all 0.2s ease !important;
        }

        .rdg-meses-horizontal tbody tr:hover {
            border-color: #143a52 !important;
            box-shadow: 0 4px 10px rgba(20, 58, 82, 0.12) !important;
            transform: translateY(-2px);
        }

        .rdg-meses-horizontal tbody tr td {
            border: none !important;
            padding: 2px 4px !important;
            text-align: center !important;
            width: 100% !important;
            box-sizing: border-box !important;
        }

        .rdg-meses-horizontal tbody tr td:nth-child(2) {
            font-weight: 700 !important;
            color: #143a52 !important;
            font-size: 0.72rem !important;
            text-transform: uppercase !important;
            letter-spacing: 0.04em !important;
        }

        .rdg-meses-horizontal tbody tr td:nth-child(3) {
            color: #059669 !important;
            font-weight: 700 !important;
            font-size: 0.85rem !important;
        }

        .rdg-meses-horizontal tbody tr td:nth-child(5) a {
            display: inline-block !important;
            padding: 3px 10px !important;
            background: #143a52 !important;
            color: #ffffff !important;
            border-radius: 4px !important;
            text-decoration: none !important;
            font-size: 0.7rem !important;
            font-weight: 600 !important;
            transition: background 0.2s !important;
        }

        .rdg-meses-horizontal tbody tr td:nth-child(5) a:hover {
            background: #1e527a !important;
            color: #ffffff !important;
        }

        #chkListaDecIva label {
            margin-left: 5px;
            cursor: pointer;
        }
    </style>
    <style>
        /* =========================================================
           ESTILOS MODERNOS PARA 'AGREGAR INFORMACI&Oacute;N ADICIONAL'
           ========================================================= */
        .card-agregar-container {
            background: #ffffff;
            border: 1px solid #d5e0ea;
            border-radius: 8px;
            box-shadow: 0 4px 14px rgba(18, 91, 124, 0.08);
            margin-top: 20px;
            margin-bottom: 24px;
            overflow: hidden;
        }

        .card-agregar-header {
            background: linear-gradient(135deg, #143a52 0%, #1e5579 100%);
            padding: 12px 20px;
            color: #ffffff;
            display: flex;
            align-items: center;
            justify-content: space-between;
        }

        .card-agregar-header h3 {
            margin: 0;
            color: #ffffff !important;
            font-size: 0.95rem !important;
            font-weight: 700 !important;
            letter-spacing: 0.04em;
            text-transform: uppercase;
        }

        .card-agregar-toolbar {
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            padding: 10px 20px;
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 24px;
        }

        .card-agregar-toolbar .toolbar-item {
            display: flex;
            align-items: center;
            gap: 8px;
            font-size: 0.85rem;
            font-weight: 600;
            color: #334155;
        }

        .card-agregar-toolbar .dropdown-mes-select {
            padding: 4px 10px;
            font-size: 0.85rem;
            font-weight: 700;
            color: #143a52;
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
        }

        .card-agregar-toolbar .radio-group {
            display: flex;
            align-items: center;
            gap: 16px;
        }

        .card-agregar-toolbar .radio-group label {
            margin-left: 5px;
            cursor: pointer;
            font-weight: 600;
            color: #1e293b;
        }

        .table-responsive-agregar {
            width: 100%;
            overflow-x: auto;
            padding: 16px 20px 20px;
            box-sizing: border-box;
        }

        .tbl-agregar-form {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            background: #ffffff;
        }

        .tbl-agregar-form thead th {
            background: #f1f5f9;
            color: #475569;
            font-size: 0.75rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            padding: 10px 10px;
            border-bottom: 2px solid #cbd5e1;
            border-right: 1px solid #e2e8f0;
            text-align: left;
            white-space: nowrap;
        }

        .tbl-agregar-form thead th:last-child {
            border-right: none;
        }

        .tbl-agregar-form thead th.th-accion {
            text-align: center;
            width: 70px;
        }

        .tbl-agregar-form tbody td {
            padding: 10px 8px;
            border-right: 1px solid #f1f5f9;
            vertical-align: middle;
            background: #ffffff;
        }

        .tbl-agregar-form tbody td:last-child {
            border-right: none;
        }

        .tbl-agregar-form tbody td.td-accion {
            text-align: center;
            vertical-align: middle;
            white-space: nowrap;
        }

        .input-modern-form {
            width: 100%;
            height: 34px;
            padding: 4px 8px;
            font-size: 0.85rem;
            color: #1e293b;
            background-color: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 5px;
            box-sizing: border-box;
            transition: border-color 0.15s ease-in-out, box-shadow 0.15s ease-in-out;
        }

        .input-modern-form:focus {
            border-color: #143a52;
            outline: 0;
            box-shadow: 0 0 0 3px rgba(20, 58, 82, 0.15);
        }

        .btn-grabar-img {
            width: 32px !important;
            height: 32px !important;
            cursor: pointer;
            filter: drop-shadow(0 2px 4px rgba(0, 0, 0, 0.12));
            transition: transform 0.18s ease, filter 0.18s ease;
        }

        .btn-grabar-img:hover {
            transform: scale(1.12);
            filter: drop-shadow(0 4px 8px rgba(0, 0, 0, 0.2));
        }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">

        <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>
        </telerik:RadScriptManager>
        <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
        <div style="background-color: white">
            <div class="main-container-modern">

                <div class="col-md-12" style="text-align: center; margin-bottom: 25px; display: none;">
                    <h2 class="main-title" style="color: #143a52; font-size: 1.8rem; border-bottom: 2px solid #b9d5de; display: inline-block; padding-bottom: 10px;">INGRESO DE INFORMACIÓN PARA DECLARACIÓN DEL IMPUESTO A LA RENTA
                    </h2>
                </div>

                <div class="main-card-service" style="padding: 0; overflow: hidden; border: none; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.1); margin-bottom: 20px; display: none;">
                    <table class="nav-justified" style="width: 100%; border-collapse: collapse;">
                        <tr>
                            <td style="background-color: #143a52; width: 12%; padding: 20px; text-align: center; vertical-align: middle;">
                                <h2 style="color: #ffffff; font-size: 1.1rem; margin: 0; text-transform: uppercase;">Cliente:</h2>
                                <asp:Label ID="lblTipo" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblAnio" runat="server" Visible="False"></asp:Label>
                            </td>
                            <td style="background-color: #f1f5f9; padding: 20px 30px; vertical-align: middle;">
                                <h2 style="margin: 0;">
                                    <asp:Label ID="lblNombre" runat="server" Style="color: #143a52; font-size: 1.5rem; font-weight: bold;"></asp:Label>
                                </h2>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2" style="text-align: center; padding: 12px; background-color: #ffffff; border-bottom: 1px solid #e2e8f0;">
                                <div style="display: flex; justify-content: center; gap: 15px;">
                                    <asp:ImageButton ID="ImageButton8" runat="server" ImageUrl="~/imagenes/retroceder.png" OnClick="ImageButton8_Click" Width="35px" Visible="False" Style="transition: transform 0.2s;" />
                                    <asp:ImageButton ID="ImageButton7" runat="server" ImageUrl="~/imagenes/avanzar.png" OnClick="ImageButton1_Click" Width="35px" Visible="False" Style="transition: transform 0.2s;" />
                                </div>
                            </td>
                        </tr>
                    </table>
                </div>

                <div class="col-md-12" style="margin-bottom: 5px;">
                    <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" Skin="Silk" SelectedIndex="1" CausesValidation="False">
                        <Tabs>
                            <telerik:RadTab Text="INGRESOS" Width="200px" Height="35px" Selected="True"></telerik:RadTab>
                            <telerik:RadTab Text="RETENCIONES" Width="200px" Height="35px"></telerik:RadTab>
                            <telerik:RadTab Text="COMPRAS" Width="200px" Height="35px"></telerik:RadTab>
                            <telerik:RadTab Text="OTROS TIPOS DE INGRESOS" Width="200px" Height="35px"></telerik:RadTab>
                            <telerik:RadTab Text="GASTOS ADICIONALES" Width="200px" Height="35px"></telerik:RadTab>
                        </Tabs>
                    </telerik:RadTabStrip>
                </div>

                <div class="main-card-service" style="display: none;">
                    <table class="nav-justified" style="width: 100%;">
                        <tr>
                            <td style="display: flex; justify-content: center;">
                                <asp:CheckBoxList ID="chkListaDecIva" runat="server" CellPadding="10" CellSpacing="10" Enabled="False" RepeatColumns="12" Style="border-collapse: separate; font-size: 0.8rem; color: #475569;" Width="85%" Visible="False">
                                    <asp:ListItem Value="1">ENERO</asp:ListItem>
                                    <asp:ListItem Value="2">FEBRERO</asp:ListItem>
                                    <asp:ListItem Value="3">MARZO</asp:ListItem>
                                    <asp:ListItem Value="4">ABRIL</asp:ListItem>
                                    <asp:ListItem Value="5">MAYO</asp:ListItem>
                                    <asp:ListItem Value="6">JUNIO</asp:ListItem>
                                    <asp:ListItem Value="7">JULIO</asp:ListItem>
                                    <asp:ListItem Value="8">AGOSTO</asp:ListItem>
                                    <asp:ListItem Value="9">SEPTIEMBRE</asp:ListItem>
                                    <asp:ListItem Value="10">OCTUBRE</asp:ListItem>
                                    <asp:ListItem Value="11">NOVIEMBRE</asp:ListItem>
                                    <asp:ListItem Value="12">DICIEMBRE</asp:ListItem>
                                </asp:CheckBoxList>
                            </td>
                        </tr>
                    </table>
                </div>

            </div>


            <telerik:RadMultiPage runat="server" ID="RadMultiPage2" CssClass="innerMultiPage" SelectedIndex="1">

                <telerik:RadPageView runat="server" ID="Ingresos" Selected="true">

                    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" LoadingPanelID="RadAjaxLoadingPanel1">

                        <div class="main-container-modern">
                            <asp:Panel ID="pnlSinIngresos" runat="server" Visible="false">
                                <div class="crm-info-card-inline" style="background: #f8fafc; border: 1px solid #cbd5e1; border-left: 4px solid #125b7c; border-radius: 6px; padding: 12px 18px; margin: 10px 0 18px 0; display: flex; align-items: center; gap: 10px; box-shadow: 0 2px 6px rgba(18,91,124,0.06);">
                                    <span style="color: #125b7c; font-weight: bold; font-size: 18px;">&#9432;</span>
                                    <span style="color: #1e293b; font-size: 0.92rem; font-weight: 500;">No existe informaci&oacute;n de ingresos para este cliente. Puede ingresarlos manualmente.</span>
                                </div>
                            </asp:Panel>
                            <asp:Panel ID="pnlConIngresos" runat="server">
                            <div class="ingresos-top-months-card" style="margin-bottom: 20px; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px; padding: 14px 18px; box-shadow: 0 4px 12px rgba(0,0,0,0.03);">
                                <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 10px; border-bottom: 1px solid #f1f5f9; padding-bottom: 8px;">
                                    <span style="font-size: 0.82rem; font-weight: 700; color: #143a52; text-transform: uppercase; letter-spacing: 0.05em;">
                                        Selección y Resumen Mensual
                                    </span>
                                    <span style="font-size: 0.75rem; color: #64748b;">Haga clic en 'Detalles' para visualizar las facturas de cada mes</span>
                                </div>
                                <div class="rdg-meses-horizontal-wrap">
                                    <telerik:RadGrid ID="rdgMeses" runat="server" OnItemCommand="rdgMeses_ItemCommand" CssClass="rdg-meses-horizontal" Width="100%">
                                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="NumMes">
                                                <Columns>
                                                    <telerik:GridBoundColumn DataField="NumMes" DataType="System.Int32" Display="false" FilterControlAltText="Filter NumMes column" HeaderText="Nº MES" ReadOnly="True" SortExpression="NumMes" UniqueName="NumMes">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="Mes" FilterControlAltText="Filter Mes column" HeaderText="MES" SortExpression="Mes" UniqueName="Mes">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridTemplateColumn DataField="Total" HeaderText="TOTAL" SortExpression="Total">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtTotalGrd" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.Valor") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="agregar" HeaderText="AGREGAR" SortExpression="agregar" Visible="false">
                                                        <ItemTemplate>
                                                            <asp:ImageButton ID="imgAgregar" runat="server" CommandName="agregar" ImageUrl="~/imagenes/agregar.png" />
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="detalles" HeaderText="DETALLES" SortExpression="detalles">
                                                        <ItemTemplate>
                                                            <asp:LinkButton ID="lnkDetalles" runat="server" CommandName="detalles">Detalles</asp:LinkButton>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                </Columns>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                </div>
                            </div>
                            
<header class="header-minimalist">
                                <div class="header-content">
                                    <span class="header-subtitle">Gestión de Finanzas</span>
                                    <h1 class="main-title">INGRESOS</h1>
                                    <div class="status-badge">
                                        <asp:Label ID="lblInfoMensual" runat="server" Text="Información Mensual"></asp:Label>
                                    </div>
                                </div>
                            </header>
                            <div class="ingresos-facturas-container" style="width: 100%;">
                                        <table>
                                            <tr>
                                                <td style="background-color: #143a52; height: 50px">
                                                    <h3 style="color: white">&nbsp;<asp:Label ID="lblMesIngresos" runat="server"></asp:Label></h3>
                                                </td>
                                            </tr>
                                        </table>
                                        <asp:RadioButton ID="chkTodas" runat="server" AutoPostBack="True" Checked="True" GroupName="1" OnCheckedChanged="chkTodas_CheckedChanged" Text="Todas" Visible="false" />
                                        <asp:RadioButton ID="chkSinRegistro" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkSinRegistro_CheckedChanged" Text="Sin Registro" Visible="false" />
                                        <asp:RadioButton ID="chkRevisados" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkRevisados_CheckedChanged" Text="Revisadas" Visible="false" />
                                        <asp:RadioButton ID="chkSinRevisar" runat="server" AutoPostBack="True" GroupName="1" OnCheckedChanged="chkSinRevisar_CheckedChanged" Text="Sin Revisar" Visible="false" />
                                        <telerik:RadGrid ID="rdgFactura" runat="server" Culture="es-ES" OnItemCommand="rdgFactura_ItemCommand" OnPageIndexChanged="rdgFactura_PageIndexChanged" OnPageSizeChanged="rdgFactura_PageSizeChanged">
                                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                                <Columns>
                                                    <telerik:GridBoundColumn DataField="sec" Display="false" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="idMovimiento" Display="false" DataType="System.Int32" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="idServicio" Display="false" DataType="System.Int32" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="idCliente" Display="false" DataType="System.Int32" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="numDocumento" Display="false" DataType="System.Int32" FilterControlAltText="Filter numDocumento column" HeaderText="numDocumento" SortExpression="numDocumento" UniqueName="numDocumento">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridTemplateColumn DataField="tipoFacturacion" HeaderText="Tipo Fac." SortExpression="tipoFacturacion">
                                                        <ItemTemplate>
                                                            <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" Width="120" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged"></asp:DropDownList>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridBoundColumn DataField="tipoFacturacion" FilterControlAltText="Filter tipoFacturacion column" HeaderText="tipoFacturacion" SortExpression="tipoFacturacion" UniqueName="tipoFacturacion" Display="false">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridTemplateColumn DataField="serie" HeaderText="Serie" SortExpression="serie">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtSerieGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.serie") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="numFactura" HeaderText="Nº Factura" SortExpression="numFactura">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtnumFacturaGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.numFactura") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>

                                                    <telerik:GridBoundColumn DataField="fechaEmision" FilterControlAltText="Filter fechaEmision column" HeaderText="Mes" SortExpression="fechaEmision" UniqueName="fechaEmision">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridTemplateColumn DataField="ruc" HeaderText="ruc" SortExpression="ruc" Display="false">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtRucGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.ruc") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="razonSocial" HeaderText="Razon Social" SortExpression="razonSocial">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtRazonSocialGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.razonSocial") %>' Width="150px"></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="concepto" HeaderText="Concepto" SortExpression="concepto">
                                                        <ItemTemplate>
                                                            <asp:LinkButton ID="txtconceptoGrid" runat="server" CommandName="concepto" ForeColor="#006699" Font-Underline="true" Width="150px" Text='<%# DataBinder.Eval(Container, "DataItem.concepto") %>'></asp:LinkButton>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="casilla" HeaderText="Casilla" SortExpression="casilla">
                                                        <ItemTemplate>
                                                            <asp:DropDownList ID="ddlcasillaGrid" runat="server" DataSourceID="SqlCasilla" DataTextField="idCasilla" DataValueField="idCasilla" Width="50" AutoPostBack="True" ToolTip="" OnSelectedIndexChanged="ddlcasillaGrid_SelectedIndexChanged"></asp:DropDownList>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="casilla" HeaderText="" SortExpression="casilla">
                                                        <ItemTemplate>
                                                            <asp:Label ID="lblCasillaGrid" runat="server" Width="150px"></asp:Label>

                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridBoundColumn DataField="casilla" FilterControlAltText="Filter casilla column" HeaderText="casilla" SortExpression="casilla" UniqueName="casilla" Display="false">
                                                    </telerik:GridBoundColumn>

                                                    <telerik:GridBoundColumn DataField="tarifa" FilterControlAltText="Filter tarifa column" HeaderText="tarifa" SortExpression="tarifa" UniqueName="tarifa">
                                                    </telerik:GridBoundColumn>
                                                    <telerik:GridTemplateColumn DataField="base" HeaderText="Base" SortExpression="base">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtBaseGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.base") %>' AutoPostBack="True"></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="valorAlIva" HeaderText="valorAlIva" SortExpression="valorAlIva">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtValorAlIvaGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.valorAlIva") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="ventasCredIva" HeaderText="Ventas Cred. Iva" SortExpression="ventasCredIva" Display="false">
                                                        <ItemTemplate>
                                                            <asp:TextBox ID="txtVentasCredIvaGrid" runat="server" CssClass="controlPersonalizado" Width="60px" Text='<%# DataBinder.Eval(Container, "DataItem.ventasCredIva") %>' AutoPostBack="true" OnTextChanged="txtVentasCredIvaGrid_TextChanged"></asp:TextBox>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="valorIva" HeaderText="Valor Iva" SortExpression="valorIva" Display="false">
                                                        <ItemTemplate>
                                                            <asp:Label ID="txtValorIvaCredGrid" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.valorIva") %>'></asp:Label>
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridTemplateColumn DataField="anulados" HeaderText="Anulado" SortExpression="anulados" Display="false">
                                                        <ItemTemplate>
                                                            <asp:CheckBox ID="chkAnuladosGrid" runat="server" Checked='<%# DataBinder.Eval(Container, "DataItem.anulados") %>' />
                                                        </ItemTemplate>
                                                    </telerik:GridTemplateColumn>
                                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                                    </telerik:GridButtonColumn>
                                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="Eliminar">
                                                    </telerik:GridButtonColumn>
                                                    <telerik:GridBoundColumn DataField="tipo" FilterControlAltText="Filter tipo column" HeaderText="tipo" SortExpression="tipo" UniqueName="tipo" Display="false">
                                                    </telerik:GridBoundColumn>
                                                </Columns>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                    </td>
                                </tr>
                            </table>

                            <div class="card-agregar-container">
                                <div class="card-agregar-header">
                                    <h3>AGREGAR INFORMACI&Oacute;N ADICIONAL</h3>
                                </div>
                                <div class="card-agregar-toolbar">
                                    <div class="toolbar-item">
                                        <span>Mes seleccionado:</span>
                                        <asp:DropDownList ID="ddlMesInicio" runat="server" Enabled="False" CssClass="dropdown-mes-select">
                                        </asp:DropDownList>
                                        <telerik:RadDatePicker ID="txtFechaEmi0" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" Visible="false" Width="100px">
                                        </telerik:RadDatePicker>
                                        <asp:TextBox ID="txtRuc" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtRuc_TextChanged" Visible="false" Width="110px"></asp:TextBox>
                                        <asp:ListBox ID="lstConcepto" runat="server" Visible="False"></asp:ListBox>
                                        <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdIngreso" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdMovimiento" runat="server" Text="0" Visible="False"></asp:Label>
                                    </div>
                                    <div class="toolbar-item radio-group">
                                        <asp:RadioButton ID="rdbDetalladaIng" runat="server" AutoPostBack="True" GroupName="100" OnCheckedChanged="InfMensual_CheckedChanged" Text="Informaci&oacute;n detallada" />
                                        <asp:RadioButton ID="rdbSoloValoresIng" runat="server" AutoPostBack="True" GroupName="100" OnCheckedChanged="SoloValores_CheckedChanged" Text="Solo Valores" />
                                    </div>
                                </div>

                                <asp:Panel ID="pnlInfMensual" runat="server" Visible="False">
                                    <div class="table-responsive-agregar">
                                        <table class="tbl-agregar-form">
                                            <thead>
                                                <tr>
                                                    <th>Tipo de Facturaci&oacute;n</th>
                                                    <th><asp:Label ID="lblSerieF" runat="server" Text="Serie"></asp:Label></th>
                                                    <th><asp:Label ID="lblNFac" runat="server" Text="No. Fac"></asp:Label></th>
                                                    <th>Raz&oacute;n Social</th>
                                                    <th>Concepto</th>
                                                    <th><asp:Label ID="lblCasillaF" runat="server" Text="Casilla"></asp:Label></th>
                                                    <th><asp:Label ID="lblTarAplF" runat="server" Text="Tarifa Aplicable"></asp:Label></th>
                                                    <th>Base</th>
                                                    <th>Valor IVA</th>
                                                    <th class="th-accion">Acci&oacute;n</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                <tr>
                                                    <td>
                                                        <asp:DropDownList ID="ddlTipoFac" runat="server" CssClass="input-modern-form" style="min-width: 140px;">
                                                        </asp:DropDownList>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtSerie" runat="server" CssClass="input-modern-form" MaxLength="6" style="width: 70px; text-align: center;"></asp:TextBox>
                                                        <asp:Label ID="lblNumFacInt" runat="server" Visible="False"></asp:Label>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtNumFac" runat="server" CssClass="input-modern-form" MaxLength="9" style="width: 85px; text-align: center;"></asp:TextBox>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtRazonSocial" runat="server" CssClass="input-modern-form" style="min-width: 150px;"></asp:TextBox>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtConcepto" runat="server" CssClass="input-modern-form" style="min-width: 200px;"></asp:TextBox>
                                                    </td>
                                                    <td>
                                                        <asp:DropDownList ID="ddlCasilla" runat="server" AutoPostBack="True" CssClass="input-modern-form" OnSelectedIndexChanged="ddlCasilla_SelectedIndexChanged" style="width: 90px;">
                                                        </asp:DropDownList>
                                                        <asp:Label ID="lblCasilla" runat="server"></asp:Label>
                                                    </td>
                                                    <td>
                                                        <asp:DropDownList ID="ddlTarifa" runat="server" AutoPostBack="True" CssClass="input-modern-form" OnSelectedIndexChanged="ddlTarifa_SelectedIndexChanged" style="width: 85px;">
                                                        </asp:DropDownList>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtBase" runat="server" AutoPostBack="True" CssClass="input-modern-form" OnTextChanged="txtBase_TextChanged" style="width: 85px; text-align: right;"></asp:TextBox>
                                                        <asp:TextBox ID="txtVentasCredito" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtVentasCredito_TextChanged" Visible="false" Width="60px"></asp:TextBox>
                                                        <asp:TextBox ID="txtValorIva" runat="server" CssClass="controlPersonalizado" Visible="false" Width="60px"></asp:TextBox>
                                                        <asp:CheckBox ID="chkAnulado" runat="server" Visible="false" />
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtIva" runat="server" CssClass="input-modern-form" style="width: 80px; text-align: right;"></asp:TextBox>
                                                    </td>
                                                    <td class="td-accion">
                                                        <telerik:RadButton ID="RadButton1" runat="server" ConfirmSettings-ConfirmText="&iquest;Est&aacute; seguro de registrar facturas faltantes?" OnClick="RadButton1_Click" Text="Verificar Facturas Faltantes" Visible="False">
                                                        </telerik:RadButton>
                                                        <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabarFac_Click" CssClass="btn-grabar-img" ToolTip="Grabar factura" />
                                                        <asp:ImageButton ID="ImageButton3" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton3_Click" Visible="False" Width="35px" />
                                                    </td>
                                                </tr>
                                            </tbody>
                                        </table>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlSoloVal" runat="server" Visible="False" Style="display: none">
                                    <table>
                                        <tr>
                                            <td>
                                                <asp:Label ID="lblSoloValores" runat="server" Text="Solo Valores"></asp:Label>
                                            </td>
                                        </tr>
                                        <tr>
                                            <td>
                                                <asp:Panel ID="Panel2" runat="server" Height="150px" ScrollBars="Auto" Width="100%">
                                                    <telerik:RadGrid ID="rdgValores" runat="server" Style="margin: 0 auto;" Width="50%">
                                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="NumMes">
                                                            <Columns>
                                                                <telerik:GridBoundColumn DataField="NumMes" DataType="System.Int32" Display="false" FilterControlAltText="Filter NumMes column" HeaderText="NÂº MES" ReadOnly="True" SortExpression="NumMes" UniqueName="NumMes">
                                                                </telerik:GridBoundColumn>
                                                                <telerik:GridBoundColumn DataField="Mes" FilterControlAltText="Filter Mes column" HeaderText="Mes" SortExpression="Mes" UniqueName="MES">
                                                                </telerik:GridBoundColumn>
                                                                <telerik:GridTemplateColumn DataField="tipoFacturacion" HeaderText="TIPO FAC." SortExpression="tipoFacturacion">
                                                                    <ItemTemplate>
                                                                        <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" DataSourceID="SqlTipoFac" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged" Width="120">
                                                                        </asp:DropDownList>
                                                                    </ItemTemplate>
                                                                </telerik:GridTemplateColumn>
                                                                <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" FilterControlAltText="Filter tipoFacturacion column" HeaderText="tipoFacturacion" SortExpression="tipoFacturacion" UniqueName="tipoFacturacion">
                                                                </telerik:GridBoundColumn>
                                                                <telerik:GridTemplateColumn DataField="Total" HeaderText="TOTAL" SortExpression="Total">
                                                                    <ItemTemplate>
                                                                        <asp:TextBox ID="txtTotalGrd" runat="server"></asp:TextBox>
                                                                    </ItemTemplate>
                                                                </telerik:GridTemplateColumn>
                                                            </Columns>
                                                        </MasterTableView>
                                                    </telerik:RadGrid>
                                                </asp:Panel>
                                            </td>
                                        </tr>
                                    </table>
                                </asp:Panel>

                                <asp:Panel ID="pnlSoloValores" runat="server" Visible="False">
                                    <div class="table-responsive-agregar">
                                        <table class="tbl-agregar-form" style="max-width: 900px;">
                                            <thead>
                                                <tr>
                                                    <th>Tipo de Facturaci&oacute;n</th>
                                                    <th>Base</th>
                                                    <th>Concepto</th>
                                                    <th>Tarifa IVA</th>
                                                    <th>Valor IVA</th>
                                                    <th class="th-accion">Acci&oacute;n</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                <tr>
                                                    <td>
                                                        <asp:DropDownList ID="ddlTipoFac1" runat="server" CssClass="input-modern-form" style="min-width: 140px;">
                                                        </asp:DropDownList>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtBase1" runat="server" AutoPostBack="True" CssClass="input-modern-form" OnTextChanged="txtBase1_TextChanged" style="width: 90px; text-align: right;"></asp:TextBox>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtConcepto0" runat="server" CssClass="input-modern-form" style="min-width: 200px;"></asp:TextBox>
                                                    </td>
                                                    <td>
                                                        <asp:DropDownList ID="ddlTarifa0" runat="server" AutoPostBack="True" CssClass="input-modern-form" OnSelectedIndexChanged="ddlTarifa0_SelectedIndexChanged" style="width: 85px;">
                                                        </asp:DropDownList>
                                                    </td>
                                                    <td>
                                                        <asp:TextBox ID="txtIva0" runat="server" CssClass="input-modern-form" style="width: 85px; text-align: right;"></asp:TextBox>
                                                    </td>
                                                    <td class="td-accion">
                                                        <asp:ImageButton ID="ImageButton4" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton4_Click" CssClass="btn-grabar-img" ToolTip="Grabar valores" />
                                                    </td>
                                                </tr>
                                            </tbody>
                                        </table>
                                    </div>
                                </asp:Panel>
                            </div>

                            <table>
                                <tr>
                                    <td>


                                        <asp:SqlDataSource ID="SqlTipoFac" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idActividad], [descripcion] FROM [GTACTIVIDADESPARAM] where estado = 'true' and tipo in ('I','T') order by descripcion"></asp:SqlDataSource>
                                        <asp:SqlDataSource ID="SqlTipoFacCompra" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idActividad], [descripcion] FROM [GTACTIVIDADESPARAM] where estado = 'true' and tipo in ('C','T','I') order by descripcion"></asp:SqlDataSource>

                                        <asp:SqlDataSource ID="sqlTarifa" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [valor], [descripcion] FROM [PORCENTAJEIVA] where estadoTributario = 'A' ORDER BY valor"></asp:SqlDataSource>
                                        <asp:Label ID="lblErrores" runat="server" ForeColor="red"></asp:Label>
                                        <asp:SqlDataSource ID="SqlCasilla" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idCasilla] FROM [GTCASILLAS] where ventas = 'true' ORDER BY idCasilla"></asp:SqlDataSource>

                            </div>
                            </asp:Panel>

                            <telerik:RadWindow RenderMode="Lightweight" ID="rdwFactura" runat="server"
                                Width="1000px" Height="500px" Modal="true">
                                <ContentTemplate>
                                </ContentTemplate>
                            </telerik:RadWindow>
                        </div>
                    </telerik:RadAjaxPanel>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="RadPageView2">
                    <%-- <telerik:RadAjaxPanel ID="RadAjaxPanel2" runat="server" LoadingPanelID="RadAjaxLoadingPanel1">--%>
                    <table>
                        <tr>
                            <td style="background-color: #143a52; height: 50px">
                                <h3 style="color: white">RETENCIONES</h3>
                            </td>
                        </tr>
                    </table>

                    <table>
                        <tr>
                            <td>
                                <asp:Label ID="Label1" runat="server" Text="Información Mensual"></asp:Label>
                            </td>
                        </tr>

                    </table>
                    <table>
                        <tr>
                            <td style="width: 30%">

                                <telerik:RadGrid ID="rdgMenRet" runat="server" Style="margin: 0 auto;" OnItemCommand="rdgMenRet_ItemCommand">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="NumMes">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="NumMes" DataType="System.Int32" Display="false" FilterControlAltText="Filter NumMes column" HeaderText="Nº MES" ReadOnly="True" SortExpression="NumMes" UniqueName="NumMes">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Mes" FilterControlAltText="Filter Mes column" HeaderText="MES" SortExpression="Mes" UniqueName="Mes">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridTemplateColumn DataField="Total" HeaderText="TOTAL" SortExpression="Total">
                                                <ItemTemplate>
                                                    <asp:Label ID="txtTotalGrd" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.Valor") %>'></asp:Label>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                            <telerik:GridTemplateColumn DataField="agregar" HeaderText="AGREGAR" SortExpression="agregar" Visible="false">
                                                <ItemTemplate>
                                                    <asp:ImageButton ID="imgAgregar" runat="server" CommandName="agregar" ImageUrl="~/imagenes/agregar.png" />
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                            <telerik:GridTemplateColumn DataField="detalles" HeaderText="DETALLES" SortExpression="detalles">
                                                <ItemTemplate>
                                                    <asp:LinkButton ID="lnkDetalles" runat="server" CommandName="detalles">Detalles</asp:LinkButton>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>

                            </td>
                            <td style="vertical-align: top">
                                <table>
                                    <tr>
                                        <td style="background-color: #143a52; height: 50px">
                                            <h3 style="color: white">&nbsp;<asp:Label ID="lblMesRete" runat="server" ViewStateMode="Disabled"></asp:Label></h3>
                                        </td>
                                    </tr>
                                </table>
                                <telerik:RadGrid ID="rdgRet" runat="server" Culture="es-ES" OnItemCommand="rdgRet_ItemCommand">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="sec" Display="false" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idMovimiento" Display="false" DataType="System.Int32" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idServicio" Display="false" DataType="System.Int32" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idCliente" Display="false" DataType="System.Int32" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idFactura" Display="false" DataType="System.Int32" FilterControlAltText="Filter idFactura column" HeaderText="idFactura" SortExpression="idFactura" UniqueName="idFactura">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="serieFac" FilterControlAltText="Filter serieFac column" HeaderText="Serie Factura" SortExpression="serieFac" UniqueName="serieFac">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="numFactura" FilterControlAltText="Filter numFactura column" HeaderText="numFactura" SortExpression="numFactura" UniqueName="numFactura">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ruc" FilterControlAltText="Filter ruc column" HeaderText="ruc" SortExpression="ruc" UniqueName="ruc">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="razonSocial" FilterControlAltText="Filter razonSocial column" HeaderText="razonSocial" SortExpression="razonSocial" UniqueName="razonSocial">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="serie" FilterControlAltText="Filter serie column" HeaderText="serie" SortExpression="serie" UniqueName="serie">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="numComprobRetencion" DataType="System.Int32" FilterControlAltText="Filter numComprobRetencion column" HeaderText="numComprobRetencion" SortExpression="numComprobRetencion" UniqueName="numComprobRetencion">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="numAutorizacion" FilterControlAltText="Filter numAutorizacion column" HeaderText="numAutorizacion" SortExpression="numAutorizacion" UniqueName="numAutorizacion">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaEmision" DataType="System.DateTime" FilterControlAltText="Filter fechaEmision column" HeaderText="fechaEmision" SortExpression="fechaEmision" UniqueName="fechaEmision">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="baseRet" DataType="System.Decimal" FilterControlAltText="Filter baseRet column" HeaderText="baseRet" SortExpression="baseRet" UniqueName="baseRet">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="porRete" DataType="System.Decimal" FilterControlAltText="Filter porRete column" HeaderText="porRete" SortExpression="porRete" UniqueName="porRete">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="valorRetRenta" DataType="System.Decimal" FilterControlAltText="Filter valorRetRenta column" HeaderText="valorRetRenta" SortExpression="valorRetRenta" UniqueName="valorRetRenta">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="baseIva" DataType="System.Decimal" FilterControlAltText="Filter baseIva column" HeaderText="baseIva" SortExpression="baseIva" UniqueName="baseIva">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="porRetIva" DataType="System.Decimal" FilterControlAltText="Filter porRetIva column" HeaderText="porRetIva" SortExpression="porRetIva" UniqueName="porRetIva">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="valorRetIva" DataType="System.Decimal" FilterControlAltText="Filter valorRetIva column" HeaderText="valorRetIva" SortExpression="valorRetIva" UniqueName="valorRetIva">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="tipoIngresoAsociado" Display="false" DataType="System.Int32" FilterControlAltText="Filter tipoIngresoAsociado column" HeaderText="tipoIngresoAsociado" SortExpression="tipoIngresoAsociado" UniqueName="tipoIngresoAsociado">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridTemplateColumn DataField="ddltipoIngresoAsociado" HeaderText="Tipo Ingreso" SortExpression="ddltipoIngresoAsociado">
                                                <ItemTemplate>
                                                    <asp:DropDownList ID="ddltipoIngresoAsociadoGrid" runat="server" DataSourceID="SqlDataSource1" DataTextField="descripcion" DataValueField="idTipoIngresoAsociado" Width="50" AutoPostBack="True" ToolTip="" OnSelectedIndexChanged="ddltipoIngresoAsociadoGrid_SelectedIndexChanged"></asp:DropDownList>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                            </telerik:GridButtonColumn>
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="Eliminar">
                                            </telerik:GridButtonColumn>
                                            <telerik:GridBoundColumn DataField="tipo" FilterControlAltText="Filter tipo column" HeaderText="tipo" SortExpression="tipo" UniqueName="tipo" Display="false">
                                            </telerik:GridBoundColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                                <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idTipoIngresoAsociado],descripcion FROM [GTTIPOINGRESOASOCIADOPARAM] where estado = 'true' ORDER BY descripcion"></asp:SqlDataSource>
                                <asp:Label ID="lblErroresRet" runat="server" ForeColor="Red"></asp:Label>
                            </td>
                        </tr>

                    </table>
                    <table>
                        <tr>
                            <td style="background-color: #143a52; height: 50px">
                                <h3 style="color: white">AGREGAR INFORMACION ADICIONAL</h3>
                            </td>
                        </tr>
                        <tr>
                            <td style="border: 1px solid silver; text-align: left">Mes seleccionado:
                            <asp:DropDownList ID="ddlMesRet" runat="server" Enabled="False">
                            </asp:DropDownList>
                            </td>
                        </tr>
                        <tr>
                            <td style="border: 1px solid silver; text-align: left">Tipo de Retención:
                            <asp:RadioButton ID="rdbDetalladaRet" runat="server" AutoPostBack="True" GroupName="101" OnCheckedChanged="rdbMensualRet_CheckedChanged" Text="Información mensual" Checked="True" />
                                <asp:RadioButton ID="rdbSoloValoresRet" runat="server" AutoPostBack="True" GroupName="101" OnCheckedChanged="rdbValoresRet_CheckedChanged" Text="Solo Valores" Visible="False" />
                            </td>
                        </tr>
                    </table>
                    <asp:Panel ID="pnlMensualRet" runat="server">
                        <table>
                            <tr>
                                <td>
                                    <asp:Label ID="lblnumFacRet" runat="server" Text="Factura Asociada (Serie/NºFac)"></asp:Label>
                                </td>
                                <td>Fecha emisión</td>
                                <td>Razón Social</td>
                                <td>
                                    <asp:Label ID="lblRucAgente" runat="server" Text="RUC agente retención"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblSerieRet" runat="server" Text="Serie"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblNumRet" runat="server" Text="No. Compr retencion"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblAutoRet" runat="server" Text="No. Autorizacion comp retencion"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblBaseRenta" runat="server" Text="Base Imponible para renta"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblPorRet" runat="server" Text="% retención Renta"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblValRet" runat="server" Text="Valor retenido"></asp:Label>
                                </td>

                                <td>
                                    <asp:Label ID="lblBaseRenta1" runat="server" Text="Base Imponible para IVA"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblPorRet1" runat="server" Text="% retención IVA"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblValRet1" runat="server" Text="Valor retenido"></asp:Label>
                                </td>

                                <td>
                                    <asp:Label ID="lblTipoIngRet" runat="server" Text="Tipo Ingreso Asociado"></asp:Label>
                                </td>

                                <td>&nbsp;</td>

                            </tr>
                            <tr>
                                <td>
                                    <asp:TextBox ID="txtSerieFacRet" runat="server" CssClass="controlPersonalizado" Width="60px" AutoPostBack="True" OnTextChanged="txtSerieFacRet_TextChanged"></asp:TextBox>
                                    <asp:TextBox ID="txtFacturaAsociadaRet" runat="server" Width="70px" CssClass="controlPersonalizado" AutoPostBack="True" OnTextChanged="txtFacturaAsociadaRet_TextChanged"></asp:TextBox>
                                    <asp:Label ID="lblVerificaFacRet" runat="server" ForeColor="Red"></asp:Label>
                                </td>
                                <td>
                                    <telerik:RadDatePicker ID="txtFechaRet" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                    </telerik:RadDatePicker>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtRazonSocialRet" runat="server" CssClass="controlPersonalizado" Width="150px"></asp:TextBox>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtRucAgenteRet" runat="server" CssClass="controlPersonalizado" Width="110px" AutoPostBack="True" OnTextChanged="txtRucAgenteRet_TextChanged"></asp:TextBox></td>

                                <td>
                                    <asp:TextBox ID="txtSerieRet" runat="server" CssClass="controlPersonalizado" Width="60px" MaxLength="6"></asp:TextBox>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtNumCompr" runat="server" CssClass="controlPersonalizado" Width="80px" MaxLength="9"></asp:TextBox>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtNumAut" runat="server" CssClass="controlPersonalizado" Width="80px"></asp:TextBox></td>
                                <td>
                                    <asp:TextBox ID="txtBaseImp" runat="server" Width="60px" CssClass="controlPersonalizado" AutoPostBack="True" OnTextChanged="txtBaseImp_TextChanged"></asp:TextBox></td>
                                <td>
                                    <asp:TextBox ID="txtPorRetRenta" runat="server" Width="60px" CssClass="controlPersonalizado" AutoPostBack="True" OnTextChanged="txtPorRetRenta_TextChanged"></asp:TextBox></td>
                                <td>
                                    <asp:TextBox ID="txtValorRet" runat="server" Width="60px" CssClass="controlPersonalizado" AutoPostBack="True"></asp:TextBox></td>

                                <td>
                                    <asp:TextBox ID="txtBaseIva" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtBaseIva_TextChanged" Width="60px"></asp:TextBox>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtPorRetIva" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtPorRetIva_TextChanged" Width="60px"></asp:TextBox>
                                </td>
                                <td>
                                    <asp:TextBox ID="txtValorRetIva" runat="server" CssClass="controlPersonalizado" Width="60px"></asp:TextBox>
                                </td>

                                <td>
                                    <asp:DropDownList ID="ddlTipoIngreso" runat="server" CssClass="controlPersonalizado" Width="120px">
                                    </asp:DropDownList>
                                </td>
                                <td>
                                    <asp:ImageButton ID="btnGrabaRet" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabaRet_Click" Width="25px" />
                                    <asp:ImageButton ID="ImageButton6" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton6_Click" Width="35px" Visible="False" />
                                </td>
                            </tr>
                        </table>
                    </asp:Panel>


                    <asp:Panel ID="pnlValoresRet" runat="server" Visible="False">
                        <table>
                            <tr>
                                <td>
                                    <asp:Label ID="Label2" runat="server" Text="Solo Valores"></asp:Label>
                                </td>
                            </tr>
                            <tr>
                                <td>

                                    <table style="width: 50%">
                                        <tr>
                                            <td>
                                                <asp:Label ID="lblBaseRenta0" runat="server" Text="Base Imponible para renta"></asp:Label>
                                            </td>
                                            <td>
                                                <asp:Label ID="lblPorRet0" runat="server" Text="% retención Renta"></asp:Label>
                                            </td>
                                            <td>
                                                <asp:Label ID="lblValRet0" runat="server" Text="Valor retenido"></asp:Label>
                                            </td>
                                            <td>
                                                <asp:Label ID="lblTipoIngRet0" runat="server" Text="Tipo Ingreso Asociado"></asp:Label>
                                            </td>
                                            <td>&nbsp;</td>
                                        </tr>
                                        <tr>
                                            <td>
                                                <asp:TextBox ID="txtBaseImp0" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtBaseImp0_TextChanged" Width="60px"></asp:TextBox>
                                            </td>
                                            <td>
                                                <asp:TextBox ID="txtPorRetRenta0" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtPorRetRenta0_TextChanged" Width="60px"></asp:TextBox>
                                            </td>
                                            <td>
                                                <asp:TextBox ID="txtValorRet0" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" Width="60px"></asp:TextBox>
                                            </td>
                                            <td>
                                                <asp:DropDownList ID="ddlTipoIngreso0" runat="server" CssClass="controlPersonalizado" Width="120px">
                                                </asp:DropDownList>
                                            </td>
                                            <td>
                                                <asp:ImageButton ID="btnGrabaRet0" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnGrabaRet0_Click" Style="height: 29px" />
                                                <asp:ImageButton ID="ImageButton9" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton6_Click" Width="35px" />
                                            </td>
                                        </tr>
                                    </table>


                                </td>
                            </tr>
                        </table>
                    </asp:Panel>
                    <%--</telerik:RadAjaxPanel>--%>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="RadPageView1">
                    <telerik:RadAjaxPanel ID="RadAjaxPanel3" runat="server" LoadingPanelID="RadAjaxLoadingPanel1">
                        <table>
                            <tr>
                                <td style="background-color: #143a52; height: 50px">
                                    <h3 style="color: white">COMPRAS</h3>
                                </td>
                            </tr>
                        </table>

                        <table>
                            <tr>
                                <td>
                                    <asp:Label ID="Label3" runat="server" Text="Información Mensual"></asp:Label>
                                </td>
                            </tr>

                        </table>
                        <table>
                            <tr>
                                <td style="width: 30%; vertical-align: top">
                                    <telerik:RadGrid ID="rdgMesCom" runat="server" Style="margin: 0 auto;" OnItemCommand="rdgMesCom_ItemCommand">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="NumMes">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="NumMes" DataType="System.Int32" Display="false" FilterControlAltText="Filter NumMes column" HeaderText="Nº MES" ReadOnly="True" SortExpression="NumMes" UniqueName="NumMes">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="Mes" FilterControlAltText="Filter Mes column" HeaderText="MES" SortExpression="Mes" UniqueName="Mes">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="Total" HeaderText="TOTAL" SortExpression="Total">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtTotalGrd" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.Valor") %>'></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="detalles" HeaderText="DETALLES" SortExpression="detalles">
                                                    <ItemTemplate>
                                                        <asp:LinkButton ID="lnkDetalles" runat="server" CommandName="detalles">Detalles</asp:LinkButton>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </td>
                                <td style="vertical-align: top">
                                    <table>
                                        <tr>
                                            <td style="background-color: #143a52; height: 50px">
                                                <h3 style="color: white">&nbsp;<asp:Label ID="lblMesCompra" runat="server"></asp:Label></h3>
                                            </td>
                                        </tr>
                                    </table>
                                    <telerik:RadGrid ID="rdgCompra" runat="server" Culture="es-ES" OnItemCommand="rdgNC_ItemCommand">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idMovimiento" DataType="System.Int32" Display="false" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idServicio" DataType="System.Int32" Display="false" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="idCliente" DataType="System.Int32" Display="false" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="numDocumento" DataType="System.Int32" Display="false" FilterControlAltText="Filter numDocumento column" HeaderText="numDocumento" SortExpression="numDocumento" UniqueName="numDocumento">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="tipoFacturacion" HeaderText="Tipo Fac." SortExpression="tipoFacturacion">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlTipoFacturacionGridCompra" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFacCompra" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGrid_SelectedIndexChanged0" Width="120">
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" FilterControlAltText="Filter tipoFacturacion column" HeaderText="tipoFacturacion" SortExpression="tipoFacturacion" UniqueName="tipoFacturacion">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="serie" HeaderText="Serie" SortExpression="serie">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtSerieGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.serie") %>' Width="60px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="numCred" HeaderText="Nº NC" SortExpression="numCred">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtnumCredGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.numFactura") %>' Width="70px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="fechaEmision" FilterControlAltText="Filter fechaEmision column" HeaderText="fechaEmision" SortExpression="fechaEmision" UniqueName="fechaEmision">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="ruc" Display="false" HeaderText="ruc" SortExpression="ruc">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRucGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.ruc") %>' Width="110px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="razonSocial" HeaderText="Razon Social" SortExpression="razonSocial">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtRazonSocialGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.razonSocial") %>' Width="150px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="concepto" HeaderText="Concepto" SortExpression="concepto">
                                                    <ItemTemplate>
                                                        <asp:LinkButton ID="txtconceptoGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.concepto") %>' Width="100px"></asp:LinkButton>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="numFactura" Display="false" FilterControlAltText="Filter numFactura column" HeaderText="Nº Factura" SortExpression="numFactura" UniqueName="numFactura">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="casilla" HeaderText="Casilla" SortExpression="casilla">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlcasillaGridNC" runat="server" AutoPostBack="True" DataSourceID="SqlDataSource3" DataTextField="idCasilla" DataValueField="idCasilla" OnSelectedIndexChanged="ddlcasillaGridNC_SelectedIndexChanged" ToolTip="" Width="50">
                                                        </asp:DropDownList>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="casilla" HeaderText="" SortExpression="casilla">
                                                    <ItemTemplate>
                                                        <asp:Label ID="lblCasillaGridNC" runat="server" Width="150px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="casilla" Display="false" FilterControlAltText="Filter casilla column" HeaderText="casilla" SortExpression="casilla" UniqueName="casilla">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="tarifa" FilterControlAltText="Filter tarifa column" HeaderText="tarifa" SortExpression="tarifa" UniqueName="tarifa">
                                                </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn DataField="base" HeaderText="Base" SortExpression="base">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtBaseGridNC" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.base") %>' Width="60px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="valorIva" HeaderText="valorIva" SortExpression="valorIva">
                                                    <ItemTemplate>
                                                        <asp:Label ID="txtValorAlIvaGridNC" runat="server" CssClass="controlPersonalizado" Text='<%# DataBinder.Eval(Container, "DataItem.valorAlIva") %>' Width="60px"></asp:Label>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                                </telerik:GridButtonColumn>
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="Eliminar">
                                                </telerik:GridButtonColumn>
                                                <telerik:GridBoundColumn DataField="tipo" Display="false" FilterControlAltText="Filter tipo column" HeaderText="tipo" SortExpression="tipo" UniqueName="tipo">
                                                </telerik:GridBoundColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </td>
                            </tr>
                        </table>

                        <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">

                            <tr>
                                <td style="background-color: #143a52; height: 50px">

                                    <h3 style="color: white">AGREGAR INFORMACION ADICIONAL</h3>
                                </td>
                            </tr>
                            <tr>
                                <td style="border: 1px solid silver; text-align: left">Mes seleccionado:
                                        <asp:DropDownList ID="ddlMesCompra" runat="server" Enabled="False">
                                        </asp:DropDownList>
                                    <telerik:RadDatePicker ID="txtFechaCompra" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" Visible="false" Width="100px">
                                    </telerik:RadDatePicker>
                                </td>
                            </tr>
                            <tr>
                                <td style="border: 1px solid silver; text-align: left">Tipo de Compras:
                                        <asp:RadioButton ID="rdbDetalladaCompra" runat="server" AutoPostBack="True" GroupName="102" OnCheckedChanged="RadioButton1_CheckedChanged" Text="Información mensual" />
                                    <asp:RadioButton ID="rdbSoloValoresCompra" runat="server" AutoPostBack="True" GroupName="102" OnCheckedChanged="RadioButton2_CheckedChanged" Text="Solo Valores" />
                                </td>
                            </tr>

                        </table>
                        <asp:Panel ID="pnlMensualComp" runat="server" Visible="False">

                            <table>
                                <tr>
                                    <td>Tipo de Facturación</td>
                                    <td>Serie</td>
                                    <td>No. Compra</td>
                                    <td>Razón Social</td>
                                    <td>Concepto</td>
                                    <td>Casilla (Recomendada)</td>
                                    <td>Tarifa Aplicable</td>
                                    <td>Base</td>
                                    <td>Valor IVA</td>
                                    <td rowspan="3">
                                        <asp:ImageButton ID="btnGrabaCompra" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabaCompra_Click" Width="25px" />
                                        <asp:ImageButton ID="ImageButton10" runat="server" ImageUrl="~/imagenes/subir.png" OnClick="ImageButton2_Click" Width="35px" />
                                    </td>
                                </tr>
                                <tr>
                                    <td>

                                        <asp:DropDownList ID="ddlTipoFacturacioCompra" runat="server" CssClass="controlPersonalizado" Width="120px">
                                        </asp:DropDownList>

                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtSerieCompra" runat="server" CssClass="controlPersonalizado" Width="60px"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtNumCompra" runat="server" CssClass="controlPersonalizado" Width="70px"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtRazonCompra" runat="server" CssClass="controlPersonalizado" Width="150px"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtConceptoCompra" runat="server" CssClass="controlPersonalizado" Width="300px"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:DropDownList ID="ddlCasillaCompra" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCasillaNC_SelectedIndexChanged" CssClass="controlPersonalizado" Width="80px">
                                        </asp:DropDownList></td>


                                    <td>
                                        <asp:DropDownList ID="ddlTarifaCompra" runat="server" CssClass="controlPersonalizado" AutoPostBack="True" OnSelectedIndexChanged="ddlTarifaNC_SelectedIndexChanged" Width="80px">
                                        </asp:DropDownList>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtBaseCompra" runat="server" CssClass="controlPersonalizado" Width="60px" AutoPostBack="True" OnTextChanged="txtBaseNC_TextChanged"></asp:TextBox>
                                    </td>
                                    <td>
                                        <asp:TextBox ID="txtIvaCompra" runat="server" CssClass="controlPersonalizado" Width="60px"></asp:TextBox>
                                    </td>
                                </tr>
                                <tr>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td>&nbsp;</td>
                                    <td colspan="2">
                                        <asp:Label ID="lblCasillaCompra" runat="server"></asp:Label>
                                    </td>
                                    <td>&nbsp;</td>
                                </tr>

                            </table>
                        </asp:Panel>

                        <asp:Panel ID="pnlValoresCompra" runat="server" Visible="False">
                            <table style="width: 30%">
                                <tr>
                                    <td>
                                        <asp:Label ID="Label4" runat="server" Text="Solo Valores"></asp:Label>
                                    </td>
                                </tr>

                            </table>
                            <asp:Panel ID="Panel7" runat="server" ScrollBars="Auto" Width="100%">
                                <table style="width: 30%">
                                    <tr>
                                        <td>Tipo de Facturación</td>
                                        <td>Base</td>
                                        <td>Concepto</td>
                                        <td>Tarifa IVA</td>
                                        <td>Valor IVA</td>
                                        <td rowspan="2">
                                            <asp:ImageButton ID="btnGrabaCompraSV" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="btnGrabaCompraSV_Click" Width="25px" />
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>

                                            <asp:DropDownList ID="ddlTipoFacSV" runat="server" CssClass="controlPersonalizado" Width="120px">
                                            </asp:DropDownList>

                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtBaseComprasSV" runat="server" CssClass="controlPersonalizado" Width="60px" AutoPostBack="True" OnTextChanged="txtBaseComprasSV_TextChanged"></asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtConceptoCompra0" runat="server" CssClass="controlPersonalizado" Width="300px"></asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlTarifaCompra0" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnSelectedIndexChanged="ddlTarifaCompra0_SelectedIndexChanged" Width="80px">
                                            </asp:DropDownList>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtIvaCompra0" runat="server" CssClass="controlPersonalizado" Width="60px"></asp:TextBox>
                                        </td>
                                    </tr>

                                </table>



                            </asp:Panel>

                        </asp:Panel>
                        <table>
                            <tr>
                                <td style="text-align: center">&nbsp;&nbsp; &nbsp;
                                <telerik:RadButton ID="RadButton2" runat="server" ConfirmSettings-ConfirmText="Está seguro de registrar facturas faltantes?" OnClick="RadButton2_Click" Text="Verificar Facturas Faltantes" Visible="False">
                                </telerik:RadButton>
                                    <asp:TextBox ID="txtNumIdenCompra" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtNumIdenNC_TextChanged" Visible="false" Width="110px"></asp:TextBox>
                                    <asp:ListBox ID="lstConceptoCompra" runat="server" Visible="False"></asp:ListBox>
                                    <asp:TextBox ID="txtSerieFacCompra" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" Height="20px" MaxLength="6" OnTextChanged="txtSerieFacNC_TextChanged" Visible="false" Width="60px"></asp:TextBox>
                                    <asp:TextBox ID="txtNumFacCompra" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" MaxLength="9" OnTextChanged="txtNumFacNC_TextChanged" Visible="false" Width="70px"></asp:TextBox>
                                    <asp:Label ID="lblVerificaFac" runat="server" ForeColor="Red" Visible="false"></asp:Label>
                                </td>
                            </tr>

                            <tr>
                                <td>
                                    <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idCasilla] FROM [GTCASILLAS] where compras = 'true' ORDER BY idCasilla"></asp:SqlDataSource>

                                    <asp:Label ID="lblErroresNC" runat="server" ForeColor="Red"></asp:Label>

                                </td>
                            </tr>
                        </table>
                    </telerik:RadAjaxPanel>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="RadPageView3">
                    <h3>OTROS INGRESOS</h3>
                    <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip2" MultiPageID="RadMultiPage1" Skin="Silk" SelectedIndex="1" CausesValidation="False">
                        <Tabs>
                            <telerik:RadTab Text="Ingresos por relación de dependencia" Height="30px" Selected="True"></telerik:RadTab>
                            <telerik:RadTab Text="Otro tipo de ingresos" Height="30px"></telerik:RadTab>
                            <telerik:RadTab Text="Rentas exentas" Height="30px"></telerik:RadTab>
                            <telerik:RadTab Text="Informativo" Height="30px"></telerik:RadTab>
                        </Tabs>
                    </telerik:RadTabStrip>
                    <telerik:RadMultiPage runat="server" ID="RadMultiPage1" CssClass="innerMultiPage" SelectedIndex="0">
                        <telerik:RadPageView runat="server" ID="RadPageView5">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td>NOMBRE DE LA EMPRESA                                
                                        </td>
                                        <td colspan="2">
                                            <asp:TextBox ID="txtEmpresa" runat="server" Height="50px" TextMode="MultiLine" Width="300px"></asp:TextBox>
                                            <asp:ImageButton ID="imgIngRelDep" runat="server" Height="20px" ImageUrl="~/imagenes/agregar.png" OnClick="imgIngRelDep_Click" Width="20px" />
                                            <asp:Label ID="lblIdOtrosIngresos" runat="server" Visible="False"></asp:Label>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 40%">(+)SUELDOS Y SALARIOS                                 
                                        </td>
                                        <td style="width: 5%">301</td>
                                        <td>
                                            <asp:TextBox ID="txtSueldos" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(+)SOBRESUELDOS, COMISIONES, BONOS Y OTROS INGRESOS GRAVADOS</td>
                                        <td>303</td>
                                        <td>
                                            <asp:TextBox ID="txtSobresueldos" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(+)PARTICIPACION DE UTILIDADES</td>
                                        <td>305</td>
                                        <td>
                                            <asp:TextBox ID="txtParticipacion" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>DÉCIMO TERCER SUELDO</td>
                                        <td>311</td>
                                        <td>
                                            <asp:TextBox ID="txtDecimoTer" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>DÉCIMO CUARTO SUELDO</td>
                                        <td>313</td>
                                        <td>
                                            <asp:TextBox ID="txtDecimoCuarto" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>FONDO DE RESERVA</td>
                                        <td>315</td>
                                        <td>
                                            <asp:TextBox ID="txtFondo" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>OTROS INGRESOS EN RELACIÓN DE DEPENDENCIA QUE NO CONSTITUYEN RENTA GRAVADA (PARTICIPACION DE UTILIDADES)</td>
                                        <td>317</td>
                                        <td>
                                            <asp:TextBox ID="txtOtros" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) APORTE PERSONAL IESS CON ESTE EMPLEADOR</td>
                                        <td>351</td>
                                        <td>
                                            <asp:TextBox ID="txtAporte" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) EXONERACIÓN POR DISCAPACIDAD</td>
                                        <td>371</td>
                                        <td>
                                            <asp:TextBox ID="txtExoneracionDis" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) EXONERACIÓN POR TERCERA EDAD</td>
                                        <td>373</td>
                                        <td>
                                            <asp:TextBox ID="txtExoneracionTer" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(+) IMPUESTO A LA RENTA ASUMIDO POR ESTE EMPLEADOR</td>
                                        <td>381</td>
                                        <td>
                                            <asp:TextBox ID="txtImpuestoRenta" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td class="auto-style1">BASE IMPONIBLE GRAVADA</td>
                                        <td class="auto-style1">399</td>
                                        <td class="auto-style1">
                                            <asp:TextBox ID="txtBaseImpGra" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>IMPUESTO A LA RENTA DESPUES DE LA REBAJA</td>
                                        <td>403</td>
                                        <td>
                                            <asp:TextBox ID="txtImpRentaRebaja" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>VALOR DEL IMPUESTO RETENIDO Y ASUMIDO POR OTROS EMPLEADORES DURANTE EL PERÍODO DECLARADO</td>
                                        <td>404</td>
                                        <td>
                                            <asp:TextBox ID="txtValorImpRet" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>VALOR DEL IMPUESTO ASUMIDO POR ESTE EMPLEADOR</td>
                                        <td>405</td>
                                        <td>
                                            <asp:TextBox ID="txtValorImpAsuEmp" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>VALOR DEL IMPUESTO RETENIDO AL TRABAJADOR POR ESTE EMPLEADOR</td>
                                        <td>407</td>
                                        <td>
                                            <asp:TextBox ID="txtValorImpAsuTra" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td class="auto-style2">DIFERENCIA POR AJUSTE IMP ASUMIDO REALMENTE</td>
                                        <td class="auto-style2">&nbsp;</td>
                                        <td class="auto-style2">
                                            <asp:TextBox ID="txtDif" runat="server" onchange="calculoOtroTipoIngresosSM()"></asp:TextBox>
                                        </td>
                                    </tr>

                                </table>
                                <telerik:RadGrid ID="rdgIngRelDep" runat="server" OnItemCommand="rdgIngRelDep_ItemCommand" Culture="es-ES">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="sec" Display="false" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idMovimiento" Display="false" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento" DataType="System.Int32">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idServicio" Display="false" DataType="System.Int32" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="idCliente" Display="false" DataType="System.Int32" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="empresa" FilterControlAltText="Filter empresa column" HeaderText="empresa" SortExpression="empresa" UniqueName="empresa">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="suedos" DataType="System.Decimal" FilterControlAltText="Filter suedos column" HeaderText="suedos" SortExpression="suedos" UniqueName="suedos">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="sobresueldos" DataType="System.Decimal" FilterControlAltText="Filter sobresueldos column" HeaderText="sobresueldos" SortExpression="sobresueldos" UniqueName="sobresueldos">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="participacion" DataType="System.Decimal" FilterControlAltText="Filter participacion column" HeaderText="participacion" SortExpression="participacion" UniqueName="participacion">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="decimoTercer" DataType="System.Decimal" FilterControlAltText="Filter decimoTercer column" HeaderText="decimoTercer" SortExpression="decimoTercer" UniqueName="decimoTercer">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="decimoCuarto" DataType="System.Decimal" FilterControlAltText="Filter decimoCuarto column" HeaderText="decimoCuarto" SortExpression="decimoCuarto" UniqueName="decimoCuarto">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Fondo" DataType="System.Decimal" FilterControlAltText="Filter Fondo column" HeaderText="Fondo" SortExpression="Fondo" UniqueName="Fondo">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="otrosIng" DataType="System.Decimal" FilterControlAltText="Filter otrosIng column" HeaderText="otrosIng" SortExpression="otrosIng" UniqueName="otrosIng">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="aporte" DataType="System.Decimal" FilterControlAltText="Filter aporte column" HeaderText="aporte" SortExpression="aporte" UniqueName="aporte">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="exoDis" DataType="System.Decimal" FilterControlAltText="Filter exoDis column" HeaderText="exoDis" SortExpression="exoDis" UniqueName="exoDis">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="exoTer" DataType="System.Decimal" FilterControlAltText="Filter exoTer column" HeaderText="exoTer" SortExpression="exoTer" UniqueName="exoTer">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ImpRenta" DataType="System.Decimal" FilterControlAltText="Filter ImpRenta column" HeaderText="ImpRenta" SortExpression="ImpRenta" UniqueName="ImpRenta">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="BaseImp" DataType="System.Decimal" FilterControlAltText="Filter BaseImp column" HeaderText="BaseImp" SortExpression="BaseImp" UniqueName="BaseImp">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="ImpRentaRebaja" DataType="System.Decimal" FilterControlAltText="Filter ImpRentaRebaja column" HeaderText="ImpRentaRebaja" SortExpression="ImpRentaRebaja" UniqueName="ImpRentaRebaja">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="valorRetOtros" DataType="System.Decimal" FilterControlAltText="Filter valorRetOtros column" HeaderText="valorRetOtros" SortExpression="valorRetOtros" UniqueName="valorRetOtros">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="valorImpEmp" DataType="System.Decimal" FilterControlAltText="Filter valorImpEmp column" HeaderText="valorImpEmp" SortExpression="valorImpEmp" UniqueName="valorImpEmp">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="valorImpTra" DataType="System.Decimal" FilterControlAltText="Filter valorImpTra column" HeaderText="valorImpTra" SortExpression="valorImpTra" UniqueName="valorImpTra">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="diferencia" DataType="System.Decimal" FilterControlAltText="Filter diferencia column" HeaderText="diferencia" SortExpression="diferencia" UniqueName="diferencia">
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
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView6">
                            <div>
                                &nbsp;<table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver; width: 50%">
                                    <tr>
                                        <td style="width: 30%">Dividendos recibidos de no residentes ECU                                
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDividendosNoRes" runat="server">
                                            </asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Dividendos recibidos de residentes ECU                                 
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDividendosRes" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Rendimiento Financiero</td>
                                        <td>
                                            <asp:TextBox ID="txtRendFin" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Ingresos provenientes del exterior</td>
                                        <td>
                                            <asp:TextBox ID="txtIngProv" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Otras rentas gravadas</td>
                                        <td>
                                            <asp:TextBox ID="txtOtrasRentas" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Regalías</td>
                                        <td>
                                            <asp:TextBox ID="txtRegalias" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Ingresos CFC</td>
                                        <td>
                                            <asp:TextBox ID="txtIngCFC" runat="server"></asp:TextBox></td>
                                    </tr>

                                    <tr>
                                        <td>RETENCIONES DE EXTERIOR</td>

                                        <td>

                                            <asp:TextBox ID="txtRetencionesExt" runat="server"></asp:TextBox></td>

                                    </tr>
                                    <tr>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:ImageButton ID="btnOtroTipoIng" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnOtroTipoIng_Click" />
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView7">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td style="width: 30%">&nbsp;</td>
                                        <td style="width: 5%">&nbsp;</td>
                                        <td style="width: 20%">IMP. PAGADO</td>
                                        <td style="width: 5%">&nbsp;</td>
                                        <td>INGRESOS</td>
                                    </tr>
                                    <tr>
                                        <td style="width: 30%">Ingresos por loterias, rifas y apuestas </td>
                                        <td style="width: 5%">607</td>
                                        <td style="width: 20%">
                                            <asp:TextBox ID="txtInglotImp" runat="server"></asp:TextBox>
                                        </td>
                                        <td style="width: 5%">681</td>
                                        <td>
                                            <asp:TextBox ID="txtIngLoteria" runat="server">
                                            </asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Herencias, legados donaciones                                
                                        </td>
                                        <td>608</td>
                                        <td>
                                            <asp:TextBox ID="txtHerenciaImp" runat="server"></asp:TextBox>
                                        </td>
                                        <td>682</td>
                                        <td>
                                            <asp:TextBox ID="txtHerencia" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Pensiones jubilares</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>683</td>
                                        <td>
                                            <asp:TextBox ID="txtPensiones" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Rendimientos financieros exentos</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>684</td>
                                        <td>
                                            <asp:TextBox ID="txtRendimiento" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Décimo Tercera, Décima Cuarta Remuneración, Fondos de Reserva y Compensación por Salario digno (ver casilla 685 en le declaracion)</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>685</td>
                                        <td>
                                            <asp:TextBox ID="txtDecimo" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Bonificación por desahucio e indenminizaciones por despido intempestivo</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>686</td>
                                        <td>
                                            <asp:TextBox ID="txtBonificacion" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Otros ingresos exentos</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>687</td>
                                        <td>
                                            <asp:TextBox ID="txtOtrosIngEx" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Pronósticos Deportivos (ver casilla 688 de la declaracion)</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>688</td>
                                        <td>
                                            <asp:TextBox ID="txtPronosticosDep" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>(-) Exoneración del impuesto por leyes especiales - agropecuario ejercicio 2020 y siguientes</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>175</td>
                                        <td>
                                            <asp:TextBox ID="txtExo1" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) Exoneración del impuesto por leyes especiales - ejercicio 2020 y siguientes</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>191</td>
                                        <td>
                                            <asp:TextBox ID="txtExo2" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) Exoneración del impuesto por leyes especiales - bananero (ejercicio 2020 y siguientes)</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>170</td>
                                        <td>
                                            <asp:TextBox ID="txtExoBan" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>(-) Exoneración del impuesto por leyes especiales - agropecuario (ejercicio 2020 y siguientes) exportacion</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:TextBox ID="txtExoAgro" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:ImageButton ID="btnRentaExcenta" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnRentaExcenta_Click" />
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView8">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td style="width: 30%">&nbsp;</td>
                                        <td style="width: 20%">Informativo</td>
                                        <td></td>
                                    </tr>
                                    <tr>
                                        <td style="width: 30%">Valor de ventas de activos del contribuyente realizadas en el ejercicio fiscal que acumuladas superen dos fracciones</td>
                                        <td style="width: 20%">
                                            <asp:TextBox ID="txtVentas" runat="server"></asp:TextBox>
                                        </td>
                                        <td></td>
                                    </tr>

                                    <tr>
                                        <td style="width: 30%">&nbsp;</td>
                                        <td style="width: 20%">
                                            <asp:ImageButton ID="btnInformativo" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnInformativo_Click" />
                                        </td>
                                        <td>&nbsp;</td>
                                    </tr>

                                </table>
                            </div>
                        </telerik:RadPageView>
                    </telerik:RadMultiPage>

                </telerik:RadPageView>

                <telerik:RadPageView runat="server" ID="RadPageView4">
                    <h3>GASTOS</h3>
                    <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip3" MultiPageID="RadMultiPage3" Skin="Silk" SelectedIndex="1" CausesValidation="False">
                        <Tabs>
                            <telerik:RadTab Text="Gastos provenientes de empleados en relación de dependencia" Height="30px" Selected="True"></telerik:RadTab>
                            <telerik:RadTab Text="Gasto bienes inmuebles (Actividades  de arriendo)" Height="30px"></telerik:RadTab>
                            <telerik:RadTab Text="Gasto por depreciación de Activos Fijos" Height="30px"></telerik:RadTab>
                            <telerik:RadTab Text="Gastos personales" Height="30px"></telerik:RadTab>
                            <telerik:RadTab Text="Rebajas especiales" Height="30px"></telerik:RadTab>
                        </Tabs>
                    </telerik:RadTabStrip>
                    <telerik:RadMultiPage runat="server" ID="RadMultiPage3" CssClass="innerMultiPage" SelectedIndex="0">
                        <telerik:RadPageView runat="server" ID="RadPageView9">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td>A QUE TIPO DE INGRESO APLICA  
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlTipoFacEmp" runat="server" CssClass="controlPersonalizado" Width="120px">
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Numero de empleados                               
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtNumEmp" runat="server">
                                            </asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Sueldos, comisiones, bonos, otros                             
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtSueldosCom" runat="server" onchange="calculoTotalGastosDep()"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Aporte patronal</td>
                                        <td>
                                            <asp:TextBox ID="txtAportePat" runat="server" onchange="calculoTotalGastosDep()"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Décimos</td>
                                        <td>
                                            <asp:TextBox ID="txtDec" runat="server" onchange="calculoTotalGastosDep()"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Fondos Reserva</td>
                                        <td>
                                            <asp:TextBox ID="txtFondos" runat="server" onchange="calculoTotalGastosDep()"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Total</td>
                                        <td>
                                            <asp:Label ID="lblTotalGastosDep" runat="server"></asp:Label>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:ImageButton ID="btnGastosEmpleados" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnGastosEmpleados_Click" />
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView10">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td>Detalle de los bienes                                   
                                        </td>
                                        <td>Predio                                 
                                        </td>
                                        <td>Clave catastral</td>
                                        <td>Avaluo</td>
                                        <td>Avaluo/ Rentas agricolas
                                        </td>
                                        <td>Avaluo Otros Activos
                                        </td>
                                        <td rowspan="2">
                                            <asp:ImageButton ID="imgGasBieInm" runat="server" Height="20px" ImageUrl="~/imagenes/agregar.png" OnClick="imgGasBieInm_Click" Width="20px" />
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>
                                            <asp:DropDownList ID="ddlDetBie" runat="server">
                                                <asp:ListItem>Oficina</asp:ListItem>
                                                <asp:ListItem>Departamento</asp:ListItem>
                                                <asp:ListItem>Casa</asp:ListItem>
                                                <asp:ListItem>Terreno</asp:ListItem>
                                            </asp:DropDownList>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtPredio" runat="server">
                                            </asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtClaveCat" runat="server">
                                            </asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtAvaluoG" runat="server">
                                            </asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtAvaluoRenta" runat="server">
                                            </asp:TextBox>
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtAvalutosOtros" runat="server">
                                            </asp:TextBox>
                                        </td>
                                    </tr>
                                </table>
                            </div>
                            <telerik:RadGrid ID="rdgGastosInm" runat="server" Culture="es-ES" OnItemCommand="rdgGastosInm_ItemCommand">
                                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="sec" Display="false" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idMovimiento" Display="false" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento" DataType="System.Int32">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idServicio" Display="false" DataType="System.Int32" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idCliente" Display="false" DataType="System.Int32" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="detalle" FilterControlAltText="Filter detalle column" HeaderText="detalle" SortExpression="detalle" UniqueName="detalle">
                                        </telerik:GridBoundColumn>

                                        <telerik:GridBoundColumn DataField="predio" FilterControlAltText="Filter predio column" HeaderText="predio" SortExpression="predio" UniqueName="predio">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="clave" FilterControlAltText="Filter clave column" HeaderText="clave" SortExpression="clave" UniqueName="clave">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="avaluo" DataType="System.Decimal" FilterControlAltText="Filter avaluo column" HeaderText="avaluo" SortExpression="avaluo" UniqueName="avaluo">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="avaluoRenta" DataType="System.Decimal" FilterControlAltText="Filter avaluoRenta column" HeaderText="avaluoRenta" SortExpression="avaluoRenta" UniqueName="avaluoRenta">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="avaluoOtrosActivos" FilterControlAltText="Filter avaluoOtrosActivos column" HeaderText="Avaluo Otros Activos" SortExpression="avaluoOtrosActivos" UniqueName="avaluoOtrosActivos">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                            <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                            <ItemStyle CssClass="ButtonColumn" />
                                        </telerik:GridButtonColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView11">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td>A QUE TIPO DE INGRESO APLICA  
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlTipoFacDep" runat="server" CssClass="controlPersonalizado" Width="120px">
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Tipo de activo    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlTipoActivo" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoActivo_SelectedIndexChanged">
                                            </asp:DropDownList>
                                            <asp:ImageButton ID="imgTipoActivo" runat="server" Height="20px" ImageUrl="~/imagenes/agregar.png" OnClick="imgTipoActivo_Click" Width="20px" />
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Detalle general                               
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDetalleGen" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Detalle especifico</td>
                                        <td>
                                            <asp:TextBox ID="txtDetalleEsp" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Fecha compra</td>
                                        <td>
                                            <telerik:RadDatePicker ID="txtFechaCompraDep" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                                <DateInput runat="server" onchange="calculaDiasSM()"></DateInput>
                                            </telerik:RadDatePicker>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Valor de Compra</td>
                                        <td>
                                            <asp:TextBox ID="txtValorCompra" runat="server" onchange="calculaDiasSM()"></asp:TextBox></td>
                                    </tr>

                                </table>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td colspan="2" style="background-color: #143a52; color: white">TIPO DEL BIEN   
                                        </td>

                                    </tr>
                                    <tr>
                                        <td style="width: 20%">% Depreciación   
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtPorDep" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Depreciación (años)                              
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDepAnios" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Depreciación (meses)    </td>
                                        <td>
                                            <asp:TextBox ID="txtDepMeses" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Depreciación (dias)    </td>
                                        <td>
                                            <asp:TextBox ID="txtDepDias" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Valor deprec. anual</td>
                                        <td>
                                            <asp:TextBox ID="txtValorDepAnual" runat="server"></asp:TextBox></td>
                                    </tr>

                                </table>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td colspan="2" style="background-color: #143a52; color: white">CALCULOS   
                                        </td>

                                    </tr>

                                    <tr>
                                        <td>Fecha finaliza deprec.                            
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtFecFinDepT" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Fecha actual cálculo</td>
                                        <td>
                                            <telerik:RadDatePicker ID="txtFecActDep" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                                <DateInput runat="server" onchange="calculaDiasSM()"></DateInput>
                                            </telerik:RadDatePicker>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Días transcurridos desde la compra</td>
                                        <td>
                                            <asp:TextBox ID="txtDiasDep" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Días restantes por depreciar</td>
                                        <td>
                                            <asp:TextBox ID="txtDiasRestDep" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Depreciación acumulada   
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDepAcum" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Saldo por depreciar   
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtSaldoDep" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Deprecia el aun  
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlDepAun" runat="server">
                                                <asp:ListItem>NO</asp:ListItem>
                                                <asp:ListItem>SI</asp:ListItem>
                                            </asp:DropDownList>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Días cálculo   
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDiasCalcDep" runat="server" onchange="calculaDiasSM()">365</asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Deprec del periodo análisis 
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtDepPeriodo" runat="server" onchange="calculaDiasSM()"></asp:TextBox>
                                        </td>
                                    </tr>
                                </table>
                            </div>
                            <telerik:RadGrid ID="rdgGasDep" runat="server" Culture="es-ES" OnItemCommand="rdgGasDep_ItemCommand">
                                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="sec" Display="false" DataType="System.Int32" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idMovimiento" Display="false" FilterControlAltText="Filter idMovimiento column" HeaderText="idMovimiento" SortExpression="idMovimiento" UniqueName="idMovimiento" DataType="System.Int32">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idServicio" Display="false" DataType="System.Int32" FilterControlAltText="Filter idServicio column" HeaderText="idServicio" SortExpression="idServicio" UniqueName="idServicio">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idCliente" Display="false" DataType="System.Int32" FilterControlAltText="Filter idCliente column" HeaderText="idCliente" SortExpression="idCliente" UniqueName="idCliente">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridTemplateColumn DataField="tipoFacturacion" HeaderText="Tipo Fac." SortExpression="tipoFacturacion">
                                            <ItemTemplate>
                                                <asp:DropDownList ID="ddlTipoFacturacionGrid" runat="server" AutoPostBack="True" DataSourceID="SqlTipoFacCompra" DataTextField="descripcion" DataValueField="idActividad" OnSelectedIndexChanged="ddlTipoFacturacionGridDep_SelectedIndexChanged" Width="120">
                                                </asp:DropDownList>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridBoundColumn DataField="tipoFacturacion" Display="false" FilterControlAltText="Filter tipoFacturacion column" HeaderText="tipoFacturacion" SortExpression="tipoFacturacion" UniqueName="tipoFacturacion">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="idTipoActivo" FilterControlAltText="Filter idTipoActivo column" HeaderText="Tipo Activo" SortExpression="idTipoActivo" UniqueName="idTipoActivo">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="detalleEspecifico" FilterControlAltText="Filter detalleEspecifico column" HeaderText="Detalle Especifico" SortExpression="detalleEspecifico" UniqueName="detalleEspecifico">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="detalleGeneral" FilterControlAltText="Filter detalleGeneral column" HeaderText="Detalle General" SortExpression="detalleGeneral" UniqueName="detalleGeneral">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="fecha" FilterControlAltText="Filter fecha column" HeaderText="Fecha" SortExpression="fecha" UniqueName="fecha">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="valor" FilterControlAltText="Filter valor column" HeaderText="Valor" SortExpression="valor" UniqueName="valor">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="porDep" FilterControlAltText="Filter porDep column" HeaderText="porDep" SortExpression="porDep" UniqueName="porDep">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depAnios" FilterControlAltText="Filter depAnios column" HeaderText="depAnios" SortExpression="depAnios" UniqueName="depAnios">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depMeses" FilterControlAltText="Filter depMeses column" HeaderText="depMeses" SortExpression="depMeses" UniqueName="depMeses">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depDias" FilterControlAltText="Filter depDias column" HeaderText="depDias" SortExpression="depDias" UniqueName="depDias">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="valorDepAnual" FilterControlAltText="Filter valorDepAnual column" HeaderText="valorDepAnual" SortExpression="valorDepAnual" UniqueName="valorDepAnual">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="fecFinDep" FilterControlAltText="Filter fecFinDep column" HeaderText="fecFinDep" SortExpression="fecFinDep" UniqueName="fecFinDep">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="fecActDep" FilterControlAltText="Filter fecActDep column" HeaderText="fecActDep" SortExpression="fecActDep" UniqueName="fecActDep">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depDiasTrans" FilterControlAltText="Filter depDiasTrans column" HeaderText="depDiasTrans" SortExpression="depDiasTrans" UniqueName="depDiasTrans">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depDiasResta" FilterControlAltText="Filter depDiasResta column" HeaderText="depDiasResta" SortExpression="depDiasResta" UniqueName="depDiasResta">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depAcum" FilterControlAltText="Filter depAcum column" HeaderText="depAcum" SortExpression="depAcum" UniqueName="depAcum">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depSaldo" FilterControlAltText="Filter depSaldo column" HeaderText="depSaldo" SortExpression="depSaldo" UniqueName="depSaldo">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depAun" FilterControlAltText="Filter depAun column" HeaderText="depAun" SortExpression="depAun" UniqueName="depAun">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="diasCalc" FilterControlAltText="Filter diasCalc column" HeaderText="diasCalc" SortExpression="diasCalc" UniqueName="diasCalc">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="depPeriodoAna" FilterControlAltText="Filter depPeriodoAna column" HeaderText="depPeriodoAna" SortExpression="depPeriodoAna" UniqueName="depPeriodoAna">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                            <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                            <ItemStyle CssClass="ButtonColumn" />
                                        </telerik:GridButtonColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView12">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td colspan="2">PREGUNTAS    
                                        </td>

                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Cargas familiares con condición de enfermedades catastróficas, raras o huérfanas    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlCargasFam" runat="server">
                                                <asp:ListItem Value="SI">SI</asp:ListItem>
                                                <asp:ListItem>NO</asp:ListItem>
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">¿Aplica a título personal deducción adicional/ rebaja de gastos personales por enfermedades catastróficas, raras o huérfanas?    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlTitPre" runat="server">
                                                <asp:ListItem Value="SI">SI</asp:ListItem>
                                                <asp:ListItem>NO</asp:ListItem>
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">¿Para el ejercicio fiscal declarado es beneficiario de la rebaja por gastos personales aplicable al Impuesto a la Renta causado, para el Régimen Especial de la Provincia de Galápagos?    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlEjerFis" runat="server">
                                                <asp:ListItem Value="SI">SI</asp:ListItem>
                                                <asp:ListItem>NO</asp:ListItem>
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Información    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlInfo" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlInfo_SelectedIndexChanged">
                                                <asp:ListItem Value="Automatico">Automático</asp:ListItem>
                                                <asp:ListItem>Manual</asp:ListItem>
                                            </asp:DropDownList>

                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="width: 20%">Numero de cargas familiares    
                                        </td>
                                        <td>
                                            <asp:DropDownList ID="ddlNumCargasFam" runat="server">
                                                <asp:ListItem>0</asp:ListItem>
                                                <asp:ListItem>1</asp:ListItem>
                                                <asp:ListItem>2</asp:ListItem>
                                                <asp:ListItem>3</asp:ListItem>
                                                <asp:ListItem>4</asp:ListItem>
                                                <asp:ListItem>5</asp:ListItem>
                                                <asp:ListItem Value="6">Discap-y/o-enfer catatrófica (2024)</asp:ListItem>
                                            </asp:DropDownList>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Alimentación                             
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtAlimentacion" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Vivienda</td>
                                        <td>
                                            <asp:TextBox ID="txtVivienda" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Educación/ arte-cultura</td>
                                        <td>
                                            <asp:TextBox ID="txtEducacion" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Vestimenta</td>
                                        <td>
                                            <asp:TextBox ID="txtVestimenta" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Salud</td>
                                        <td>
                                            <asp:TextBox ID="txtSalud" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Turismo</td>
                                        <td>
                                            <asp:TextBox ID="txtTurismo" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:ImageButton ID="btnGastosPers" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnGastosPers_Click" />
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </telerik:RadPageView>
                        <telerik:RadPageView runat="server" ID="RadPageView13">
                            <div>
                                <table class="nav-justified" style="border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                                    <tr>
                                        <td style="width: 45%">(-) Exoneración, reducción y rebaja del Impuesto a la Renta por leyes especiales
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtExone" runat="server"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Otras rentas del exterior no registradas en casilleros anteriores de esta sección                             
                                        </td>
                                        <td>
                                            <asp:TextBox ID="txtOtrasRentasExt" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>Otras rentas locales no registradas en casilleros anteriores de esta sección</td>
                                        <td>
                                            <asp:TextBox ID="txtOtrasRentasLoc" runat="server"></asp:TextBox></td>
                                    </tr>
                                    <tr>
                                        <td>&nbsp;</td>
                                        <td>
                                            <asp:ImageButton ID="btnRebaja" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="25px" OnClick="btnRebaja_Click" />
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </telerik:RadPageView>
                    </telerik:RadMultiPage>


                </telerik:RadPageView>
            </telerik:RadMultiPage>
            <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server"
                Width="1000px" Height="500px" Modal="true">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td colspan="3">
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer1" Height="400px" EnableCreateNewFolder="false"
                                        EnableOpenFile="true" Configuration-MaxUploadFileSize="40000000">
                                    </telerik:RadFileExplorer>
                                    <%--OnExplorerPopulated="RadFileExplorer1_ExplorerPopulated" --%>
                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="4">
                                <asp:Button ID="btnEjecutar" runat="server" Text="Ejecutar" OnClick="btnEjecutar_Click" /></td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>
            <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow2" runat="server"
                Width="1000px" Height="500px" Modal="true">
                <ContentTemplate>
                    <table style="width: 50%; margin: 0 auto">
                        <tr>
                            <td style="width: 25%">Nuevo concepto:</td>
                            <td style="width: 75%">
                                <asp:TextBox ID="txtConceptoAct" runat="server" Width="100%"></asp:TextBox></td>
                        </tr>
                        <tr>
                            <td>Listado:</td>
                            <td>
                                <asp:ListBox ID="lstConceptoAct" runat="server" AutoPostBack="True" OnSelectedIndexChanged="lstConceptoAct_SelectedIndexChanged"></asp:ListBox></td>
                        </tr>
                        <tr>
                            <td colspan="2" style="text-align: center">
                                <asp:Button ID="btnActualizar" runat="server" Text="Actualizar Concepto" OnClick="btnActualizar_Click2" /></td>
                        </tr>
                    </table>

                </ContentTemplate>
            </telerik:RadWindow>
            <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow3" runat="server"
                Width="1000px" Height="500px" Modal="true">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td>
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer2" Height="400px" EnableCreateNewFolder="false"
                                        EnableOpenFile="true" Configuration-MaxUploadFileSize="40000000">
                                    </telerik:RadFileExplorer>

                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2">
                                <asp:Button ID="btnEjecutarNC" runat="server" Text="Ejecutar" OnClick="btnEjecutarNC_Click" /></td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>
            <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow4" runat="server"
                Width="1000px" Height="500px" Modal="true">
                <ContentTemplate>
                    <table style="margin: 0 auto; width: 95%; height: 48px;">
                        <tr>
                            <td>Buscar documentos en PC:</td>
                            <td>
                                <div class="demo-container size-wide">
                                    <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer3" Height="400px" EnableCreateNewFolder="false"
                                        EnableOpenFile="true" Configuration-MaxUploadFileSize="40000000">
                                    </telerik:RadFileExplorer>

                                </div>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2">
                                <asp:Button ID="btnEjecutarRet" runat="server" Text="Ejecutar" OnClick="btnEjecutarRet_Click" /></td>
                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>
        </div>
        <script type="text/javascript" src="../js/calculosDepreciacion.js?id=4"></script>
    </form>
</body>
</html>
