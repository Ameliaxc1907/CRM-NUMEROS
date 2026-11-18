<%@ Page Title="Análisis - Proyección de Gastos Personales" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ProyeccionGastosAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.ProyeccionGastosAnalisis" MaintainScrollPositionOnPostBack="true" ResponseEncoding="utf-8" %>
<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
<style>
 #pgPage,#pgPage *{box-sizing:border-box}
 #pgPage{max-width:1480px;margin:14px auto 40px;padding:0 16px;color:#17324d;font-family:'Segoe UI',Arial,sans-serif;text-align:left}
 #pgPage .pg-card{background:#fff;border:1px solid #d5e5f2;border-radius:11px;box-shadow:0 3px 12px rgba(25,58,89,.05);margin-bottom:14px;overflow:hidden}
 #pgPage .pg-head{padding:21px 24px;border-top:4px solid #087dbc;background:#fff}
 #pgPage h1{font-size:26px;color:#073b59;margin:4px 0 16px;font-weight:800}
 #pgPage h2{font-size:17px;color:#073b59;margin:0}
 #pgPage h3{font-size:14px;color:#075985;margin:0 0 12px}
 #pgPage .pg-kicker{font-size:11px;color:#087dbc;font-weight:800;letter-spacing:.07em}
 #pgPage .pg-meta{display:flex;flex-wrap:wrap;gap:12px 24px;font-size:13px}
 #pgPage .pg-meta span{color:#60758b}
 #pgPage .pg-badge{background:#eaf5ff;border:1px solid #b9dffd;color:#075985;padding:5px 9px;border-radius:7px;font-weight:700}
 #pgPage .pg-warning{background:#fff7e8;color:#8b5207;border:1px solid #ffd48c;border-radius:8px;padding:12px 15px;margin:15px 0;line-height:1.5}
 #pgPage .pg-message{padding:12px 16px;border-radius:8px;margin:12px 0;background:#eef8fd;border:1px solid #c4e3f6;color:#07476e}
 #pgPage .pg-error{background:#fff3f3;color:#9d2424;border-color:#f4b6b6}
 #pgPage .pg-tabs{display:flex;flex-wrap:wrap;gap:7px;padding:12px;border-bottom:1px solid #d5e5f2;background:#f5faff}
 #pgPage .pg-tab{border:1px solid #bfd7e9;background:#fff;color:#075985;border-radius:7px;padding:9px 14px;font-weight:700;cursor:pointer}
 #pgPage .pg-tab.active{background:#087dbc;border-color:#087dbc;color:#fff}
 #pgPage .pg-pane{display:none;padding:20px 22px}
 #pgPage .pg-pane.active{display:block}
 #pgPage .pg-section{background:#f8fbfe;border:1px solid #e0ecf5;border-radius:8px;padding:15px;margin:14px 0}
 #pgPage .pg-toolbar{display:flex;flex-wrap:wrap;justify-content:space-between;align-items:center;gap:8px;margin-bottom:14px}
 #pgPage .pg-actions{display:flex;flex-wrap:wrap;gap:8px;align-items:center}
 #pgPage .pg-btn{display:inline-flex;align-items:center;justify-content:center;border:1px solid #087dbc;border-radius:7px;background:#087dbc;color:#fff!important;padding:9px 13px;font-size:12px;font-weight:700;text-decoration:none!important;cursor:pointer;min-height:36px}
 #pgPage .pg-btn:hover{background:#05689f;color:#fff!important}
 #pgPage .pg-btn.secondary{background:#fff;color:#075985!important;border-color:#acd2ec}
 #pgPage .pg-btn.secondary:hover{background:#edf7ff}
 #pgPage .pg-btn[disabled],#pgPage a.pg-btn.aspNetDisabled{opacity:.55;cursor:not-allowed}
 #pgPage button.pg-tab{background:#fff!important;background-image:none!important;border:1px solid #bfd7e9!important;color:#075985!important;box-shadow:none!important;text-shadow:none!important}
 #pgPage button.pg-tab.active{background:#087dbc!important;background-image:none!important;border-color:#087dbc!important;color:#fff!important}
 #pgPage a.pg-btn,#pgPage button.pg-btn{background:#087dbc!important;background-image:none!important;border-color:#087dbc!important;color:#fff!important;box-shadow:none!important;text-shadow:none!important}
 #pgPage a.pg-btn:hover,#pgPage button.pg-btn:hover{background:#05689f!important;border-color:#05689f!important}
 #pgPage a.pg-btn.secondary,#pgPage button.pg-btn.secondary{background:#fff!important;background-image:none!important;border-color:#acd2ec!important;color:#075985!important}
 #pgPage a.pg-btn.secondary:hover,#pgPage button.pg-btn.secondary:hover{background:#edf7ff!important}
 #pgPage .pg-table-wrap{overflow:auto}
 #pgPage .pg-table{border-collapse:collapse;width:100%;font-size:12px}
 #pgPage .pg-table th{background:#f0f7fc;color:#355470;text-align:left;padding:11px 9px;white-space:nowrap;border-bottom:1px solid #c9dce9}
 #pgPage .pg-table td{padding:11px 9px;border-bottom:1px solid #e8eff5;vertical-align:middle}
 #pgPage .pg-table tr:hover td{background:#fafdff}
 #pgPage .pg-link{color:#087dbc;font-weight:700;text-decoration:none;margin-right:10px}
 #pgPage .pg-link.delete{color:#bb2533}
 #pgPage .pg-grid{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:14px}
 #pgPage .pg-field{display:flex;flex-direction:column;gap:5px;min-width:0}
 #pgPage .pg-field label{font-size:11px;font-weight:800;color:#45627c;text-transform:uppercase}
 #pgPage .pg-input{width:100%;height:39px;border:1px solid #a9c8df;border-radius:7px;padding:8px 10px;background:#fff;color:#17324d;font-size:13px}
 #pgPage .pg-input:focus{outline:2px solid #a8dbfa;border-color:#087dbc}
 #pgPage .pg-input[disabled]{background:#edf3f7;color:#45627c}
 #pgPage .pg-calc{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:9px}
 #pgPage .pg-metric{padding:11px 13px;background:#f6faff;border:1px solid #d8e7f4;border-radius:8px}
 #pgPage .pg-metric small{display:block;color:#58738d;margin-bottom:5px}
 #pgPage .pg-metric strong{font-size:16px;color:#063e62}
 #pgPage .pg-metric.total{background:#e8f5ff;border-color:#a8d8f6}
 #pgPage .pg-note{font-size:12px;color:#60758b;line-height:1.5}
 #pgPage .pg-modal[hidden]{display:none}
 #pgPage .pg-modal{position:fixed;inset:0;z-index:2000;background:rgba(10,31,52,.6);padding:5vh 12px;overflow:auto}
 #pgPage .pg-dialog{max-width:820px;margin:auto;background:#fff;border:1px solid #c9deed;border-radius:10px;box-shadow:0 18px 45px rgba(12,35,56,.28);overflow:hidden}
 #pgPage .pg-dialog-head{padding:15px 18px;background:#edf7ff;color:#075985;font-weight:800}
 #pgPage .pg-dialog-body{padding:15px 18px;max-height:60vh;overflow:auto}
 #pgPage .pg-dialog-foot{padding:12px 18px;border-top:1px solid #d7e6f5;display:flex;justify-content:flex-end;gap:8px}
 #pgPage .pg-print{background:#fff;border:1px solid #d5e5f2;max-width:850px;margin:0 auto;padding:30px 36px;color:#152c42}
 #pgPage .pg-print h2{text-align:center;font-size:19px;margin-bottom:15px}
 #pgPage .pg-print table{width:100%;border-collapse:collapse;margin:12px 0;font-size:12px}
 #pgPage .pg-print th,#pgPage .pg-print td{border:1px solid #c3d6e4;padding:8px;text-align:left}
 #pgPage .pg-print th{background:#f0f7fc}
 #pgPage .pg-signatures{display:flex;gap:60px;justify-content:space-around;margin-top:70px;text-align:center}
 #pgPage .pg-signatures div{border-top:1px solid #60758b;padding-top:8px;min-width:200px}
 @media(max-width:900px){#pgPage .pg-grid,#pgPage .pg-calc{grid-template-columns:repeat(2,minmax(0,1fr))}}
 @media(max-width:580px){#pgPage .pg-grid,#pgPage .pg-calc{grid-template-columns:1fr}#pgPage .pg-pane{padding:14px}#pgPage .pg-head{padding:16px}}
 @media print{body *{visibility:hidden!important}#pgPage #pgPrintForm,#pgPage #pgPrintForm *{visibility:visible!important}#pgPage #pgPrintForm{position:absolute;top:0;left:0;width:100%;max-width:none;margin:0;padding:20mm;border:0;box-shadow:none}#pgPage .pg-card{border:0;box-shadow:none} @page{size:A4;margin:12mm}}
</style>
</asp:Content>
<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + CasoId) %>'>Ver archivos PDF y ZIP</a>
    </section>

<div id="pgPage">
    <asp:HiddenField ID="hfTab" runat="server" Value="trabajadores" />
    <asp:HiddenField ID="hfTrabajador" runat="server" Value="0" />
    <section class="pg-card pg-head">
        <div class="pg-kicker">ANÁLISIS · SERVICIO 97</div>
        <h1>Proyección de Gastos Personales</h1>
        <div class="pg-meta"><div><span>Cliente / empleador</span><br/><strong><asp:Literal ID="litCliente" runat="server" /></strong></div>
            <div><span>RUC</span><br/><strong><asp:Literal ID="litRuc" runat="server" /></strong></div>
            <div><span>Ejercicio</span><br/><strong><asp:Literal ID="litAnio" runat="server" /></strong></div>
            <div><span>Estado</span><br/><span class="pg-badge"><asp:Literal ID="litEstado" runat="server" /></span></div></div>
        <asp:Panel ID="pnlAnioPendiente" runat="server" CssClass="pg-warning" Visible="false"><strong>AÑO FISCAL PENDIENTE.</strong> Año fiscal no registrado en la gestión. No es posible calcular la Proyección de Gastos hasta definir el ejercicio fiscal. Puede consultar los datos, pero no calcular, validar, importar ni finalizar.</asp:Panel>
        <asp:Panel ID="pnlSinParametros" runat="server" CssClass="pg-warning" Visible="false">No existe configuración vigente para Proyección de Gastos del ejercicio fiscal <asp:Literal ID="litAnioSinParametro" runat="server" />. El cálculo, la validación y la finalización están bloqueados.</asp:Panel>
        <asp:Panel ID="pnlMensaje" runat="server" CssClass="pg-message" Visible="false"><asp:Literal ID="litMensaje" runat="server" /></asp:Panel>
    </section>
    <section class="pg-card">
        <nav class="pg-tabs" aria-label="Etapas de Proyección">
            <button type="button" class="pg-tab" data-tab="trabajadores" onclick="pgTab('trabajadores')">1. Trabajadores</button>
            <button type="button" class="pg-tab" data-tab="proyeccion" onclick="pgTab('proyeccion')">2. Proyección</button>
            <button type="button" class="pg-tab" data-tab="calculo" onclick="pgTab('calculo')">3. Cálculo</button>
            <button type="button" class="pg-tab" data-tab="formulario" onclick="pgTab('formulario')">4. Formulario</button>
        </nav>
        <div class="pg-pane" data-pane="trabajadores">
            <div class="pg-toolbar"><h2>Trabajadores del caso</h2><div class="pg-actions">
                <asp:LinkButton ID="btnNuevo" runat="server" CssClass="pg-btn" OnClick="btnNuevo_Click">+ Agregar trabajador</asp:LinkButton>
                <asp:Panel ID="pnlRdep" runat="server" Visible="false"><button type="button" class="pg-btn secondary" onclick="document.getElementById('pgRdepModal').hidden=false">↓ Agregar desde RDEP</button></asp:Panel>
            </div></div>
            <div class="pg-table-wrap"><table class="pg-table"><thead><tr><th>Identificación</th><th>Trabajador</th><th>Ingresos proyectados</th><th>Gastos proyectados</th><th>Cargas</th><th>Rebaja proyectada</th><th>Estado</th><th>Acciones</th></tr></thead>
                <tbody><asp:Repeater ID="repTrabajadores" runat="server" OnItemCommand="repTrabajadores_ItemCommand"><ItemTemplate>
                    <tr><td><%#: Eval("Identificacion") %></td><td><%#: Eval("Apellidos") %> <%#: Eval("Nombres") %></td>
                        <td><%# FormatoImporte(Eval("TotalIngresos")) %></td><td><%# FormatoImporte(Eval("TotalGastos")) %></td>
                        <td><%# Eval("NumeroCargas") ?? "—" %></td><td><%# FormatoImporte(Eval("RebajaProyectada")) %></td>
                        <td><%# Eval("ParametroId") == null ? "Borrador" : "Calculado" %></td><td>
                            <asp:LinkButton runat="server" CssClass="pg-link" CommandName="Editar" CommandArgument='<%# Eval("Id") %>'>Editar</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="pg-link" CommandName="Formulario" CommandArgument='<%# Eval("Id") %>'>Ver formulario</asp:LinkButton>
                            <asp:LinkButton ID="btnEliminarTrabajador" runat="server" CssClass="pg-link delete" CommandName="Eliminar" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" OnClientClick="return confirm('Eliminar este trabajador solo de esta Proyeccion de Gastos?');">Eliminar</asp:LinkButton>
                        </td></tr></ItemTemplate></asp:Repeater></tbody></table></div>
            <asp:Literal ID="litVacio" runat="server" /><p class="pg-note">En borrador, los totales y la rebaja visibles son una vista previa; Calcular y guardar confirma el resultado.</p>
            <asp:Panel ID="pnlRdepModal" runat="server" Visible="false">
                <div id="pgRdepModal" class="pg-modal" hidden="hidden"><div class="pg-dialog">
                    <div class="pg-dialog-head">TRABAJADORES DISPONIBLES DESDE RDEP</div>
                    <div class="pg-dialog-body"><label><input type="checkbox" onchange="pgSeleccionarTodos(this)" /> Seleccionar todos los disponibles sin origen duplicado</label>
                        <p class="pg-note">Se copian ingresos y seis gastos equivalentes como borrador. Para importados anteriores, "Completar importes" llena solo campos vacíos. Revise los valores antes de calcular. Si un trabajador aparece en varios casos RDEP, elija un solo origen.</p>
                        <div class="pg-table-wrap"><table class="pg-table"><thead><tr><th>Seleccionar</th><th>Identificación</th><th>Trabajador</th><th>Origen</th><th>Cargas disponibles</th><th>Estado</th></tr></thead><tbody><asp:Literal ID="litRdepCandidatos" runat="server" /></tbody></table></div></div>
                    <div class="pg-dialog-foot"><button type="button" class="pg-btn secondary" onclick="document.getElementById('pgRdepModal').hidden=true">Cancelar</button>
                        <asp:LinkButton ID="btnImportarRdep" runat="server" CssClass="pg-btn" OnClick="btnImportarRdep_Click" OnClientClick="if (!document.querySelector('#pgRdepModal input[name=pgRdepSel]:checked, #pgRdepModal input[name=pgRdepCargas]:checked')) { alert('Seleccione un trabajador disponible.'); return false; }">Importar / completar seleccionados</asp:LinkButton></div>
                </div></div>
            </asp:Panel>
        </div>
        <div class="pg-pane" data-pane="proyeccion">
            <h2>Ficha de proyección <asp:Literal ID="litFichaNombre" runat="server" /></h2>
            <div class="pg-section"><h3>Trabajador · campos 101–102</h3><div class="pg-grid">
                <div class="pg-field"><label>Tipo de identificación</label><asp:DropDownList ID="ddlTipo" runat="server" CssClass="pg-input"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem Value="C">Cédula</asp:ListItem><asp:ListItem Value="P">Pasaporte</asp:ListItem><asp:ListItem Value="R">RUC</asp:ListItem></asp:DropDownList></div>
                <div class="pg-field"><label>Identificación</label><asp:TextBox ID="txtIdentificacion" runat="server" CssClass="pg-input" MaxLength="30" /></div>
                <div class="pg-field"><label>Apellidos</label><asp:TextBox ID="txtApellidos" runat="server" CssClass="pg-input" MaxLength="120" /></div>
                <div class="pg-field"><label>Nombres</label><asp:TextBox ID="txtNombres" runat="server" CssClass="pg-input" MaxLength="120" /></div>
            </div></div>
            <div class="pg-section"><h3>Empleador y recepción · campos 116–117</h3><div class="pg-grid">
                <div class="pg-field"><label>RUC empleador</label><asp:TextBox ID="txtRuc" runat="server" CssClass="pg-input" MaxLength="13" /></div>
                <div class="pg-field"><label>Nombre empleador</label><asp:TextBox ID="txtEmpleador" runat="server" CssClass="pg-input" MaxLength="250" /></div>
                <div class="pg-field"><label>Ciudad</label><asp:TextBox ID="txtCiudad" runat="server" CssClass="pg-input" MaxLength="120" /></div>
                <div class="pg-field"><label>Fecha de entrega/recepción</label><asp:TextBox ID="txtFecha" runat="server" CssClass="pg-input" TextMode="Date" /></div>
            </div></div>
            <div class="pg-section"><h3>Ingresos proyectados · campos 103–105</h3><div class="pg-grid">
                <div class="pg-field"><label>103 · Con este empleador</label><asp:TextBox ID="txtIngresoEste" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>104 · Con otros empleadores</label><asp:TextBox ID="txtIngresoOtros" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>105 · Total ingresos</label><asp:TextBox ID="txtTotalIngresos" runat="server" CssClass="pg-input" Enabled="false" /></div>
            </div></div>
            <div class="pg-section"><h3>Gastos proyectados · campos 106–112</h3><div class="pg-grid">
                <div class="pg-field"><label>106 · Vivienda</label><asp:TextBox ID="txtVivienda" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>107 · Educación, arte y cultura</label><asp:TextBox ID="txtEducacion" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>108 · Salud</label><asp:TextBox ID="txtSalud" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>109 · Vestimenta</label><asp:TextBox ID="txtVestimenta" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>110 · Alimentación</label><asp:TextBox ID="txtAlimentacion" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>111 · Turismo</label><asp:TextBox ID="txtTurismo" runat="server" CssClass="pg-input" /></div>
                <div class="pg-field"><label>112 · Total gastos</label><asp:TextBox ID="txtTotalGastos" runat="server" CssClass="pg-input" Enabled="false" /></div>
            </div></div>
            <div class="pg-section"><h3>Rebaja · campos 113–115</h3><div class="pg-grid">
                <div class="pg-field"><label>113 · Condición especial</label><asp:DropDownList ID="ddlEspecial" runat="server" CssClass="pg-input"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem Value="SI">Sí</asp:ListItem><asp:ListItem Value="NO">No</asp:ListItem></asp:DropDownList></div>
                <div class="pg-field"><label>114 · Número real de cargas</label><asp:TextBox ID="txtCargas" runat="server" CssClass="pg-input" TextMode="Number" /></div>
                <div class="pg-field"><label>115 · Rebaja proyectada</label><asp:TextBox ID="txtRebaja" runat="server" CssClass="pg-input" Enabled="false" /></div>
            </div><p class="pg-note">Los campos vacíos cuentan como cero. Los totales y la rebaja se muestran mientras completa la ficha; Calcular y guardar confirma el resultado con el motor del servidor. La condición especial incluye discapacidad y enfermedades catastróficas, raras u huérfanas. Tratamiento Galápagos pendiente de definición de criterio de identificación/aplicabilidad.</p></div>
            <div class="pg-actions"><asp:LinkButton ID="btnGuardar" runat="server" CssClass="pg-btn secondary" OnClick="btnGuardar_Click">Guardar borrador</asp:LinkButton>
                <asp:LinkButton ID="btnCalcular" runat="server" CssClass="pg-btn" OnClick="btnCalcular_Click">Calcular y guardar</asp:LinkButton></div>
        </div>
        <div class="pg-pane" data-pane="calculo"><div class="pg-toolbar"><h2>Cálculo de rebaja</h2><asp:LinkButton ID="btnValidar" runat="server" CssClass="pg-btn secondary" OnClick="btnValidar_Click">Validar formularios</asp:LinkButton></div>
            <div class="pg-field" style="max-width:420px;margin-bottom:16px"><label for="<%= ddlTrabajadorCalculo.ClientID %>">Trabajador</label><asp:DropDownList ID="ddlTrabajadorCalculo" runat="server" CssClass="pg-input" AutoPostBack="true" OnSelectedIndexChanged="ddlTrabajadorCalculo_SelectedIndexChanged" /></div>
            <asp:Panel ID="pnlCalculo" runat="server" CssClass="pg-calc" Visible="false">
                <div class="pg-metric"><small>Canasta enero</small><strong><asp:Literal ID="litCanasta" runat="server" /></strong></div>
                <div class="pg-metric"><small>Cargas</small><strong><asp:Literal ID="litCargas" runat="server" /></strong></div>
                <div class="pg-metric"><small>Canastas aplicables</small><strong><asp:Literal ID="litCanastas" runat="server" /></strong></div>
                <div class="pg-metric"><small>Límite de gastos</small><strong><asp:Literal ID="litLimite" runat="server" /></strong></div>
                <div class="pg-metric"><small>Gastos proyectados</small><strong><asp:Literal ID="litGastos" runat="server" /></strong></div>
                <div class="pg-metric"><small>Base utilizada</small><strong><asp:Literal ID="litBase" runat="server" /></strong></div>
                <div class="pg-metric"><small>Porcentaje</small><strong><asp:Literal ID="litPorcentaje" runat="server" /></strong></div>
                <div class="pg-metric total"><small>REBAJA PROYECTADA</small><strong><asp:Literal ID="litResultado" runat="server" /></strong></div>
            </asp:Panel><asp:Literal ID="litCalculoVacio" runat="server" /><p class="pg-note">Los resultados provienen del motor server-side y de los parámetros del ejercicio; cambiar un borrador deja el cálculo pendiente hasta recalcular.</p>
        </div>
        <div class="pg-pane" data-pane="formulario"><div class="pg-toolbar"><h2>Formulario individual</h2><button type="button" class="pg-btn secondary" onclick="window.print()">Imprimir formulario</button></div>
            <div class="pg-field" style="max-width:420px;margin-bottom:16px"><label for="<%= ddlTrabajadorFormulario.ClientID %>">Trabajador</label><asp:DropDownList ID="ddlTrabajadorFormulario" runat="server" CssClass="pg-input" AutoPostBack="true" OnSelectedIndexChanged="ddlTrabajadorFormulario_SelectedIndexChanged" /></div>
            <div id="pgPrintForm" class="pg-print"><asp:Literal ID="litFormulario" runat="server" /></div>
        </div>
    </section>
    <section class="pg-card" style="padding:15px 20px"><div class="pg-toolbar" style="margin:0"><a class="pg-btn secondary" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">← Volver al flujo</a>
        <asp:LinkButton ID="btnFinalizar" runat="server" CssClass="pg-btn" OnClick="btnFinalizar_Click" OnClientClick="return confirm('¿Finalizar esta gestión de Proyección de Gastos Personales?');">Finalizar en Análisis</asp:LinkButton></div></section>
</div>
<script>
 var pgParametros=<%= ParametrosVista() %>;
 function pgCentavos(id){var campo=document.getElementById(id),v=campo.value.trim().replace(/\s/g,'');if(!v)return 0;var coma=v.lastIndexOf(','),punto=v.lastIndexOf('.');if(coma>=0&&punto>=0)v=coma>punto?v.replace(/\./g,'').replace(',','.'):v.replace(/,/g,'');else v=v.replace(',','.');var n=Number(v);return /^\+?(?:\d+|\d*\.\d{1,2})$/.test(v)&&Number.isFinite(n)?Math.round(n*100):NaN;}
 function pgVista(){var ingresos=['<%= txtIngresoEste.ClientID %>','<%= txtIngresoOtros.ClientID %>'].map(pgCentavos),gastos=['<%= txtVivienda.ClientID %>','<%= txtEducacion.ClientID %>','<%= txtSalud.ClientID %>','<%= txtVestimenta.ClientID %>','<%= txtAlimentacion.ClientID %>','<%= txtTurismo.ClientID %>'].map(pgCentavos),totalIngresos=ingresos.reduce(function(a,b){return a+b},0),totalGastos=gastos.reduce(function(a,b){return a+b},0);document.getElementById('<%= txtTotalIngresos.ClientID %>').value=Number.isFinite(totalIngresos)?(totalIngresos/100).toFixed(2):'';document.getElementById('<%= txtTotalGastos.ClientID %>').value=Number.isFinite(totalGastos)?(totalGastos/100).toFixed(2):'';var rebaja=document.getElementById('<%= txtRebaja.ClientID %>'),cargasTexto=document.getElementById('<%= txtCargas.ClientID %>').value.trim(),cargas=cargasTexto===''?0:Number(cargasTexto);if(!pgParametros||!Number.isFinite(totalGastos)||!/^\d*$/.test(cargasTexto)||!Number.isInteger(cargas)){rebaja.value='';return;}var especial=document.getElementById('<%= ddlEspecial.ClientID %>').value==='SI',factor=especial?pgParametros.especial:pgParametros.factores[Math.min(cargas,5)],base=Math.min(totalGastos,Math.round(pgParametros.canasta*100)*factor),porcentaje=Math.round(pgParametros.porcentaje*1000000);rebaja.value=(Math.round(base*porcentaje/1000000)/100).toFixed(2);}
 function pgTab(tab){var root=document.getElementById('pgPage');if(!root)return;var tabs=['trabajadores','proyeccion','calculo','formulario'];if(tabs.indexOf(tab)<0)tab='trabajadores';root.querySelectorAll('[data-tab]').forEach(function(e){e.classList.toggle('active',e.getAttribute('data-tab')===tab)});root.querySelectorAll('[data-pane]').forEach(function(e){e.classList.toggle('active',e.getAttribute('data-pane')===tab)});var field=document.getElementById('<%= hfTab.ClientID %>');if(field)field.value=tab;}
 function pgSeleccionarTodos(master){document.querySelectorAll('#pgRdepModal input[name=pgRdepSel]').forEach(function(c){if(!c.disabled&&c.getAttribute('data-conflict')!=='1')c.checked=master.checked;});}
 function pgRdepSeleccion(c){var row=c.closest('tr'),main=row.querySelector('input[name=pgRdepSel]'),cargas=row.querySelector('input[name=pgRdepCargas]');if(c===cargas&&c.checked)main.checked=true;if(c===main&&!c.checked&&cargas)cargas.checked=false;}
 document.addEventListener('DOMContentLoaded',function(){pgTab(document.getElementById('<%= hfTab.ClientID %>').value);['<%= txtIngresoEste.ClientID %>','<%= txtIngresoOtros.ClientID %>','<%= txtVivienda.ClientID %>','<%= txtEducacion.ClientID %>','<%= txtSalud.ClientID %>','<%= txtVestimenta.ClientID %>','<%= txtAlimentacion.ClientID %>','<%= txtTurismo.ClientID %>','<%= txtCargas.ClientID %>','<%= ddlEspecial.ClientID %>'].forEach(function(id){var campo=document.getElementById(id);campo.addEventListener('input',pgVista);campo.addEventListener('change',pgVista)});pgVista();});
</script>
</asp:Content>
