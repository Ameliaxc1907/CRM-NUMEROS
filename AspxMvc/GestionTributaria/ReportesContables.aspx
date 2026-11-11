<%@ Page Title="Reportes y Estados Financieros" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="ReportesContables.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReportesContables" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <style>
        .conta-wrapper {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, sans-serif;
            color: #1e293b;
            padding: 4px 6px 40px;
        }

        
        
        .page-container { max-width: 1300px; margin: 0 auto; }
        
        .header-card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 20px 26px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 20px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 16px;
        }
        .header-title h1 { margin: 0 0 4px 0; font-size: 22px; font-weight: 700; color: #0f172a; }
        .header-title p { margin: 0; color: #64748b; font-size: 13px; }
        
        .nav-links { display: flex; gap: 8px; }
        .nav-link {
            text-decoration: none;
            padding: 8px 14px;
            border-radius: 8px;
            font-size: 13px;
            font-weight: 500;
            color: #475569;
            background: #f1f5f9;
            transition: all 0.2s;
            border: 1px solid #cbd5e1;
        }
        .nav-link:hover { background: #e2e8f0; color: #0f172a; }
        .nav-link.active { background: #2563eb; color: #ffffff; border-color: #2563eb; }

        .card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 20px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 20px;
        }
        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid #f1f5f9;
            padding-bottom: 12px;
            margin-bottom: 16px;
        }
        .card-header h2 { margin: 0; font-size: 16px; font-weight: 600; color: #1e293b; }

        .filter-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 14px;
            align-items: end;
        }
        .form-group { display: flex; flex-direction: column; gap: 4px; }
        .form-label { font-size: 11px; font-weight: 600; color: #475569; text-transform: uppercase; letter-spacing: 0.05em; }
        .form-control {
            padding: 8px 10px;
            border-radius: 6px;
            border: 1px solid #cbd5e1;
            font-size: 13px;
            width: 100%;
        }
        .form-control:focus { border-color: #2563eb; outline: none; box-shadow: 0 0 0 2px rgba(37,99,235,0.1); }

        .btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            padding: 8px 16px;
            border-radius: 6px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: none;
            transition: all 0.2s;
            text-decoration: none;
            height: 36px;
        }
        .btn-primary { background: #2563eb; color: #ffffff; }
        .btn-primary:hover { background: #1d4ed8; }
        .btn-success { background: #16a34a; color: #ffffff; }
        .btn-success:hover { background: #15803d; }
        .btn-secondary { background: #64748b; color: #ffffff; }
        .btn-secondary:hover { background: #475569; }
        .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
        .btn-outline:hover { background: #f1f5f9; color: #0f172a; }

        .table-custom {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
        }
        .table-custom th {
            background: #f8fafc;
            color: #475569;
            font-weight: 600;
            text-align: left;
            padding: 10px 14px;
            border-bottom: 2px solid #e2e8f0;
            white-space: nowrap;
        }
        .table-custom td {
            padding: 8px 14px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .table-custom tr:hover td { background: #f8fafc; }
        
        .level-1 { font-weight: 800; background: #f1f5f9; font-size: 14px; color: #0f172a; }
        .level-2 { font-weight: 700; color: #1e293b; font-size: 13.5px; }
        .level-3 { font-weight: 600; color: #334155; }
        .level-leaf { color: #475569; }

        .text-right { text-align: right; }
        .text-center { text-align: center; }

        .cuadre-card {
            background: #f0fdf4;
            border: 1px solid #bbf7d0;
            border-radius: 8px;
            padding: 14px 20px;
            margin-top: 16px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 12px;
            font-weight: 600;
            font-size: 14px;
            color: #166534;
        }
        .cuadre-error {
            background: #fef2f2;
            border-color: #fecaca;
            color: #991b1b;
        }

        @media print {
            
            .header-card, .filter-card, .btn, .nav-links { display: none !important; }
            .card { border: none; box-shadow: none; padding: 0; }
            .print-header { display: block !important; margin-bottom: 20px; }
        }
        .print-header { display: none; text-align: center; }
    
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="conta-wrapper">
<div class="page-container">
            <!-- Header -->
            <div class="header-card">
                <div class="header-title">
                    <h1>Reportes Contables y Estados Financieros</h1>
                    <p>Estados financieros bajo NIIF y normativa contable con base en el Plan de Cuentas Oficial.</p>
                </div>
                <div class="nav-links">
                    <a href="AsientosContables.aspx" class="nav-link">Libro y Asientos</a>
                    <a href="ConfiguracionAsientos.aspx" class="nav-link">Asientos Automáticos</a>
                    <a href="ReportesContables.aspx" class="nav-link active">Estados Financieros</a>
                </div>
            </div>

            <!-- Card Filtros -->
            <div class="card filter-card">
                <div class="card-header">
                    <h2>Selección de Reporte y Parámetros</h2>
                </div>

                <div class="filter-grid">
                    <div class="form-group" style="grid-column: span 2;">
                        <label class="form-label">Tipo de Reporte Contable</label>
                        <asp:DropDownList ID="ddlTipoReporte" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoReporte_SelectedIndexChanged">
                            <asp:ListItem Text="1. Balance de Comprobación (Sumas y Saldos)" Value="BALANCE_COMPROBACION" Selected="True" />
                            <asp:ListItem Text="2. Balance General (Estado de Situación Financiera)" Value="BALANCE_GENERAL" />
                            <asp:ListItem Text="3. Estado de Resultados (Pérdidas y Ganancias)" Value="ESTADO_RESULTADOS" />
                            <asp:ListItem Text="4. Libro Diario (Asientos Cronológicos)" Value="LIBRO_DIARIO" />
                            <asp:ListItem Text="5. Libro Mayor (Movimientos por Cuenta)" Value="LIBRO_MAYOR" />
                            <asp:ListItem Text="6. Estado de Flujo de Efectivo (Actividades O-I-F)" Value="FLUJO_EFECTIVO" />
                        </asp:DropDownList>
                    </div>

                    <div class="form-group">
                        <label class="form-label">Fecha Desde</label>
                        <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="form-control" />
                    </div>

                    <div class="form-group">
                        <label class="form-label">Fecha Hasta</label>
                        <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="form-control" />
                    </div>

                    <asp:Panel ID="pnlFiltroCuenta" runat="server" CssClass="form-group" Visible="false">
                        <label class="form-label">Cuenta Específica (Mayor)</label>
                        <asp:DropDownList ID="ddlCuentaMayor" runat="server" CssClass="form-control" />
                    </asp:Panel>

                    <div class="form-group">
                        <label class="form-label">Nivel de Detalle</label>
                        <asp:DropDownList ID="ddlNivel" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Todas las Cuentas (Completo)" Value="0" Selected="True" />
                            <asp:ListItem Text="Nivel 1 (Clase)" Value="1" />
                            <asp:ListItem Text="Nivel 2 (Grupo)" Value="2" />
                            <asp:ListItem Text="Nivel 3 (Subgrupo)" Value="3" />
                            <asp:ListItem Text="Nivel 4 (Cuenta)" Value="4" />
                            <asp:ListItem Text="Solo Cuentas de Movimiento" Value="leaf" />
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="display:flex; flex-direction:row; gap:8px;">
                        <asp:Button ID="btnGenerar" runat="server" Text="Generar Reporte" CssClass="btn btn-primary" OnClick="btnGenerar_Click" style="flex:1;" />
                        <asp:Button ID="btnExportarExcel" runat="server" Text="Exportar Excel" CssClass="btn btn-success" OnClick="btnExportarExcel_Click" />
                        <button type="button" class="btn btn-secondary" onclick="window.print();">Imprimir</button>
                    </div>
                </div>
            </div>

            <!-- Print Header -->
            <div class="print-header">
                <h2>NUMEROS ASESORES & AUDITORES CIA. LTDA.</h2>
                <h3><asp:Label ID="lblPrintTituloReporte" runat="server" /></h3>
                <p>Periodo: <asp:Label ID="lblPrintPeriodo" runat="server" /></p>
            </div>

            <!-- Card Visualización de Reporte -->
            <div class="card">
                <div class="card-header">
                    <h2><asp:Label ID="lblTituloReporte" runat="server" Text="Balance de Comprobación" /></h2>
                    <span style="font-size:12px; color:#64748b;">
                        Generado el: <%= DateTime.Now.ToString("dd/MM/yyyy HH:mm") %>
                    </span>
                </div>

                <!-- Contenedor del Reporte Renderizado Dinámicamente -->
                <div style="overflow-x:auto;">
                    <asp:Literal ID="litReporteHtml" runat="server" />
                </div>

                <!-- Banner de Cuadre / Validación -->
                <asp:Panel ID="pnlCuadre" runat="server" Visible="false">
                    <div id="divCuadre" runat="server" class="cuadre-card">
                        <asp:Label ID="lblCuadreTexto" runat="server" />
                    </div>
                </asp:Panel>
            </div>
        </div>
    </div>
</asp:Content>
