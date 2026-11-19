<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ResumenDeclaracionIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.ResumenDeclaracionIva" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>Resumen de Declaración de IVA</title>
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8fafc; padding: 20px; color: #1e293b; }
        .header-title { background-color: #4a638c; color: white; padding: 10px; text-align: center; font-weight: bold; border-radius: 4px; margin-bottom: 20px; text-transform: uppercase; }
        
        .panel-section { background-color: #f1f5f9; border: 1px solid #cbd5e1; border-radius: 4px; margin-bottom: 20px; padding: 15px; }
        .panel-header { font-weight: bold; color: #1e3a8a; margin-bottom: 15px; border-bottom: 1px solid #cbd5e1; padding-bottom: 5px; font-size: 1.1em; }
        
        .row-flex { display: flex; align-items: center; margin-bottom: 10px; gap: 15px; }
        .label-text { min-width: 120px; font-weight: 500; color: #334155; }
        .input-box { border: 1px solid #cbd5e1; border-radius: 4px; padding: 6px 10px; background-color: #f8fafc; color: #334155; width: 250px; }
        .input-box[readonly] { background-color: #e2e8f0; }

        .grid-header-row { display: grid; grid-template-columns: 200px 150px 150px 150px; gap: 10px; text-align: center; font-weight: bold; color: #1e3a8a; margin-bottom: 10px; }
        .grid-row { display: grid; grid-template-columns: 200px 150px 150px 150px; gap: 10px; align-items: center; margin-bottom: 8px; }
        .grid-row .input-box { width: 100%; box-sizing: border-box; text-align: center; }

        .grid-header-row-2 { display: grid; grid-template-columns: 200px 150px 150px; gap: 10px; text-align: center; font-weight: bold; color: #1e3a8a; margin-bottom: 10px; }
        .grid-row-2 { display: grid; grid-template-columns: 200px 150px 150px; gap: 10px; align-items: center; margin-bottom: 8px; }
        .grid-row-2 .input-box { width: 100%; box-sizing: border-box; text-align: center; }
        
        .summary-row { display: flex; justify-content: space-between; align-items: center; margin-bottom: 8px; max-width: 400px; }
        .summary-row .label-text { min-width: 150px; }
        .summary-row .input-box { width: 200px; text-align: right; }

        .total-panel { background-color: #f1f5f9; border: 1px solid #cbd5e1; border-radius: 4px; margin-bottom: 10px; padding: 10px 15px; display: flex; justify-content: space-between; align-items: center; font-weight: bold; color: #1e3a8a; font-size: 1.1em; max-width: 400px; }
        .total-panel .input-box { width: 200px; text-align: right; }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <div class="header-title">RESUMEN DE DECLARACION DE IVA</div>

        <!-- Info Panel -->
        <div class="panel-section" style="background-color: #f8fafc;">
            <div class="row-flex">
                <div class="label-text">Tipo</div>
                <asp:TextBox ID="txtTipo" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="row-flex">
                <div class="label-text">Periodo</div>
                <asp:TextBox ID="txtPeriodo" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <div class="label-text" style="min-width: 50px; margin-left: 20px; text-align: center;">Año</div>
                <asp:TextBox ID="txtAnio" runat="server" CssClass="input-box" ReadOnly="true" style="width: 150px;"></asp:TextBox>
            </div>
            <div class="row-flex">
                <div class="label-text">Nombre</div>
                <asp:TextBox ID="txtNombre" runat="server" CssClass="input-box" ReadOnly="true" style="width: 480px;"></asp:TextBox>
            </div>
        </div>

        <!-- Facturas de ventas -->
        <div class="panel-section">
            <div class="panel-header">Facturas de ventas</div>
            <div class="grid-header-row">
                <div></div>
                <div>BASE</div>
                <div>IVA</div>
                <div>RETENCIONES</div>
            </div>
            <div class="grid-row">
                <div class="label-text">Ventas IVA 15%</div>
                <asp:TextBox ID="txtVentasBase15" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtVentasIva15" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtVentasRetenciones15" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="grid-row">
                <div class="label-text">Ventas IVA 0%</div>
                <asp:TextBox ID="txtVentasBase0" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtVentasIva0" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtVentasRetenciones0" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
        </div>

        <!-- Compras -->
        <div class="panel-section">
            <div class="panel-header">Compras</div>
            <div class="grid-header-row-2">
                <div></div>
                <div>BASE</div>
                <div>IVA</div>
            </div>
            <div class="grid-row-2">
                <div class="label-text">Compras IVA 15%</div>
                <asp:TextBox ID="txtComprasBase15" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtComprasIva15" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="grid-row-2">
                <div class="label-text">Compras IVA 8%</div>
                <asp:TextBox ID="txtComprasBase8" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtComprasIva8" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="grid-row-2">
                <div class="label-text">Compras IVA 5%</div>
                <asp:TextBox ID="txtComprasBase5" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtComprasIva5" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="grid-row-2">
                <div class="label-text">Compras IVA 0%</div>
                <asp:TextBox ID="txtComprasBase0" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
                <asp:TextBox ID="txtComprasIva0" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
        </div>

        <!-- Valor consolidado -->
        <div class="panel-section">
            <div class="panel-header">Valor consolidado</div>
            <div class="summary-row">
                <div class="label-text">IVA ventas</div>
                <asp:TextBox ID="txtConsolidadoIvaVentas" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="summary-row">
                <div class="label-text">IVA compras</div>
                <asp:TextBox ID="txtConsolidadoIvaCompras" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="summary-row">
                <div class="label-text">Retenciones</div>
                <asp:TextBox ID="txtConsolidadoRetenciones" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
            <div class="summary-row">
                <div class="label-text">Credito Tributario</div>
                <asp:TextBox ID="txtConsolidadoCreditoTributario" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
            </div>
        </div>

        <!-- Totals -->
        <div class="total-panel">
            <div>IMPUESTO A PAGAR</div>
            <asp:TextBox ID="txtImpuestoAPagar" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
        </div>
        <div class="total-panel">
            <div>CREDITO TRIBUTARIO</div>
            <asp:TextBox ID="txtCreditoTributarioFinal" runat="server" CssClass="input-box" ReadOnly="true"></asp:TextBox>
        </div>
    </form>
</body>
</html>