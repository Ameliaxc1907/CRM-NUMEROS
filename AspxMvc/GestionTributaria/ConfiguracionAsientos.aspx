<%@ Page Title="Configuracion de Asientos Automaticos" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="ConfiguracionAsientos.aspx.cs" Inherits="AspxMvc.GestionTributaria.ConfiguracionAsientos" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&display=swap" rel="stylesheet" />
    <style>
        .conta-wrapper {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, sans-serif;
            color: #1e293b;
            padding: 4px 6px 40px;
        }

        
        
        .page-container { max-width: 1200px; margin: 0 auto; }
        
        .header-card {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 24px 30px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 24px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 16px;
        }
        .header-title h1 { margin: 0 0 6px 0; font-size: 22px; font-weight: 700; color: #0f172a; }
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
            padding: 24px;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            margin-bottom: 24px;
        }
        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid #f1f5f9;
            padding-bottom: 14px;
            margin-bottom: 20px;
        }
        .card-header h2 { margin: 0; font-size: 16px; font-weight: 600; color: #1e293b; }
        .badge {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 9999px;
            font-size: 11px;
            font-weight: 600;
            text-transform: uppercase;
        }
        .badge-info { background: #eff6ff; color: #1d4ed8; border: 1px solid #bfdbfe; }
        .badge-success { background: #f0fdf4; color: #15803d; border: 1px solid #bbf7d0; }
        .badge-debe { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; font-weight: 700; }
        .badge-haber { background: #fef3c7; color: #b45309; border: 1px solid #fde68a; font-weight: 700; }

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
            padding: 12px 14px;
            border-bottom: 2px solid #e2e8f0;
        }
        .table-custom td {
            padding: 12px 14px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .table-custom tr:hover td { background: #f8fafc; }
        
        .group-header td {
            background: #f1f5f9;
            font-weight: 700;
            color: #1e293b;
            font-size: 13px;
            padding: 10px 14px;
            border-top: 1px solid #cbd5e1;
            border-bottom: 1px solid #cbd5e1;
        }

        .select-cuenta {
            width: 100%;
            padding: 8px 12px;
            border-radius: 6px;
            border: 1px solid #cbd5e1;
            background: #ffffff;
            font-size: 13px;
            color: #1e293b;
        }
        .select-cuenta:focus { border-color: #2563eb; outline: none; box-shadow: 0 0 0 2px rgba(37,99,235,0.1); }

        .btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            padding: 10px 20px;
            border-radius: 8px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: none;
            transition: all 0.2s;
            text-decoration: none;
        }
        .btn-primary { background: #2563eb; color: #ffffff; }
        .btn-primary:hover { background: #1d4ed8; }
        .btn-success { background: #16a34a; color: #ffffff; }
        .btn-success:hover { background: #15803d; }

        .alert {
            padding: 14px 18px;
            border-radius: 8px;
            margin-bottom: 20px;
            font-size: 13px;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .alert-success { background: #f0fdf4; border: 1px solid #bbf7d0; color: #166534; }
        .alert-error { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }

        .form-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 16px;
            align-items: end;
        }
        .form-group { display: flex; flex-direction: column; gap: 6px; }
        .form-label { font-size: 12px; font-weight: 600; color: #475569; }
        .form-control {
            padding: 8px 12px;
            border-radius: 6px;
            border: 1px solid #cbd5e1;
            font-size: 13px;
            width: 100%;
        }
        .form-control:focus { border-color: #2563eb; outline: none; }
    
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="conta-wrapper">
<div class="page-container">
            <!-- Header -->
            <div class="header-card">
                <div class="header-title">
                    <h1>Configuración de Asientos Automáticos</h1>
                    <p>Mapeo de cuentas contables estándar para contabilización automática de Ingresos y Compras</p>
                </div>
                <div class="nav-links">
                    <a href="AsientosContables.aspx" class="nav-link">Libro y Asientos</a>
                    <a href="ConfiguracionAsientos.aspx" class="nav-link active">Asientos Automáticos</a>
                    <a href="ReportesContables.aspx" class="nav-link">Estados Financieros</a>
                </div>
            </div>

            <!-- Feedback Mensajes -->
            <asp:Panel ID="pnlMensaje" runat="server" Visible="false">
                <div class="alert <%= MensajeCssClass %>">
                    <asp:Label ID="lblMensaje" runat="server" />
                </div>
            </asp:Panel>

            <!-- Card: Mapeo de Cuentas por Defecto -->
            <div class="card">
                <div class="card-header">
                    <h2>Estándar de Cuentas por Tipo de Transacción</h2>
                    <span class="badge badge-info">Plan Oficial NUMEROS</span>
                </div>

                <asp:Repeater ID="rptConfig" runat="server" OnItemDataBound="rptConfig_ItemDataBound">
                    <HeaderTemplate>
                        <table class="table-custom">
                            <thead>
                                <tr>
                                    <th style="width: 25%;">Transacción / Módulo</th>
                                    <th style="width: 25%;">Rol Contable</th>
                                    <th style="width: 10%;">Efecto</th>
                                    <th style="width: 40%;">Cuenta Contable Asignada</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr>
                            <td>
                                <strong><%# Eval("transaccionTexto") %></strong>
                                <asp:HiddenField ID="hfId" runat="server" Value='<%# Eval("id") %>' />
                                <asp:HiddenField ID="hfTransaccion" runat="server" Value='<%# Eval("transaccion") %>' />
                                <asp:HiddenField ID="hfRol" runat="server" Value='<%# Eval("rol") %>' />
                            </td>
                            <td><%# Eval("descripcion") %></td>
                            <td>
                                <span class='badge <%# Eval("naturaleza").ToString() == "DEBE" ? "badge-debe" : "badge-haber" %>'>
                                    <%# Eval("naturaleza") %>
                                </span>
                            </td>
                            <td>
                                <asp:DropDownList ID="ddlCuenta" runat="server" CssClass="select-cuenta" />
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>

                <div style="margin-top: 20px; text-align: right;">
                    <asp:Button ID="btnGuardarConfig" runat="server" Text="Guardar Configuración" CssClass="btn btn-primary" OnClick="btnGuardarConfig_Click" />
                </div>
            </div>

            <!-- Card: Regeneración / Procesamiento de Asientos -->
            <div class="card">
                <div class="card-header">
                    <h2>Regeneración / Procesamiento de Asientos por Periodo</h2>
                    <span class="badge badge-success">Sincronización Masiva</span>
                </div>
                <p style="color: #64748b; font-size: 13px; margin-top: 0;">
                    Utilice esta herramienta para generar o actualizar los asientos contables automáticos de todas las facturas, notas de crédito y retenciones que se hayan registrado en el periodo seleccionado.
                </p>

                <div class="form-grid">
                    <div class="form-group">
                        <label class="form-label">Módulo</label>
                        <asp:DropDownList ID="ddlModuloProceso" runat="server" CssClass="form-control">
                            <asp:ListItem Text="Todos (Ventas y Compras)" Value="TODOS" Selected="True" />
                            <asp:ListItem Text="Ventas (Facturas, NC, Retenciones)" Value="VENTAS" />
                            <asp:ListItem Text="Compras (Facturas, NC)" Value="COMPRAS" />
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

                    <div class="form-group">
                        <label class="form-label">Id Movimiento (Opcional)</label>
                        <asp:TextBox ID="txtIdMovimiento" runat="server" CssClass="form-control" placeholder="Ej: 18337" />
                    </div>

                    <div class="form-group">
                        <asp:Button ID="btnProcesarPeriodo" runat="server" Text="Procesar Asientos" CssClass="btn btn-success" OnClick="btnProcesarPeriodo_Click" />
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
