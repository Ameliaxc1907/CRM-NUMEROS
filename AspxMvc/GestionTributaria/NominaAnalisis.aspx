<%@ Page Title="Análisis - Nómina" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="NominaAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.NominaAnalisis" MaintainScrollPositionOnPostBack="true" ResponseEncoding="utf-8" %>
<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
<style>
 #nominaPage,#nominaPage *{box-sizing:border-box}
 #nominaPage{max-width:1480px;margin:14px auto 40px;padding:0 16px;color:#17324d;font-family:'Segoe UI',Arial,sans-serif;text-align:left}
 #nominaPage .nm-card{background:#fff;border:1px solid #d7e6f5;border-radius:10px;box-shadow:0 2px 9px rgba(24,61,96,.04);margin-bottom:14px;overflow:hidden}
 #nominaPage .nm-header{border-top:4px solid #0879b9;padding:20px 22px;display:flex;justify-content:space-between;align-items:center;gap:16px;flex-wrap:wrap}
 #nominaPage .nm-eyebrow{font-size:.72rem;letter-spacing:.08em;color:#0879b9;font-weight:800;text-transform:uppercase}
 #nominaPage h1{margin:3px 0 5px;color:#0b4368;font-size:1.55rem;font-weight:800}
 #nominaPage h2{margin:0;color:#0b4368;font-size:1rem;font-weight:800}
 #nominaPage h3{margin:0 0 12px;color:#0b4368;font-size:.93rem;font-weight:750}
 #nominaPage .nm-muted{color:#63798d;font-size:.82rem}
 #nominaPage .nm-context{display:flex;flex-wrap:wrap;gap:8px 21px;margin-top:10px;font-size:.84rem}
 #nominaPage .nm-context strong{color:#123b58}
 #nominaPage .nm-badge{display:inline-flex;align-items:center;border:1px solid #c6e4f8;background:#eff8ff;color:#086b9d;border-radius:6px;padding:4px 8px;font-size:.75rem;font-weight:750}
 #nominaPage .nm-badge--warning{color:#92400e;border-color:#fde68a;background:#fffbeb}
 #nominaPage .nm-badge--closed{color:#175c40;border-color:#a6dfc5;background:#eaf9f1}
 #nominaPage .nm-badge--muted{color:#64778b;border-color:#dce6ef;background:#f6f9fc}
 #nominaPage .nm-section-head{padding:12px 18px;background:#f0f8ff;border-left:4px solid #0879b9;border-bottom:1px solid #d7e6f5;display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap}
 #nominaPage .nm-body{padding:17px 20px}
 #nominaPage .nm-month-select{width:min(100%,390px);min-height:38px;border:1px solid #b9d0e4;border-radius:7px;background:#fff;color:#17324d;padding:7px 10px;font:600 .85rem 'Segoe UI',Arial,sans-serif}
 #nominaPage .nm-year-switch{display:flex;gap:7px;align-items:center;flex-wrap:wrap;margin-bottom:12px;font-size:.82rem}
 #nominaPage .nm-year-switch a{border:1px solid #c7d9e8;border-radius:6px;padding:6px 10px;color:#086b9d;text-decoration:none;font-weight:700}
 #nominaPage .nm-year-switch a[aria-current=page]{background:#0879b9;color:#fff;border-color:#0879b9}
 #nominaPage .nm-tabs{display:flex;gap:8px;overflow-x:auto;padding:2px 2px 12px;border-bottom:2px solid #e2eaf2;margin-bottom:14px}
 #nominaPage .nm-tab,#nominaPage .nm-btn{appearance:none!important;background-image:none!important;text-shadow:none!important;filter:none!important;text-decoration:none!important;display:inline-flex!important;align-items:center!important;justify-content:center!important;min-height:36px!important;padding:7px 13px!important;border-radius:7px!important;font:700 .82rem 'Segoe UI',Arial,sans-serif!important;cursor:pointer;box-shadow:none!important;white-space:nowrap}
 #nominaPage .nm-tab{background:#fff!important;color:#456178!important;border:1px solid #c7d9e8!important}
 #nominaPage .nm-tab--active{background:#0879b9!important;color:#fff!important;border-color:#0879b9!important}
 #nominaPage .nm-btn{background:#0879b9!important;color:#fff!important;border:1px solid #0879b9!important}
 #nominaPage .nm-btn:hover:not(:disabled){background:#066596!important;color:#fff!important}
 #nominaPage .nm-btn--secondary{background:#fff!important;color:#086b9d!important;border-color:#a9d4ee!important}
 #nominaPage .nm-btn--secondary:hover:not(:disabled){background:#eff8ff!important;color:#086b9d!important}
 #nominaPage .nm-btn--warn{background:#fff7eb!important;color:#946008!important;border-color:#e7c985!important}
 #nominaPage .nm-btn:disabled{opacity:.55;cursor:default}
 #nominaPage .nm-actions{display:flex;gap:8px;flex-wrap:wrap;align-items:center}
 #nominaPage .nm-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:13px}
 #nominaPage .nm-field{display:flex;flex-direction:column;gap:5px;font-size:.75rem;font-weight:700;color:#40566b;min-width:0}
 #nominaPage .nm-field input,#nominaPage .nm-field select,#nominaPage .nm-field textarea{width:100%;min-height:36px;border:1px solid #b9d0e4;border-radius:6px;background:#fff;color:#17324d;padding:7px 9px;font:500 .85rem 'Segoe UI',Arial,sans-serif}
 #nominaPage .nm-field textarea{min-height:70px;resize:vertical}
 #nominaPage .nm-field input:focus,#nominaPage .nm-field select:focus{outline:2px solid #b8e4ff;border-color:#0879b9}
 #nominaPage .rfdSelect{display:none!important}
 #nominaPage select,#nominaPage .nm-select{
   display:block!important;
   visibility:visible!important;
   width:100%!important;
   height:38px!important;
   min-height:38px!important;
   padding:7px 34px 7px 11px!important;
   border:1px solid #b9d0e4!important;
   border-radius:7px!important;
   background-color:#ffffff!important;
   background-image:url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='12' fill='%230879b9' viewBox='0 0 16 16'%3E%3Cpath d='M7.247 11.14 2.451 5.658C1.885 5.013 2.345 4 3.204 4h9.592a1 1 0 0 1 .753 1.659l-4.796 5.48a1 1 0 0 1-1.506 0z'/%3E%3C/svg%3E")!important;
   background-repeat:no-repeat!important;
   background-position:right 12px center!important;
   background-size:11px!important;
   color:#17324d!important;
   font:500 .85rem 'Segoe UI',Arial,sans-serif!important;
   text-transform:none!important;
   box-shadow:0 1px 2px rgba(24,61,96,.04)!important;
   appearance:none!important;
   -webkit-appearance:none!important;
   -moz-appearance:none!important;
   cursor:pointer!important;
   box-sizing:border-box!important
 }
 #nominaPage select:hover,#nominaPage .nm-select:hover{border-color:#0879b9!important}
 #nominaPage select:focus,#nominaPage .nm-select:focus{outline:2px solid #b8e4ff!important;border-color:#0879b9!important;box-shadow:0 0 0 3px rgba(8,121,185,.12)!important}
 #nominaPage .nm-field--wide{grid-column:span 2}
 #nominaPage .nm-table-wrap{overflow-x:auto;width:100%}
 #nominaPage .nm-sheet{max-height:68vh;overflow:auto;border:1px solid #d7e6f5;border-radius:8px}
 #nominaPage .nm-sheet table{min-width:1250px}
 #nominaPage .nm-sheet th{position:sticky;top:0;z-index:2;background:#eaf4fc;padding:10px 14px;white-space:nowrap}
 #nominaPage .nm-sheet td{padding:10px 14px;vertical-align:middle}
 #nominaPage th.nm-money,#nominaPage .nm-sheet th.nm-money{text-align:right!important}
 #nominaPage th.nm-center,#nominaPage td.nm-center,#nominaPage .nm-sheet th.nm-center,#nominaPage .nm-sheet td.nm-center{text-align:center!important}
 #nominaPage .nm-sheet th:first-child,#nominaPage .nm-sheet td:first-child{position:sticky;left:0;z-index:1;background:#fff;min-width:180px}
 #nominaPage .nm-sheet th:first-child{z-index:3;background:#eaf4fc}
 #nominaPage .nm-sheet td.nm-money{text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
 #nominaPage .nm-th-group{background:#e0effa!important;color:#0b4368!important;text-align:center!important;font-weight:800!important;border:1px solid #c7d9e8!important}
 #nominaPage details.nm-details{background:#fff;border:1px solid #d7e6f5;border-radius:8px;padding:12px 16px;margin:12px 0}
 #nominaPage details.nm-details summary{font-weight:700;color:#0879b9;cursor:pointer}
 #nominaPage .nm-config-details>summary{cursor:pointer;list-style:none}
 #nominaPage .nm-config-details>summary::-webkit-details-marker{display:none}
 #nominaPage .nm-config-details>summary:after{content:'▾';color:#0879b9;font-size:1.1rem}
 #nominaPage .nm-config-details:not([open])>summary:after{content:'▸'}
 #nominaPage .nm-subtabs{display:flex;gap:6px;flex-wrap:wrap;margin:0 0 16px}
 #nominaPage .nm-subtab{border:1px solid #c7d9e8;border-radius:6px;background:#fff;color:#375a74;padding:8px 12px;font-weight:700;cursor:pointer}
 #nominaPage .nm-subtab--active{background:#eaf6fe;border-color:#0879b9;color:#07699f}
 #nominaPage .nm-document{border:1px solid #c7d9e8;border-radius:10px;padding:24px;margin:16px 0;background:#fff;max-width:900px;box-shadow:0 3px 12px rgba(15,60,100,.05)}
 #nominaPage .nm-document-title{text-align:center;text-transform:uppercase;letter-spacing:.08em;color:#0b4368;font-weight:800;font-size:1.25rem;margin:0 0 14px;padding-bottom:8px;border-bottom:2px solid #0879b9}
 #nominaPage .nm-document .nm-context{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:8px 16px;padding:12px 16px;background:#f8fbfe;border:1px solid #d7e6f5;border-radius:8px;font-size:.82rem;margin-top:10px}
 #nominaPage .nm-document-grid{display:grid;grid-template-columns:1fr 1fr;gap:20px;align-items:stretch}
 #nominaPage .nm-rol-box{background:#fff;border:1px solid #dbe7f3;border-radius:8px;overflow:hidden;display:flex;flex-direction:column}
 #nominaPage .nm-rol-box h3{margin:0;padding:9px 14px;background:#f0f7fd;color:#0b4368;font-size:.88rem;font-weight:800;border-bottom:1px solid #cfe2f3;letter-spacing:.03em}
 #nominaPage .nm-document table,#nominaPage .nm-rol-table{width:100%!important;min-width:0!important;max-width:100%!important;table-layout:fixed;border-collapse:collapse;font-size:.82rem}
 #nominaPage .nm-rol-table td,#nominaPage .nm-rol-table th{padding:6px 12px;border-bottom:1px solid #edf2f7;vertical-align:middle}
 #nominaPage .nm-rol-table .nm-concept{width:65%;color:#243b53}
 #nominaPage .nm-rol-table .nm-money{width:35%;text-align:right;font-variant-numeric:tabular-nums;font-weight:600}
 #nominaPage .nm-rol-table .nm-total-row th{background:#f1f8fe;color:#0b4368;font-weight:800;border-top:2px solid #b8daf2;border-bottom:0;padding:9px 12px}
 #nominaPage .nm-rol-table .nm-blank-row td{border-bottom:0}
 #nominaPage .nm-document .nm-amount{font-weight:800;color:#0b4368;background:#eef8ff;border:1.5px solid #b8daf2;padding:12px 18px;border-radius:8px;display:flex;justify-content:space-between;align-items:center;font-size:1.15rem;margin-top:16px}
 #nominaPage .nm-signatures{display:flex;justify-content:space-around;gap:40px;margin-top:48px;text-align:center}
 #nominaPage .nm-signatures span{border-top:1px solid #475569;padding-top:6px;display:inline-block;min-width:220px;font-size:.82rem;font-weight:600;color:#334155}
 #nominaPage .nm-group-head{background:#d9edf9!important;color:#0b4368!important;text-align:center!important}
 #nominaPage .nm-pending{display:inline-block;border:1px solid #f1d89d;background:#fff8e8;color:#805907;border-radius:5px;padding:3px 7px;font-size:.73rem;font-weight:700}
 #nominaPage .nm-sheet table{width:100%;border-collapse:collapse;font-size:.82rem;min-width:760px}
 #nominaPage th{background:#f5f9fd;color:#385975;text-align:left;text-transform:uppercase;letter-spacing:.03em;font-size:.69rem;padding:9px 10px;border-bottom:1px solid #d7e6f5}
 #nominaPage td{padding:9px 10px;border-bottom:1px solid #e6edf5;vertical-align:top}
 #nominaPage .nm-empty{padding:22px;border:1px dashed #cbddeb;border-radius:7px;background:#f9fcff;text-align:center;color:#718397;font-size:.84rem}
 #nominaPage .nm-alert{display:block;padding:11px 14px;border:1px solid #c6e4f8;background:#f1f9ff;color:#155579;border-radius:7px;margin-bottom:14px;font-size:.83rem}
 #nominaPage .nm-alert:empty{display:none}
 #nominaPage .nm-alert--error{border-color:#fecaca;background:#fff4f4;color:#991b1b}
 #nominaPage .nm-alert--ok{border-color:#b9e8cf;background:#f0fdf4;color:#14532d}
 #nominaPage .nm-note{padding:10px 12px;border-left:3px solid #e9ae34;background:#fffaf0;color:#735617;border-radius:5px;font-size:.79rem;margin:12px 0}
 #nominaPage [data-grupo='alimentacion'] .nm-nov-concepto,#nominaPage [data-grupo='alimentacion'] .nm-nov-horas,#nominaPage [data-grupo='alimentacion'] .nm-nov-ausencia,#nominaPage [data-grupo='alimentacion'] .nm-nov-remunerados,#nominaPage [data-grupo='alimentacion'] .nm-nov-iess,#nominaPage [data-grupo='alimentacion'] .nm-nov-medico,#nominaPage [data-grupo='alimentacion'] .nm-nov-referencia,
 #nominaPage [data-grupo='bonos'] .nm-nov-concepto,#nominaPage [data-grupo='bonos'] .nm-nov-horas,#nominaPage [data-grupo='bonos'] .nm-nov-ausencia,#nominaPage [data-grupo='bonos'] .nm-nov-remunerados,#nominaPage [data-grupo='bonos'] .nm-nov-iess,#nominaPage [data-grupo='bonos'] .nm-nov-medico,#nominaPage [data-grupo='bonos'] .nm-nov-referencia{display:none}
 #nominaPage [data-grupo='sobretiempo'] .nm-nov-concepto,#nominaPage [data-grupo='sobretiempo'] .nm-nov-importe,#nominaPage [data-grupo='sobretiempo'] .nm-nov-horas,#nominaPage [data-grupo='sobretiempo'] .nm-nov-ausencia,#nominaPage [data-grupo='sobretiempo'] .nm-nov-remunerados,#nominaPage [data-grupo='sobretiempo'] .nm-nov-iess,#nominaPage [data-grupo='sobretiempo'] .nm-nov-medico,#nominaPage [data-grupo='sobretiempo'] .nm-nov-detalle,#nominaPage [data-grupo='sobretiempo'] .nm-nov-referencia,
 #nominaPage [data-grupo='descuentos'] .nm-nov-concepto,#nominaPage [data-grupo='descuentos'] .nm-nov-importe,#nominaPage [data-grupo='descuentos'] .nm-nov-horas,#nominaPage [data-grupo='descuentos'] .nm-nov-ausencia,#nominaPage [data-grupo='descuentos'] .nm-nov-remunerados,#nominaPage [data-grupo='descuentos'] .nm-nov-iess,#nominaPage [data-grupo='descuentos'] .nm-nov-medico,#nominaPage [data-grupo='descuentos'] .nm-nov-detalle,#nominaPage [data-grupo='descuentos'] .nm-nov-referencia{display:none}
 #nominaPage .nm-nov-especial{display:none;grid-column:1/-1}
 #nominaPage details.nm-nov-especial{display:none}
 #nominaPage [data-grupo='alimentacion'] .nm-nov-naturaleza,#nominaPage [data-grupo='bonos'] .nm-nov-naturaleza,#nominaPage [data-grupo='sobretiempo'] .nm-nov-tiempo,#nominaPage [data-grupo='sobretiempo'] .nm-nov-fecha-detalle,#nominaPage [data-grupo='descuentos'] .nm-nov-descuentos,#nominaPage [data-grupo='legacy'] .nm-nov-fecha-detalle{display:block}
 #nominaPage [data-grupo='alimentacion'] .nm-nov-detalle,#nominaPage [data-grupo='bonos'] .nm-nov-detalle{order:1}
 #nominaPage [data-grupo='alimentacion'] .nm-nov-importe,#nominaPage [data-grupo='bonos'] .nm-nov-importe{order:2}
 #nominaPage [data-grupo='alimentacion'] .nm-nov-naturaleza,#nominaPage [data-grupo='bonos'] .nm-nov-naturaleza{order:3}
 #nominaPage .nm-totals{display:flex;gap:9px;flex-wrap:wrap;margin:12px 0}
 #nominaPage .nm-total{border:1px solid #d7e6f5;background:#f8fbfe;border-radius:7px;padding:8px 12px;min-width:130px}
 #nominaPage .nm-total strong{display:block;font-size:1.02rem;color:#0b4368}
 #nominaPage .nm-footer{display:flex;justify-content:space-between;gap:12px;align-items:center;flex-wrap:wrap;margin-top:16px}
 @media(max-width:1050px){#nominaPage .nm-grid{grid-template-columns:repeat(2,minmax(0,1fr))}}
 @media(max-width:640px){#nominaPage .nm-grid{grid-template-columns:1fr}#nominaPage .nm-field--wide{grid-column:span 1}#nominaPage .nm-document-grid{grid-template-columns:1fr}#nominaPage .nm-document .nm-context{grid-template-columns:1fr}#nominaPage .nm-signatures{flex-direction:column;gap:20px}}
 @media print{
  @page{size:auto;margin:10mm}
  aside,.app-sidebar,header,nav,#crm-return-alert-host,#litAlertasCRM,#litTramitesDevueltos,.nm-header,.nm-tabs,.nm-subtabs,.nm-actions,.nm-year-switch,.nm-card:not(.nm-card-print),.nm-btn,button,.x360-message-modal,.cob-master-cierre-alert,.sim-panel{display:none!important;visibility:hidden!important}
  body,.app-shell,.app-workspace,.app-main-panel,#nominaPage,form{display:block!important;margin:0!important;padding:0!important;width:100%!important;max-width:none!important;background:#fff!important;box-shadow:none!important}
  #nominaPage .nm-document{border:1px solid #cbd5e1!important;max-width:100%!important;margin:0 auto!important;padding:16px!important;box-shadow:none!important;page-break-inside:avoid!important}
  #nominaPage .nm-document table{min-width:0!important;width:100%!important;font-size:8.5pt!important}
 }
</style>
</asp:Content>
<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + IdVenta) %>'>Ver archivos PDF y ZIP</a>
    </section>

<section id="nominaPage" class="rfdIgnore" aria-label="Gestión de Nómina en Análisis">
 <div class="nm-card nm-header">
  <div><span class="nm-eyebrow">Flujo de Análisis · Servicios 85 / 86 / 87</span><h1>Nómina</h1>
   <div class="nm-muted">Vista anual de ventas mensuales; cada caso conserva su propio período.</div>
   <div class="nm-context"><span><strong>Cliente / empleador:</strong> <asp:Label ID="lblCliente" runat="server" /></span>
    <span><strong>Identificación:</strong> <asp:Label ID="lblIdentificacion" runat="server" /></span>
    <span><strong>Año:</strong> <asp:Label ID="lblAnio" runat="server" /></span>
    <span><strong>Paquete:</strong> <asp:Label ID="lblPaquete" runat="server" /></span>
    <span><strong>Caso actual:</strong> <asp:Label ID="lblVenta" runat="server" /></span>
    <span><strong>Estado del período:</strong> <asp:Label ID="lblEstado" runat="server" /></span></div>
  </div>
 </div>
 <asp:Label ID="lblMensaje" runat="server" EnableViewState="false" />
 <div class="nm-card"><div class="nm-section-head"><h2>Ventas del año</h2><span class="nm-muted">Cada mes conserva su propio caso de venta.</span></div>
  <div class="nm-body"><asp:Literal ID="ltAnual" runat="server" /></div></div>
 <div class="nm-card"><div class="nm-section-head"><h2>Período activo · <asp:Label ID="lblPeriodo" runat="server" /></h2><span class="nm-muted">Flujo estructurado según modelo de roles.</span></div>
  <div class="nm-body">
   <div class="nm-tabs" role="tablist">
    <asp:LinkButton ID="tabEmpleados" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="empleados" CausesValidation="false">1. Básico</asp:LinkButton>
    <asp:LinkButton ID="tabLista" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="lista" CausesValidation="false">2. Lista mensual</asp:LinkButton>
    <asp:LinkButton ID="tabNovedades" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="novedades" CausesValidation="false">3. Novedades</asp:LinkButton>
    <asp:LinkButton ID="tabCalculo" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="calculo" CausesValidation="false">4. Resumen</asp:LinkButton>
    <asp:LinkButton ID="tabRoles" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="roles" CausesValidation="false">5. Roles</asp:LinkButton>
    <asp:LinkButton ID="tabIess" runat="server" CssClass="nm-tab" OnClick="Tab_Click" CommandArgument="iess" CausesValidation="false">6. Valores a reportar</asp:LinkButton>
   </div>

   <asp:Panel ID="pnlEmpleados" runat="server">
    <div class="nm-actions" style="justify-content:space-between;margin-bottom:13px">
     <div>
      <h3 style="margin:0">Lista de Empleados · Básico (Basico-1)</h3>
      <span class="nm-muted">Maestro de trabajadores y condiciones laborales del período activo</span>
     </div>
     <asp:Button ID="btnAgregarEmpleado" runat="server" Text="+ Agregar empleado" CssClass="nm-btn" OnClick="btnAgregarEmpleado_Click" />
    </div>
    <div class="nm-sheet"><table><thead><tr>
     <th>Trabajador</th><th>Cédula / ID</th><th style="text-align:center">Tiempo</th><th>Departamento / Cargo</th><th style="text-align:center">Ingreso</th><th style="text-align:center">Fondo Reserva</th>
     <th style="text-align:center">Horas/sem</th><th style="text-align:center">Días afiliar</th><th style="text-align:right">Sueldo IESS</th><th style="text-align:right">Sueldo Completo</th><th style="text-align:right">Sueldo Aplicable</th>
     <th style="text-align:center">IESS</th><th>Décimos</th><th style="text-align:center">Estado</th><th style="text-align:center">Acción</th>
    </tr></thead><tbody>
     <asp:Repeater ID="repEmpleados" runat="server" OnItemCommand="repEmpleados_ItemCommand"><ItemTemplate><tr>
      <td><strong><%#: Eval("Apellidos") %> <%#: Eval("Nombres") %></strong></td>
      <td><%#: Eval("Identificacion") %></td>
      <td style="text-align:center"><span class='<%# Convert.ToString(Eval("Tiempo")) == "PARCIAL" ? "nm-badge nm-badge--warning" : "nm-badge" %>'><%#: Eval("Tiempo") %></span></td>
      <td><%#: Eval("Departamento") %><br/><small class="nm-muted"><%#: Eval("Cargo") %></small></td>
      <td style="text-align:center"><%#: Eval("FechaIngreso", "{0:dd/MM/yyyy}") %></td>
      <td style="text-align:center"><%#: Eval("Fondo") %></td>
      <td style="text-align:center"><%#: Eval("HorasSemanales", "{0:0.##}") %></td>
      <td style="text-align:center"><%#: Eval("DiasAfiliar") %></td>
      <td class="nm-money"><%#: Eval("SueldoIess", "{0:C2}") %></td>
      <td class="nm-money"><%#: Eval("SueldoReferencialCompleto", "{0:C2}") %></td>
      <td class="nm-money"><strong><%#: Eval("SueldoAplicable", "{0:C2}") %></strong></td>
      <td style="text-align:center"><%#: Eval("AfiliadoIess") %></td>
      <td><small><%#: Eval("Decimos") %></small></td>
      <td style="text-align:center"><%#: Eval("Estado") %></td>
      <td style="text-align:center"><asp:LinkButton runat="server" CssClass="nm-btn nm-btn--secondary" Text="Ver / nueva vigencia" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /></td>
     </tr></ItemTemplate></asp:Repeater></tbody></table></div>

    <asp:Panel ID="pnlEditorEmpleado" runat="server" Visible="false" CssClass="nm-card" style="margin-top:16px">
     <details class="nm-config-details" open="open"><summary class="nm-section-head">
      <div>
       <h2>Configuración laboral del trabajador (Basico-1)</h2>
       <span class="nm-muted">Los cambios de condiciones generan una nueva vigencia sin alterar el histórico cerrado.</span>
      </div>
     </summary>
     <div class="nm-body"><asp:HiddenField ID="hfEmpleadoId" runat="server" Value="0" />
      <div style="font-weight:700;color:#0b4368;margin-bottom:8px">1. Datos Operativos Principales</div>
      <div class="nm-grid">
       <label class="nm-field">Tipo identificación<asp:DropDownList ID="ddlTipoIdentificacion" runat="server"><asp:ListItem Value="CEDULA">Cédula</asp:ListItem><asp:ListItem Value="PASAPORTE">Pasaporte</asp:ListItem><asp:ListItem Value="RUC">RUC</asp:ListItem><asp:ListItem Value="EXTERIOR">Identificación exterior</asp:ListItem></asp:DropDownList></label>
       <label class="nm-field">Cédula / Identificación<asp:TextBox ID="txtIdentificacionEmpleado" runat="server" MaxLength="30" /></label>
       <label class="nm-field">Nombres<asp:TextBox ID="txtNombres" runat="server" MaxLength="120" /></label>
       <label class="nm-field">Apellidos<asp:TextBox ID="txtApellidos" runat="server" MaxLength="120" /></label>
       <label class="nm-field">Fecha de ingreso<asp:TextBox ID="txtFechaIngreso" runat="server" TextMode="Date" /></label>
       <label class="nm-field">Departamento<asp:TextBox ID="txtDepartamento" runat="server" MaxLength="120" /></label>
       <label class="nm-field">Cargo / Ocupación<asp:TextBox ID="txtCargo" runat="server" MaxLength="120" /></label>
       <label class="nm-field">Tiempo / Tipo jornada<asp:DropDownList ID="ddlTipoJornada" runat="server" onchange="nmActualizarJornada()"><asp:ListItem Value="COMPLETA">Completa (40h)</asp:ListItem><asp:ListItem Value="PARCIAL">Parcial (&lt; 40h)</asp:ListItem></asp:DropDownList></label>
       <label class="nm-field">Horas semanales<asp:TextBox ID="txtHorasSemanales" runat="server" TextMode="Number" step="any" oninput="nmActualizarJornada()" /></label>
       <label class="nm-field">Sueldo completo (base 40h)<asp:TextBox ID="txtSueldoCompleto" runat="server" TextMode="Number" step="any" oninput="nmActualizarJornada()" /></label>
       <label class="nm-field">Sueldo aplicable<asp:TextBox ID="txtSueldo" runat="server" TextMode="Number" step="any" /></label>
       <label class="nm-field">Afiliado IESS<asp:DropDownList ID="ddlIess" runat="server" onchange="nmActualizarJornada()"><asp:ListItem Value="SI">Sí</asp:ListItem><asp:ListItem Value="NO">No</asp:ListItem></asp:DropDownList></label>
       <label class="nm-field">Décimo tercero<asp:DropDownList ID="ddlD13" runat="server"><asp:ListItem Value="MENSUAL">Mensualizado</asp:ListItem><asp:ListItem Value="ACUMULADO">Acumulado</asp:ListItem></asp:DropDownList></label>
       <label class="nm-field">Décimo cuarto<asp:DropDownList ID="ddlD14" runat="server"><asp:ListItem Value="MENSUAL">Mensualizado</asp:ListItem><asp:ListItem Value="ACUMULADO">Acumulado</asp:ListItem></asp:DropDownList></label>
       <label class="nm-field">Fondo de reserva<asp:DropDownList ID="ddlFondo" runat="server"><asp:ListItem Value="ROL">Pago en rol</asp:ListItem><asp:ListItem Value="IESS">Acumulación / IESS</asp:ListItem></asp:DropDownList></label>
      </div>

      <div style="margin-top:16px;background:#f8fbfe;border:1px solid #cfe2f3;border-radius:8px;padding:12px 16px">
       <div style="font-weight:700;color:#0b4368;margin-bottom:8px">2. Valores Calculados por el Sistema (Informativos)</div>
       <div style="display:flex;gap:30px;flex-wrap:wrap">
        <div><span class="nm-muted">Días para afiliar (IESS):</span> <asp:Label ID="lblDiasAfiliarCalculado" runat="server" Font-Bold="true" Text="30 días" /></div>
        <div><span class="nm-muted">Sueldo para IESS:</span> <asp:Label ID="lblSueldoIessCalculado" runat="server" Font-Bold="true" Text="$ 0.00" /></div>
       </div>
      </div>

      <details class="nm-details" style="margin-top:16px">
       <summary>3. Configuración Avanzada y Vigencias (clic para ver / ocultar)</summary>
       <div class="nm-note" style="margin-top:10px">Parámetros avanzados del Código del Trabajo, vigencias temporales y datos condicionales de jornada parcial.</div>
       <div class="nm-grid" style="margin-top:10px">
        <label class="nm-field">Vigente desde<asp:TextBox ID="txtDesde" runat="server" TextMode="Date" /></label>
        <label class="nm-field">Vigente hasta (opcional)<asp:TextBox ID="txtHasta" runat="server" TextMode="Date" /></label>
        <label class="nm-field">Fecha de salida (opcional)<asp:TextBox ID="txtFechaSalida" runat="server" TextMode="Date" /></label>
        <label class="nm-field">Horas jornada diaria (opcional)<asp:TextBox ID="txtHorasDiarias" runat="server" TextMode="Number" step="any" /></label>
        <label class="nm-field">Régimen<asp:TextBox ID="txtRegimen" runat="server" Text="Código del Trabajo privado" Enabled="false" /></label>
        <label class="nm-field">Región D14<asp:DropDownList ID="ddlRegion" runat="server"><asp:ListItem Value="COSTA_INSULAR">Costa / Insular</asp:ListItem><asp:ListItem Value="SIERRA_AMAZONIA">Sierra / Amazonía</asp:ListItem></asp:DropDownList></label>
        <div id="nmCamposParcialIess" style="display:contents">
         <label class="nm-field">Otro empleador a tiempo completo<asp:DropDownList ID="ddlOtroEmpleador" runat="server"><asp:ListItem Value="">Seleccione si aplica</asp:ListItem><asp:ListItem Value="SI">Sí</asp:ListItem><asp:ListItem Value="NO">No</asp:ListItem></asp:DropDownList></label>
         <label class="nm-field">Base mínima IESS ocupacional<asp:TextBox ID="txtBaseIessOcupacional" runat="server" TextMode="Number" step="any" /></label>
        </div>
        <label class="nm-field nm-field--wide">Observaciones<asp:TextBox ID="txtObservacionEmpleado" runat="server" TextMode="MultiLine" MaxLength="500" /></label>
       </div>
      </details>

      <div class="nm-actions" style="margin-top:16px">
       <asp:Button ID="btnGuardarEmpleado" runat="server" Text="Guardar empleado / nueva vigencia" CssClass="nm-btn" OnClick="btnGuardarEmpleado_Click" />
       <asp:Button ID="btnCancelarEmpleado" runat="server" Text="Cancelar" CssClass="nm-btn nm-btn--secondary" OnClick="btnCancelarEmpleado_Click" />
      </div>
     </div></details>
    </asp:Panel>
   </asp:Panel>

   <asp:Panel ID="pnlLista" runat="server" Visible="false">
    <div class="nm-actions" style="justify-content:space-between;margin-bottom:13px">
     <div>
      <h3 style="margin:0">Lista Mensual · Días trabajados (Lista-2)</h3>
      <span class="nm-muted">Edite directamente los días trabajados y observaciones del mes activo. Los cambios se guardan y recalcularán el rol sin duplicar descuentos.</span>
     </div>
     <asp:Button ID="btnGuardarListaMensual" runat="server" Text="Guardar días trabajados" CssClass="nm-btn" OnClick="btnGuardarListaMensual_Click" />
    </div>
    <div class="nm-sheet">
     <table>
      <thead>
       <tr>
        <th style="width:40px;text-align:center">No.</th>
        <th>Trabajador</th>
        <th>Mes a pagar</th>
        <th style="width:130px;text-align:center">Días trabajados</th>
        <th>Observación</th>
       </tr>
      </thead>
      <tbody>
       <asp:Repeater ID="repListaMensual" runat="server">
        <ItemTemplate>
         <tr>
          <td style="text-align:center"><strong><%# Container.ItemIndex + 1 %></strong></td>
          <td>
           <asp:HiddenField ID="hfEmpleadoIdLista" runat="server" Value='<%# Eval("EmpleadoId") %>' />
           <asp:HiddenField ID="hfDiasComputablesLista" runat="server" Value='<%# Eval("DiasComputables") %>' />
           <strong><%#: Eval("Trabajador") %></strong><br/><small class="nm-muted"><%#: Eval("Identificacion") %></small>
          </td>
          <td><%#: Eval("MesNombre") %></td>
          <td style="text-align:center">
           <asp:TextBox ID="txtDiasTrabajados" runat="server" TextMode="Number" step="any" min="0" max="31"
                        style="width:85px;font-weight:700;text-align:center;font-size:1.05em"
                        Text='<%# Eval("DiasTrabajadosStr") %>' />
          </td>
          <td>
           <asp:TextBox ID="txtObservacionLista" runat="server" style="width:98%"
                        placeholder="Observación o motivo del ajuste..."
                        Text='<%# Eval("Observacion") %>' MaxLength="500" />
          </td>
         </tr>
        </ItemTemplate>
       </asp:Repeater>
      </tbody>
     </table>
    </div>
    <div style="margin-top:18px">
     <details class="nm-details">
      <summary>Consultar registro anual de días trabajados (Lista-2)</summary>
      <div style="margin-top:12px">
       <asp:Literal ID="ltListaAnual" runat="server" />
      </div>
     </details>
    </div>
    <asp:Literal ID="ltListaMensual" runat="server" Visible="false" />
    <asp:LinkButton ID="btnIrDescuentos" runat="server" Visible="false" />
   </asp:Panel>

   <asp:Panel ID="pnlNovedades" runat="server" Visible="false">
    <h3>Novedades del período · <asp:Label ID="lblNovedadGrupo" runat="server" /></h3>
    <div class="nm-subtabs" aria-label="Tipos de novedades">
     <asp:LinkButton ID="subFondo" runat="server" CssClass="nm-subtab" CommandArgument="fondo" OnClick="NovedadTab_Click" CausesValidation="false">Fondo de Reserva</asp:LinkButton>
     <asp:LinkButton ID="subAlimentacion" runat="server" CssClass="nm-subtab" CommandArgument="alimentacion" OnClick="NovedadTab_Click" CausesValidation="false">Alimentación</asp:LinkButton>
     <asp:LinkButton ID="subBonos" runat="server" CssClass="nm-subtab" CommandArgument="bonos" OnClick="NovedadTab_Click" CausesValidation="false">Bonos</asp:LinkButton>
     <asp:LinkButton ID="subSobretiempo" runat="server" CssClass="nm-subtab" CommandArgument="sobretiempo" OnClick="NovedadTab_Click" CausesValidation="false">Sobretiempo</asp:LinkButton>
     <asp:LinkButton ID="subDescuentos" runat="server" CssClass="nm-subtab" CommandArgument="descuentos" OnClick="NovedadTab_Click" CausesValidation="false">Descuentos</asp:LinkButton>
    </div>
    <asp:Literal ID="ltNovedadResumen" runat="server" />
    <asp:Panel ID="pnlFondo" runat="server" Visible="false"><asp:Literal ID="ltFondo" runat="server" /></asp:Panel>
    <asp:Panel ID="pnlEditorNovedad" runat="server">
    <details class="nm-details"><summary>Ver registros del mes para editar o eliminar</summary>
    <div class="nm-table-wrap"><table><thead><tr><th>Trabajador</th><th class="nm-center">Fecha / mes</th><th>Concepto</th><th>Detalle</th><th>Clasificación</th><th class="nm-money">Valor</th><th class="nm-money">Horas</th><th class="nm-money">Días</th><th>Referencia</th><th class="nm-center">Acciones</th></tr></thead><tbody>
     <asp:Repeater ID="repNovedades" runat="server" OnItemCommand="repNovedades_ItemCommand"><ItemTemplate><tr>
      <td><%#: Eval("Trabajador") %></td><td class="nm-center"><%#: Eval("FechaAplicacion", "{0:dd/MM/yyyy}") %></td><td><%#: Eval("Concepto") %></td><td><%#: Eval("Detalle") %></td><td><%#: Eval("Naturaleza") %></td><td class="nm-money"><%#: Eval("Importe", "{0:C2}") %></td><td class="nm-money"><%#: Eval("Horas", "{0:0.######}") %></td><td class="nm-money"><%#: Eval("DiasAusencia", "{0:0.####}") %></td><td><%#: Eval("Referencia") %></td>
      <td class="nm-center"><asp:LinkButton runat="server" Text="Editar" CssClass="nm-btn nm-btn--secondary" CommandName="Editar" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /> <asp:LinkButton runat="server" Text="Eliminar" CssClass="nm-btn nm-btn--secondary" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' OnClientClick="return confirm('¿Eliminar esta novedad?');" CausesValidation="false" /></td>
     </tr></ItemTemplate></asp:Repeater></tbody></table></div></details>
    <div class="nm-card" id="nmNovedadEditor" style="margin-top:17px"><div class="nm-section-head"><h2>Agregar / editar registro del mes</h2><span class="nm-muted">La venta fija el mes. Los importes se reflejan al recalcular.</span></div><div class="nm-body"><asp:HiddenField ID="hfNovedadId" runat="server" Value="0" />
    <div class="nm-grid">
     <label class="nm-field">Trabajador<asp:DropDownList ID="ddlTrabajadorNovedad" runat="server" CssClass="rfdIgnore nm-select" AutoPostBack="true" OnSelectedIndexChanged="ddlTrabajadorNovedad_Changed" /></label>
     <details class="nm-details nm-nov-fecha-detalle nm-nov-especial"><summary>Fecha de aplicación (si hubo cambio de vigencia o permiso médico)</summary><label class="nm-field nm-nov-fecha">Fecha de aplicación<asp:TextBox ID="txtFechaNovedad" runat="server" TextMode="Date" /></label></details>
     <label class="nm-field nm-nov-concepto">Concepto<asp:DropDownList ID="ddlConcepto" runat="server" CssClass="rfdIgnore nm-select">
       <asp:ListItem Value="COMISION">Ingreso · Comisión</asp:ListItem><asp:ListItem Value="BONO">Ingreso · Bono / gratificación</asp:ListItem>
       <asp:ListItem Value="ALIMENTACION">Ingreso / informativo · Alimentación</asp:ListItem><asp:ListItem Value="HORA_50">Ingreso · Horas 50 %</asp:ListItem><asp:ListItem Value="HORA_100">Ingreso · Horas 100 %</asp:ListItem>
       <asp:ListItem Value="HORA_25">Pendiente · Horas 25 % (sin cálculo)</asp:ListItem>
       <asp:ListItem Value="PRESTAMO_HIPOTECARIO">Descuento · Préstamo hipotecario</asp:ListItem><asp:ListItem Value="PRESTAMO_QUIROGRAFARIO">Descuento · Préstamo quirografario</asp:ListItem>
       <asp:ListItem Value="ANTICIPO">Descuento · Anticipo</asp:ListItem><asp:ListItem Value="OTRO_DESCUENTO">Descuento · Otro</asp:ListItem>
       <asp:ListItem Value="IMPUESTO_RENTA">Descuento · Impuesto a la renta</asp:ListItem><asp:ListItem Value="RETENCION_JUDICIAL">Descuento · Retención judicial</asp:ListItem>
       <asp:ListItem Value="AUSENCIA">Tiempo · Ausencia</asp:ListItem><asp:ListItem Value="PERMISO_MEDICO">Tiempo · Permiso médico</asp:ListItem>
      </asp:DropDownList></label>
     <details class="nm-details nm-nov-naturaleza nm-nov-especial"><summary>Clasificación (opcional)</summary><label class="nm-field">Tratamiento del valor<asp:DropDownList ID="ddlNaturaleza" runat="server" CssClass="rfdIgnore nm-select">
       <asp:ListItem Value="">No aplica</asp:ListItem><asp:ListItem Value="REMUNERATIVO">Bono remunerativo</asp:ListItem><asp:ListItem Value="NO_REMUNERATIVO">Bono no remunerativo</asp:ListItem>
       <asp:ListItem Value="REMUNERACION">Alimentación como remuneración</asp:ListItem><asp:ListItem Value="REEMBOLSO">Alimentación reembolso</asp:ListItem><asp:ListItem Value="ESPECIE_TERCERO">Alimentación en especie / tercero</asp:ListItem>
      </asp:DropDownList></label></details>
     <label class="nm-field nm-nov-importe">Valor<asp:TextBox ID="txtNovedadImporte" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-nov-horas">Horas (extras)<asp:TextBox ID="txtNovedadHoras" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-nov-ausencia">Días de ausencia<asp:TextBox ID="txtDiasAusencia" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-nov-remunerados">Días remunerados confirmados<asp:TextBox ID="txtDiasRemunerados" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-nov-iess">Días cubiertos IESS (informativo)<asp:TextBox ID="txtDiasIess" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-nov-medico">Valor confirmado médico (informativo)<asp:TextBox ID="txtValorMedico" runat="server" TextMode="Number" /></label>
     <label class="nm-field nm-field--wide nm-nov-detalle">Detalle<asp:TextBox ID="txtDetalleNovedad" runat="server" TextMode="MultiLine" MaxLength="1000" /></label>
     <label class="nm-field nm-field--wide nm-nov-referencia">Referencia / respaldo<asp:TextBox ID="txtReferenciaNovedad" runat="server" MaxLength="250" /></label>
     <div class="nm-nov-especial nm-nov-tiempo"><div class="nm-grid">
      <label class="nm-field">Horas extras 25 % (informativas)<asp:TextBox ID="txtHoras25" runat="server" TextMode="Number" step="any" min="0" oninput="nmCalcularSobretiempo()" /></label>
      <label class="nm-field">Sueldo completo<asp:TextBox ID="txtSueldoSobretiempo" runat="server" ReadOnly="true" /></label>
      <label class="nm-field">Horas extras 50 %<asp:TextBox ID="txtHoras50" runat="server" TextMode="Number" step="any" min="0" oninput="nmCalcularSobretiempo()" /></label>
      <label class="nm-field">Horas extras 100 %<asp:TextBox ID="txtHoras100" runat="server" TextMode="Number" step="any" min="0" oninput="nmCalcularSobretiempo()" /></label>
      <label class="nm-field">Valor horas extras 50 %<asp:TextBox ID="txtValorHoras50" runat="server" ReadOnly="true" /></label>
      <label class="nm-field">Valor horas extras 100 %<asp:TextBox ID="txtValorHoras100" runat="server" ReadOnly="true" /></label>
      <asp:HiddenField ID="hfFactor50" runat="server" /><asp:HiddenField ID="hfFactor100" runat="server" />
     </div></div>
     <div class="nm-nov-especial nm-nov-descuentos"><div class="nm-grid">
      <label class="nm-field">Anticipos<asp:TextBox ID="txtDesAnticipo" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Concepto<asp:TextBox ID="txtDesConcepto" runat="server" MaxLength="1000" /></label>
      <label class="nm-field">Descuentos varios<asp:TextBox ID="txtDesVarios" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Préstamo hipotecario<asp:TextBox ID="txtDesHipotecario" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Préstamo quirografario<asp:TextBox ID="txtDesQuirografario" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Imp. renta<asp:TextBox ID="txtDesRenta" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Ret. judicial<asp:TextBox ID="txtDesJudicial" runat="server" TextMode="Number" step="any" min="0" /></label>
      <label class="nm-field">Días permiso médico<asp:TextBox ID="txtDesMedico" runat="server" TextMode="Number" step="any" min="0" oninput="nmFechaPermiso()" /></label>
     </div></div>
    </div><div class="nm-actions" style="margin:14px 0"><asp:Button ID="btnGuardarNovedad" runat="server" Text="Agregar novedad" CssClass="nm-btn" OnClick="btnGuardarNovedad_Click" /><asp:Button ID="btnCancelarNovedad" runat="server" Text="Cancelar edición" CssClass="nm-btn nm-btn--secondary" OnClick="btnCancelarNovedad_Click" CausesValidation="false" /></div></div></div>
    </asp:Panel>
   </asp:Panel>

   <asp:Panel ID="pnlCalculo" runat="server" Visible="false">
    <div class="nm-actions" style="justify-content:space-between"><div><h3>Resumen mensual / cálculo</h3><div class="nm-muted">Una fila por trabajador. Los importes proceden exclusivamente del resultado guardado por NominaMotor.</div></div><asp:Button ID="btnCalcular" runat="server" Text="Calcular / recalcular" CssClass="nm-btn" OnClick="btnCalcular_Click" /></div>
    <asp:Literal ID="ltResumen" runat="server" />
   </asp:Panel>

   <asp:Panel ID="pnlRoles" runat="server" Visible="false">
    <h3>Rol individual</h3><div class="nm-muted">Documento de pago del trabajador; los valores se leen del resultado guardado. Si falta cálculo, se muestra su estructura pendiente.</div><label class="nm-field" style="max-width:380px;margin-top:12px">Trabajador<asp:DropDownList ID="ddlTrabajadorRol" runat="server" CssClass="rfdIgnore nm-select" AutoPostBack="true" OnSelectedIndexChanged="ddlTrabajadorRol_Changed" /></label>
    <asp:Literal ID="ltRolIndividual" runat="server" />
    <div style="margin-top:12px">
     <button type="button" class="nm-btn nm-btn--secondary" onclick="nmImprimirDocumento('nmRolIndividualDoc', 'Rol Individual de Pagos', 'portrait')">&#128438; Imprimir rol individual</button>
     <button type="button" class="nm-btn nm-btn--secondary" onclick="nmImprimirDocumento('nmRolIndividualDoc', 'Rol Individual de Pagos', 'portrait', true)">Guardar rol individual como PDF</button>
    </div>
    <h3 style="margin-top:28px">Rol general del período</h3>
    <asp:Literal ID="ltRolGeneral" runat="server" />
    <div style="margin-top:12px">
     <button type="button" class="nm-btn nm-btn--secondary" onclick="nmImprimirDocumento('nmRolGeneralDoc', 'Rol General de Nómina', 'landscape')">&#128438; Imprimir rol general</button>
     <button type="button" class="nm-btn nm-btn--secondary" onclick="nmImprimirDocumento('nmRolGeneralDoc', 'Rol General de Nómina', 'landscape', true)">Guardar rol general como PDF</button>
    </div>
   </asp:Panel>

   <asp:Panel ID="pnlIess" runat="server" Visible="false"><h3>Valores a reportar · <asp:Label ID="lblIessAnio" runat="server" /></h3>
    <div class="nm-muted">Horas 50 % y 100 % calculadas para el período activo.</div>
    <asp:Literal ID="ltIess" runat="server" />
   </asp:Panel>
  </div></div>

  <div class="nm-card"><div class="nm-section-head"><h2>Guardar y cerrar</h2><span class="nm-muted">El borrador no finaliza la venta. El cierre conserva el histórico.</span></div>
   <div class="nm-body nm-footer"><asp:HyperLink ID="lnkVolver" runat="server" CssClass="nm-btn nm-btn--secondary" Text="← Volver al flujo" />
    <div class="nm-actions"><asp:Button ID="btnGuardarBorrador" runat="server" Text="Guardar borrador" CssClass="nm-btn nm-btn--secondary" OnClick="btnGuardarBorrador_Click" />
     <asp:Button ID="btnCerrar" runat="server" Text="Confirmar y cerrar mes" CssClass="nm-btn nm-btn--warn" OnClick="btnCerrar_Click" OnClientClick="return confirm('¿Cerrar el período de nómina? Sus resultados quedarán en solo lectura.');" />
     <asp:Button ID="btnFinalizar" runat="server" Text="Finalizar en Análisis" CssClass="nm-btn" OnClick="btnFinalizar_Click" OnClientClick="return confirm('¿Finalizar el caso cerrado en el flujo de Análisis?');" /></div></div></div>
</section>
<script>
function nmActualizarJornada() {
    var ddlJornada = document.getElementById('<%= ddlTipoJornada.ClientID %>');
    var txtHoras = document.getElementById('<%= txtHorasSemanales.ClientID %>');
    var txtSueldoComp = document.getElementById('<%= txtSueldoCompleto.ClientID %>');
    var txtSueldo = document.getElementById('<%= txtSueldo.ClientID %>');
    var ddlIess = document.getElementById('<%= ddlIess.ClientID %>');
    var rowParcial = document.getElementById('nmCamposParcialIess');
    var lblDiasAfiliar = document.getElementById('<%= lblDiasAfiliarCalculado.ClientID %>');
    var lblSueldoIess = document.getElementById('<%= lblSueldoIessCalculado.ClientID %>');

    if (!ddlJornada) return;
    var esParcial = ddlJornada.value === 'PARCIAL';
    var esAfiliado = ddlIess && ddlIess.value === 'SI';

    if (rowParcial) {
        rowParcial.style.display = (esParcial && esAfiliado) ? 'contents' : 'none';
    }

    var horas = parseFloat(txtHoras ? txtHoras.value : '40') || 40;
    if (!esParcial && txtHoras && (!txtHoras.value || parseFloat(txtHoras.value) < 40)) {
        txtHoras.value = '40';
        horas = 40;
    }
    var sComp = parseFloat(txtSueldoComp ? txtSueldoComp.value : '0') || 0;
    if (sComp <= 0 && txtSueldo && parseFloat(txtSueldo.value) > 0 && !esParcial) {
        sComp = parseFloat(txtSueldo.value);
        if (txtSueldoComp) txtSueldoComp.value = sComp.toFixed(2);
    }

    var diasAfiliar = esParcial ? Math.floor((30 * horas) / 40) : 30;
    var sueldoIess = sComp > 0 ? ((horas * sComp) / 40) : (parseFloat(txtSueldo ? txtSueldo.value : '0') || 0);

    if (lblDiasAfiliar) lblDiasAfiliar.innerText = diasAfiliar + (esParcial ? ' días (jornada parcial)' : ' días (mes completo)');
    if (lblSueldoIess) lblSueldoIess.innerText = '$ ' + sueldoIess.toFixed(2);

    if (esParcial && sComp > 0 && txtSueldo && (document.activeElement === txtHoras || document.activeElement === txtSueldoComp || document.activeElement === ddlJornada)) {
        txtSueldo.value = sueldoIess.toFixed(2);
    }
}
document.addEventListener('DOMContentLoaded', function() { nmActualizarJornada(); });
function nmCalcularSobretiempo() {
    var trabajador = document.getElementById('<%= ddlTrabajadorNovedad.ClientID %>');
    if (!trabajador) return;
    var opcion = trabajador.options[trabajador.selectedIndex];
    var base = parseFloat(opcion && opcion.getAttribute('data-basehora')) || 0;
    var sueldo = document.getElementById('<%= txtSueldoSobretiempo.ClientID %>');
    if (sueldo) sueldo.value = opcion ? (opcion.getAttribute('data-sueldo') || '') : '';
    var calculos = [
        ['<%= txtHoras50.ClientID %>', '<%= hfFactor50.ClientID %>', '<%= txtValorHoras50.ClientID %>'],
        ['<%= txtHoras100.ClientID %>', '<%= hfFactor100.ClientID %>', '<%= txtValorHoras100.ClientID %>']
    ];
    calculos.forEach(function (campos) {
        var horas = document.getElementById(campos[0]);
        var factor = document.getElementById(campos[1]);
        var valor = document.getElementById(campos[2]);
        if (valor) valor.value = base > 0 && factor && parseFloat(factor.value) > 0
            ? (base * parseFloat(factor.value) * (parseFloat(horas.value) || 0)).toFixed(2) : '';
    });
}
document.addEventListener('DOMContentLoaded', nmCalcularSobretiempo);
function nmFechaPermiso() {
    var dias = document.getElementById('<%= txtDesMedico.ClientID %>');
    var fecha = document.getElementById('<%= txtFechaNovedad.ClientID %>');
    var detalle = fecha && fecha.closest('details');
    if (!detalle) return;
    if (dias && parseFloat(dias.value) > 0) { detalle.style.display = 'block'; detalle.open = true; }
    else if (fecha.closest('[data-grupo="descuentos"]')) detalle.style.display = '';
    else if (fecha.closest('[data-grupo="legacy"]')) detalle.open = true;
}
document.addEventListener('DOMContentLoaded', nmFechaPermiso);
function nmImprimirDocumento(elementId, titulo, orientacion, guardarPdf) {
    var source = document.getElementById(elementId);
    if (!source) return false;
    var landscape = orientacion === 'landscape';
    var printWindow = window.open('', '_blank', landscape ? 'width=1100,height=750' : 'width=850,height=900');
    if (!printWindow) {
        if (guardarPdf) alert('Permita la ventana emergente para guardar el rol como PDF.');
        else window.print();
        return false;
    }
    var styles = '<style>'
        + '@page{size:' + (landscape ? 'landscape' : 'portrait') + ';margin:10mm;}'
        + 'body{font-family:Arial,Helvetica,sans-serif;color:#17324d;margin:0;padding:12px;background:#fff;}'
        + '.nm-document{border:1px solid #cbd5e1;border-radius:6px;padding:20px;max-width:' + (landscape ? '100%' : '760px') + ';margin:0 auto;box-shadow:none;}'
        + '.nm-document-title{text-align:center;text-transform:uppercase;letter-spacing:.08em;color:#0b4368;font-weight:800;font-size:16px;margin:0 0 12px;border-bottom:2px solid #0879b9;padding-bottom:6px;}'
        + '.nm-context{display:grid;grid-template-columns:repeat(3,1fr);gap:6px 14px;padding:10px 14px;background:#f8fbfe;border:1px solid #d7e6f5;border-radius:6px;font-size:11px;margin-bottom:12px;}'
        + '.nm-context span{display:block;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;}'
        + '.nm-document-grid{display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-bottom:12px;}'
        + '.nm-rol-box{border:1px solid #cbd5e1;border-radius:6px;overflow:hidden;}'
        + '.nm-rol-box h3{margin:0;padding:7px 10px;background:#f0f7fd;color:#0b4368;font-size:12px;font-weight:800;border-bottom:1px solid #cbd5e1;text-transform:uppercase;}'
        + '.nm-rol-table{width:100%!important;border-collapse:collapse;font-size:11px;table-layout:fixed;}'
        + '.nm-rol-table td,.nm-rol-table th{padding:5px 8px;border-bottom:1px solid #eef2f6;vertical-align:middle;}'
        + '.nm-rol-table .nm-concept{width:65%;color:#1e293b;}'
        + '.nm-rol-table .nm-money{width:35%;text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums;font-weight:600;}'
        + '.nm-rol-table .nm-total-row th{background:#f1f8fe;color:#0b4368;font-weight:800;border-top:1.5px solid #94a3b8;border-bottom:0;padding:6px 8px;font-size:11px;}'
        + '.nm-amount{background:#f0f7fd;border:1.5px solid #93c5fd;border-radius:6px;padding:10px 14px;display:flex;justify-content:space-between;align-items:center;font-size:13px;font-weight:800;color:#0b4368;margin:12px 0;}'
        + '.nm-info-box{background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;padding:8px 12px;font-size:11px;margin-top:10px;}'
        + '.nm-signatures{display:flex;justify-content:space-around;gap:30px;margin-top:45px;text-align:center;page-break-inside:avoid;}'
        + '.nm-signatures span{border-top:1px solid #475569;padding-top:6px;display:inline-block;width:200px;font-size:11px;font-weight:600;color:#334155;}'
        + '.nm-sheet table{width:100%;border-collapse:collapse;font-size:10px;}'
        + '.nm-sheet th,.nm-sheet td{padding:5px 6px;border:1px solid #cbd5e1;}'
        + '.nm-sheet th{background:#f1f5f9;font-weight:700;color:#0f172a;}'
        + '.nm-group-head{background:#e2e8f0!important;font-weight:800;text-align:center;}'
        + '.nm-money{text-align:right;white-space:nowrap;}'
        + '</style>';
    printWindow.document.open();
    printWindow.document.write('<!DOCTYPE html><html><head><meta charset="utf-8"/><title>' + (titulo || 'Rol de Pagos') + '</title>' + styles + '</head><body>' + source.outerHTML + '</body></html>');
    printWindow.document.close();
    printWindow.focus();
    if (guardarPdf) alert('En el cuadro de impresión, seleccione "Guardar como PDF" como destino.');
    setTimeout(function () {
        printWindow.print();
        if (!guardarPdf) printWindow.close();
    }, 250);
    return false;
}
</script>
</asp:Content>
