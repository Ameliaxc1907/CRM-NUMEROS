<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="GTVALORESSERVICIOS.aspx.cs" Inherits="AspxMvc.GestionTributaria.GTVALORESSERVICIOS" %>
<!DOCTYPE html>
<html>
<head runat="server">
    <title>Valores Sistema</title>
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <link href="../Content/commercial-workflow.css" rel="stylesheet" type="text/css" />
    <style>
        /* ... (Tus estilos proporcionados) ... */
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);
            width: 100%;
            max-width: 1200px;
            display: flex;
            justify-content: center;
            align-items: center;
            box-sizing: border-box;
            margin: 0 auto 30px;
        }
        .header-content { text-align: center; }
        .header-subtitle { display: block; color: #64748b; font-size: 0.85rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 4px; }
        .main-title { color: #0f172a; font-family: 'Inter', 'Segoe UI', sans-serif; font-weight: 800; font-size: 2.2rem; margin: 0; letter-spacing: -0.02em; }
        
        .main-container-modern { width: 100%; max-width: 1200px; margin: 0 auto; padding: 20px; background: #ffffff; border-radius: 12px; box-shadow: 0 5px 15px rgba(0,0,0,0.05); }
        .form-group { margin-bottom: 15px; }
        .label-modern { display: block; font-weight: 600; color: #475569; font-size: 0.85rem; margin-bottom: 5px; }
        .input-modern { border: 1px solid #e2e8f0; border-radius: 6px; padding: 8px; color: #1e293b; width: 100%; box-sizing: border-box; }
        
        .main-card-service { background: #fff; border-radius: 15px; box-shadow: 0 10px 25px rgba(0,0,0,0.05); border: 1px solid #edf2f7; overflow: hidden; margin-top: 25px; }
        .section-header-modern { background-color: #4B6D80; padding: 12px; text-align: center; color: white; }
        .section-header-modern h3 { color: white !important; margin: 0; font-size: 1.1rem; letter-spacing: 1px; }
        
        .btn-primary { background: #4B6D80; color: white; padding: 10px 25px; border: none; border-radius: 6px; font-weight: 600; cursor: pointer; transition: all 0.3s ease; }
        .btn-primary:hover { transform: translateY(-2px); box-shadow: 0 4px 8px rgba(0,0,0,0.15); filter: brightness(1.1); }
        
        .modern-radgrid { border: none !important; width: 100%; border-collapse: collapse; margin-top: 10px; }
        .modern-radgrid th { background-color: #f8fafc; color: #475569; padding: 12px; text-align: left; border-bottom: 2px solid #e2e8f0; font-size: 0.85rem; }
        .modern-radgrid td { padding: 12px; border-bottom: 1px solid #f1f5f9; color: #1e293b; }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body class="module-comercial">
    <form id="form1" runat="server" class="app-content">
        <div class="commercial-workflow commercial-workflow--tariffs">
        
        <header class="header-minimalist" role="banner" aria-labelledby="tarifasTitulo">
            <div class="header-content">
                <span class="header-subtitle">Configuración de Tarifas</span>
                <h1 id="tarifasTitulo" class="main-title">GESTIÓN DE SERVICIOS</h1>
            </div>
        </header>

        <main class="main-container-modern">
            
            <section class="main-card-service" aria-labelledby="registroTarifaTitulo">
                <div class="section-header-modern">
                    <h3 id="registroTarifaTitulo">REGISTRAR NUEVO VALOR</h3>
                </div>
                
                <div class="crm-section-body" style="padding: 25px;">
                    <div class="service-grid-layout crm-tariff-grid" style="display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 20px;">
                        
                        <div class="form-group">
                            <label class="label-modern">Línea de Servicio</label>
                            <asp:DropDownList ID="ddlServicioLinea" runat="server" CssClass="input-modern" DataValueField="idServicio" DataTextField="descripcion" AutoPostBack="True" OnSelectedIndexChanged="ddlServicioLinea_SelectedIndexChanged" aria-label="Línea de servicio"></asp:DropDownList>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Servicio Específico</label>
                            <asp:DropDownList ID="ddlServicio" runat="server" CssClass="input-modern" DataValueField="idServicio" DataTextField="descripcion" aria-label="Servicio específico"></asp:DropDownList>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Periodicidad</label>
                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" CssClass="input-modern" DataValueField="idPeriodicidad" DataTextField="descripcion" aria-label="Periodicidad"></asp:DropDownList>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Movimientos mínimos por cobrar</label>
                            <asp:TextBox ID="txtMovMin" runat="server" CssClass="input-modern" placeholder="0.00" AutoPostBack="True" OnTextChanged="txtMovMin_TextChanged" aria-label="Movimientos mínimos por cobrar"></asp:TextBox>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Valor por Movimiento</label>
                            <asp:TextBox ID="txtValorMov" runat="server" CssClass="input-modern" placeholder="0.00" AutoPostBack="True" OnTextChanged="txtMovMin_TextChanged" aria-label="Valor por movimiento"></asp:TextBox>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Cant. Movimientos</label>
                            <asp:TextBox ID="txtMovimientos" runat="server" CssClass="input-modern" placeholder="Ej: 10" AutoPostBack="True" OnTextChanged="txtMovMin_TextChanged" aria-label="Cantidad de movimientos"></asp:TextBox>
                        </div>

                        <div class="form-group">
                            <label class="label-modern">Tarifa Final ($)</label>
                            <asp:TextBox ID="txtTarifa" runat="server" CssClass="input-modern" placeholder="0.00" AutoPostBack="True" OnTextChanged="txtMovMin_TextChanged" aria-label="Tarifa final"></asp:TextBox>
                        </div>
                    </div>

                    <div class="crm-action-bar" role="group" aria-label="Acciones de tarifa" style="text-align: right; margin-top: 20px;">
                        <asp:Button ID="btnRegistrar" runat="server" Text="Registrar Servicio" OnClick="btnRegistrar_Click" CssClass="btn-primary" />
                    </div>
                </div>
            </section>

            <br />

            <asp:Repeater ID="rptServicios" runat="server" OnItemDataBound="rptServicios_ItemDataBound">
                <ItemTemplate>
                    <div class="main-card-service crm-tariff-summary" style="margin-bottom: 30px;">
                        <div class="crm-summary-header" style="padding: 15px; background-color: #f8fafc; border-bottom: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center;">
                            <span style="font-weight: 800; color: #4B6D80; text-transform: uppercase;">
                                SERVICIO: <%# Eval("NombreServicio") %>
                            </span>
                            <span class="status-badge">
                                Valor Movimiento: <strong><%# Eval("ValorPorMovimiento", "{0:C}") %></strong>
                            </span>
                        </div>
                        
                        <div class="grid-container-modern" role="region" aria-label="Detalle de tarifas" style="padding: 15px;">
                            <asp:GridView ID="gvDetalleTarifas" runat="server" AutoGenerateColumns="False" 
                                CssClass="modern-radgrid" GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="Periodicidad" HeaderText="PERIODICIDAD" />
                                    <asp:BoundField DataField="Movimientos" HeaderText="MOVIMIENTOS" ItemStyle-HorizontalAlign="Center" HeaderStyle-HorizontalAlign="Center" />
                                    <asp:BoundField DataField="Tarifa" HeaderText="TARIFA" DataFormatString="${0:F2}" ItemStyle-Font-Bold="true" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right" />
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

        </main>
        </div>
    </form>
</body>
</html>
