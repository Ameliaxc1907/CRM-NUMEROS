<%@ Page Title="Contratos y Control de Versiones - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    protected string JsonCatalogosCtr = "{}";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (Session["userName"] == null) return;

        var clientes = new List<string>();
        var responsables = new List<string>();
        var paises = new List<string>();
        var paisesParams = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                const string sql = @"SET NOCOUNT ON;
                    SELECT NombreRazonSocial FROM dbo.LegalClientes WHERE Activo = 1 ORDER BY NombreRazonSocial;
                    SELECT Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre;
                    SELECT Nombre, ISNULL(LeyAplicableDefault,'') AS Ley, ISNULL(JurisdiccionDefault,'') AS Jur,
                           ISNULL(IdiomaDefault,'') AS Idi, ISNULL(MonedaDefault,'') AS Mon,
                           ISNULL(ImpuestosDefault,'') AS Imp, ISNULL(RequisitosFirmaDefault,'') AS Req
                    FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY Nombre;";
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.CommandTimeout = 10;
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read()) clientes.Add(Convert.ToString(r[0]));
                        r.NextResult();
                        while (r.Read()) responsables.Add(Convert.ToString(r[0]));
                        r.NextResult();
                        while (r.Read())
                        {
                            string nombre = r.GetString(0);
                            paises.Add(nombre);
                            paisesParams[nombre] = new
                            {
                                ley = r.GetString(1), jur = r.GetString(2), idi = r.GetString(3),
                                mon = r.GetString(4), imp = r.GetString(5), req = r.GetString(6)
                            };
                        }
                    }
                }
            }
        }
        catch (SqlException ex)
        {
            System.Diagnostics.Trace.TraceWarning("Catalogos de contratos no disponibles. Error SQL {0}.", ex.Number);
        }
        JsonCatalogosCtr = new JavaScriptSerializer().Serialize(new { clientes = clientes, responsables = responsables, paises = paises, paisesParams = paisesParams });
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <style>
        .ctr-wrap { width: 100%; background: #F8FAFC; padding: 18px 22px 28px; box-sizing: border-box; font-family: 'Segoe UI', system-ui, sans-serif; color: #0F172A; }
        .ctr-header { display: flex; justify-content: space-between; align-items: center; gap: 14px; flex-wrap: wrap; margin-bottom: 16px; }
        .ctr-header h1 { margin: 0; font-size: 1.55rem; font-weight: 800; color: #0F315F; letter-spacing: -.02em; }
        .ctr-header p { margin: 3px 0 0; font-size: 12.5px; color: #64748B; }
        .ctr-btn-hero { display: inline-flex; align-items: center; gap: 6px; padding: 7px 16px; border-radius: 9999px; background-color: #084298; background-image: none; color: #fff; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; border: 1px solid #084298; box-shadow: none; transition: background-color .15s ease; }
        .ctr-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .ctr-btn-sec { display: inline-flex; align-items: center; gap: 6px; padding: 7px 14px; border-radius: 9999px; background: #fff; border: 1px solid #CBD5E1; color: #1E293B; font-size: 12px; font-weight: 700; cursor: pointer; user-select: none; text-decoration: none; }
        .ctr-btn-sec:hover { border-color: #0A54A9; color: #0A54A9; background: #EFF6FF; }

        .ctr-kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 16px; }
        .ctr-kpi { background: #fff; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 14px 18px; display: flex; justify-content: space-between; align-items: flex-start; cursor: pointer; transition: all .16s ease; user-select: none; }
        .ctr-kpi:hover { transform: translateY(-1px); box-shadow: 0 6px 18px rgba(15,49,95,.08); }
        .ctr-kpi.active { background: #0A3D82 !important; border-color: #0A3D82 !important; color: #fff; box-shadow: 0 8px 22px rgba(10,61,130,.24); }
        .ctr-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .ctr-kpi.active .ctr-kpi-lbl { color: #BAE6FD; }
        .ctr-kpi-num { font-size: 28px; font-weight: 800; margin-top: 4px; line-height: 1.1; }
        .ctr-kpi.active .ctr-kpi-num { color: #FFFFFF !important; }
        .ctr-kpi-sub { font-size: 11px; color: #64748B; margin-top: 3px; }
        .ctr-kpi.active .ctr-kpi-sub { color: #E0F2FE; }
        .ctr-kpi-ic { width: 32px; height: 32px; border-radius: 9999px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }
        .ctr-kpi.active .ctr-kpi-ic { background: rgba(255,255,255,.15) !important; color: #FFFFFF !important; }
        .ctr-kpi--hero .ctr-kpi-sub { color: #E0F2FE; }

        .ctr-layout { display: grid; grid-template-columns: 340px 1fr; gap: 16px; align-items: start; }
        @media (max-width: 1020px) { .ctr-layout { grid-template-columns: 1fr; } .ctr-kpis { grid-template-columns: repeat(2, 1fr); } }
        .ctr-card { background: #fff; border: 1.5px solid rgba(15,49,95,.12); border-radius: 16px; box-shadow: 0 8px 24px rgba(15,49,95,.05); overflow: hidden; margin-bottom: 16px; }
        .ctr-card-head { padding: 14px 18px; border-bottom: 1px solid #F1F5F9; display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap; }
        .ctr-card-head h2 { margin: 0; font-size: 14.5px; font-weight: 800; color: #0F315F; }

        .ctr-list-item { padding: 13px 16px; border-bottom: 1px solid #F1F5F9; cursor: pointer; border-left: 3.5px solid transparent; transition: background .12s; }
        .ctr-list-item:hover { background: #F8FAFC; }
        .ctr-list-item.active { background: #EFF6FF; border-left-color: #0A54A9; }
        .ctr-pill { display: inline-block; padding: 2px 9px; border-radius: 9999px; font-size: 10.5px; font-weight: 800; }
        .ctr-pill--blue { background: #DBEAFE; color: #0A54A9; }
        .ctr-pill--amber { background: #FEF3C7; color: #B45309; }
        .ctr-pill--green { background: #DCFCE7; color: #047857; }
        .ctr-pill--rose { background: #FFE4E6; color: #BE123C; }

        .ctr-stepper { display: grid; grid-template-columns: repeat(9, 1fr); gap: 6px; padding: 14px 18px; background: #F8FAFC; border-bottom: 1px solid #E2E8F0; overflow-x: auto; }
        .ctr-step { padding: 8px 6px; border-radius: 10px; border: 1px solid #E2E8F0; background: #fff; text-align: center; font-size: 11px; font-weight: 700; color: #64748B; cursor: pointer; }
        .ctr-step.done { background: #ECFDF5; border-color: #A7F3D0; color: #047857; }
        .ctr-step.current { background: #0F315F; border-color: #0F315F; color: #fff; box-shadow: 0 4px 10px rgba(15,49,95,.2); }

        .ctr-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .ctr-table th { text-align: left; padding: 11px 16px; font-size: 10.5px; text-transform: uppercase; letter-spacing: .05em; color: #64748B; background: #F8FAFC; border-bottom: 1px solid #E2E8F0; }
        .ctr-table td { padding: 12px 16px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }

        .ctr-drw-bg { position: fixed; inset: 0; background: rgba(15,23,42,.5); -webkit-backdrop-filter: blur(2px); backdrop-filter: blur(2px); z-index: 99999; opacity: 0; pointer-events: none; transition: opacity .22s ease; }
        .ctr-drw-bg.open { opacity: 1; pointer-events: auto; }
        .ctr-drw { position: absolute; top: 0; right: 0; height: 100%; width: 520px; max-width: 100%; background: #fff; box-shadow: -12px 0 40px rgba(15,23,42,.26); transform: translateX(100%); transition: transform .25s ease; display: flex; flex-direction: column; }
        .ctr-drw-bg.open .ctr-drw { transform: translateX(0); }
        .ctr-drw-head { padding: 18px 22px; border-bottom: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; }
        .ctr-drw--wide { width: 720px; }
        .ctr-drw-head--hero { background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); color: #fff; border-bottom: none; }
        .ctr-drw-head--hero h3 { color: #FFFFFF !important; }
        .cmp-sel-box { background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 12px; padding: 14px; display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
        .cmp-block { border: 1px solid #E2E8F0; border-radius: 12px; padding: 12px 14px; margin-bottom: 12px; background: #fff; }
        .cmp-block-hd { font-size: 10.5px; font-weight: 800; color: #0F315F; letter-spacing: .05em; text-transform: uppercase; margin-bottom: 8px; }
        .cmp-cols { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
        @media (max-width: 640px) { .cmp-cols, .cmp-sel-box { grid-template-columns: 1fr; } }

        .ctr-drw--xl { width: 1020px; }
        .ctr-sig-grid { display: grid; grid-template-columns: 1.15fr 1fr; gap: 16px; align-items: start; }
        @media (max-width: 900px) { .ctr-sig-grid { grid-template-columns: 1fr; } }
        .ctr-sig-viewer { border: 1px solid #CBD5E1; border-radius: 12px; background: #F1F5F9; overflow: hidden; }
        .ctr-sig-vbar { display: flex; justify-content: space-between; align-items: center; gap: 8px; padding: 8px 12px; background: #FFFFFF; border-bottom: 1px solid #E2E8F0; font-size: 12px; flex-wrap: wrap; }
        .ctr-sig-stage { position: relative; margin: 12px auto; background: #FFFFFF; box-shadow: 0 4px 14px rgba(15,23,42,.12); width: 100%; max-width: 480px; overflow: hidden; }
        .ctr-sig-stage canvas { display: block; width: 100%; height: auto; }
        .ctr-sig-layer { position: absolute; inset: 0; }
        .ctr-sig-box { position: absolute; width: 28%; border: 2px dashed #084298; background: rgba(8,66,152,0.10); border-radius: 6px; padding: 5px 6px; text-align: center; cursor: move; user-select: none; box-sizing: border-box; }
        .ctr-sig-box--stamp { border: 1.5px solid #047857; background: rgba(255,255,255,0.95); text-align: left; box-shadow: 0 2px 8px rgba(15,23,42,.15); }
        .ctr-sig-tabs { display: inline-flex; border: 1px solid #CBD5E1; border-radius: 8px; padding: 2px; background: #F8FAFC; gap: 2px; width: 100%; }
        .ctr-sig-tab { flex: 1; text-align: center; padding: 6px 8px; border-radius: 6px; font-size: 11.5px; font-weight: 700; cursor: pointer; color: #475569; }
        .ctr-sig-tab.active { background: #084298; color: #FFFFFF; }
        .ctr-sig-check { display: flex; justify-content: space-between; align-items: center; padding: 8px 10px; border-radius: 8px; border: 1px solid #E2E8F0; background: #F8FAFC; font-size: 12px; margin-bottom: 6px; }
        .cmp-card-old { background: #FEF2F2; border: 1px solid #FECACA; border-radius: 10px; padding: 10px 12px; font-size: 12.5px; color: #7F1D1D; }
        .cmp-card-new { background: #ECFDF5; border: 1px solid #A7F3D0; border-radius: 10px; padding: 10px 12px; font-size: 12.5px; color: #064E3B; }
        .cmp-card-tit { font-size: 11px; font-weight: 800; margin-bottom: 4px; }
        .ctr-drw-body { flex: 1; overflow-y: auto; padding: 18px 22px; display: flex; flex-direction: column; gap: 12px; }
        .ctr-drw-foot { padding: 14px 22px; border-top: 1px solid #E2E8F0; display: flex; justify-content: flex-end; gap: 8px; }
        .ctr-lbl { display: block; font-size: 11.5px; font-weight: 700; color: #334155; margin-bottom: 4px; }
        .ctr-inp { width: 100%; box-sizing: border-box; padding: 8px 11px; border: 1px solid #CBD5E1; border-radius: 9px; font-size: 13px; color: #0F172A; background: #fff; }
        .diff-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
        .diff-line { padding: 6px 8px; border-radius: 6px; font-size: 12px; margin-bottom: 4px; border: 1px solid #E2E8F0; }
        .diff-del { background: #FFF1F2; border-color: #FECDD3; color: #BE123C; }
        .diff-add { background: #ECFDF5; border-color: #A7F3D0; color: #047857; }
        .swal2-container { z-index: 200000 !important; }
        #appGlobalLoader, .app-global-loader { display: none !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="ctr-wrap">
        <div class="ctr-header">
            <div>
                <h1>Contratos y Control de Versiones</h1>
                <p>Flujo real de 9 etapas, custodia actual, versionamiento inmutable, comparador de cambios y firma digital (FirmaEC)</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <span role="button" tabindex="0" class="ctr-btn-sec" onclick="LegalImport.abrir({ modulo: 'CONTRATOS', onSuccess: function(){ location.reload(); } })">Importar</span>
                <span role="button" tabindex="0" class="ctr-btn-hero" onclick="abrirDrawerNuevoContrato(0)">+ Nuevo Contrato</span>
            </div>
        </div>

        <div class="ctr-kpis">
            <div class="ctr-kpi active" data-kf="ALL" onclick="setFiltroKpiCtr('ALL', this)">
                <div><div class="ctr-kpi-lbl">Total Contratos</div><div class="ctr-kpi-num" id="kpiCtrTotal" style="color:#0F172A;">0</div><div class="ctr-kpi-sub">En seguimiento real</div></div>
                <span class="ctr-kpi-ic" style="background:#EFF6FF;color:#0A54A9;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg></span>
            </div>
            <div class="ctr-kpi" data-kf="REV" style="border-color:#FDE68A;" onclick="setFiltroKpiCtr('REV', this)">
                <div><div class="ctr-kpi-lbl">En Revisión / Envío</div><div class="ctr-kpi-num" id="kpiCtrRev" style="color:#B45309;">0</div><div class="ctr-kpi-sub">Con cliente, contraparte o país</div></div>
                <span class="ctr-kpi-ic" style="background:#FFFBEB;color:#D97706;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg></span>
            </div>
            <div class="ctr-kpi" data-kf="APROB" style="border-color:#C7D2FE;" onclick="setFiltroKpiCtr('APROB', this)">
                <div><div class="ctr-kpi-lbl">Por Aprobar / Firmar</div><div class="ctr-kpi-num" id="kpiCtrAprob" style="color:#4F46E5;">0</div><div class="ctr-kpi-sub">Pendientes de firma final</div></div>
                <span class="ctr-kpi-ic" style="background:#EEF2FF;color:#4F46E5;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M12 19l7-7 3 3-7 7-3-3z"/><path d="M18 13l-1.5-7.5L2 2l3.5 14.5L13 18l5-5z"/><path d="M2 2l7.586 7.586"/></svg></span>
            </div>
            <div class="ctr-kpi" data-kf="VIG" style="border-color:#A7F3D0;" onclick="setFiltroKpiCtr('VIG', this)">
                <div><div class="ctr-kpi-lbl">Firmados y Vigentes</div><div class="ctr-kpi-num" id="kpiCtrVig" style="color:#047857;">0</div><div class="ctr-kpi-sub">Protegidos contra cambios</div></div>
                <span class="ctr-kpi-ic" style="background:#ECFDF5;color:#059669;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/><polyline points="9 12 11 14 15 10"/></svg></span>
            </div>
        </div>

        <div id="ctrEstadoCarga" class="ctr-card" role="status" style="padding:16px;">
            <span id="ctrMensajeCarga">Cargando contratos…</span>
            <button id="ctrReintentar" type="button" class="ctr-btn-sec" onclick="cargarContratos()" style="display:none;">Reintentar</button>
        </div>

        <div id="ctrEmptyState" class="ctr-card" style="display:none;padding:48px 24px;text-align:center;">
            <div style="font-size:16px;font-weight:800;color:#0F315F;margin-bottom:6px;">No hay contratos registrados en la firma todavía</div>
            <div style="font-size:13px;color:#64748B;margin-bottom:16px;">Crea el primer contrato desde un modelo institucional o sube su versión inicial v1.0.</div>
            <span role="button" tabindex="0" class="ctr-btn-hero" onclick="abrirDrawerNuevoContrato(0)">+ Nuevo Contrato</span>
        </div>

        <div id="ctrMainLayout" class="ctr-layout" style="display:none;">
            <div class="ctr-card">
                <div class="ctr-card-head">
                    <h2>Contratos (<span id="lblCtrCount">0</span>)</h2>
                    <input type="text" id="txtBuscarCtr" class="ctr-inp" style="padding:5px 10px;font-size:12px;" placeholder="Buscar código, título o país..." oninput="renderListaContratos()" />
                </div>
                <div id="listaContratos" style="max-height:640px;overflow-y:auto;"></div>
            </div>

            <div id="detalleContratoPanel"></div>
        </div>
    </div>

    <div id="ctrDrawerBg" class="ctr-drw-bg" onclick="if(event.target===this)cerrarCtrDrawer()">
        <aside id="ctrDrawerPanel" class="ctr-drw">
            <div id="ctrDrawerHead" class="ctr-drw-head">
                <div>
                    <h3 id="ctrDrawerTit" style="margin:0;font-size:16px;font-weight:800;color:#0F172A;"></h3>
                    <div id="ctrDrawerSub" style="display:none;font-size:12px;color:#E0F2FE;margin-top:3px;"></div>
                </div>
                <span id="ctrDrawerCloseBtn" role="button" tabindex="0" onclick="cerrarCtrDrawer()" style="width:28px;height:28px;border-radius:9999px;border:1px solid #E2E8F0;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;font-weight:700;flex-shrink:0;">&#10005;</span>
            </div>
            <div id="ctrDrawerBody" class="ctr-drw-body"></div>
            <div id="ctrDrawerFoot" class="ctr-drw-foot"></div>
        </aside>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        window.AppGlobalLoader = { show: function () {}, hide: function () {} };
        var CTR_CAT = <%= JsonCatalogosCtr %> || { clientes: [], responsables: [], paises: [] };
        var CTR_LIST = [];
        var CTR_SEL_ID = parseInt((new URLSearchParams(window.location.search || '')).get('id') || '0', 10) || 0;
        var CTR_KPI_FILTRO = 'ALL';

        function setFiltroKpiCtr(kf, el) {
            CTR_KPI_FILTRO = kf || 'ALL';
            var cards = document.querySelectorAll('.ctr-kpi');
            for (var i = 0; i < cards.length; i++) cards[i].classList.remove('active');
            if (el) el.classList.add('active');
            renderListaContratos();
        }

        var ETAPAS = [
            { k: 'ELABORACION', n: '1. Elaboración' },
            { k: 'REVISION_INTERNA', n: '2. Rev. Interna / IA' },
            { k: 'REVISION_PAIS', n: '3. Rev. País' },
            { k: 'APROBACION', n: '4. Aprobación' },
            { k: 'ENVIADO', n: '5. Enviado' },
            { k: 'RESPUESTA', n: '6. Respuesta' },
            { k: 'ACUERDO', n: '7. Acuerdo' },
            { k: 'FIRMA', n: '8. Firma' },
            { k: 'VIGENTE', n: '9. Archivo / Vigente' }
        ];

        var PAIS_PARAMS = {
            'Ecuador': { ley: 'Código Civil / Ley de Compañías (Ecuador)', jur: 'Jueces de Quito / Arbitraje CCQ', idi: 'Español', mon: 'USD ($)', imp: 'IVA 15% · Ret. Fuente según tabla SRI', req: 'FirmaEC o firma física ante Notario' },
            'Perú': { ley: 'Código Civil del Perú', jur: 'CCL Lima / Tribunales de Lima', idi: 'Español', mon: 'PEN (S/) / USD', imp: 'IGV 18% · Ret. No Domiciliados 30%', req: 'Firma digital INDECOPI o legalización notarial + Apostilla' },
            'Colombia': { ley: 'Código de Comercio de Colombia', jur: 'CCB Bogotá / Jueces de Bogotá', idi: 'Español', mon: 'COP ($) / USD', imp: 'IVA 19% · Retefuente servicios exterior', req: 'Firma electrónica Ley 527 o Apostilla' },
            'Costa Rica': { ley: 'Código Civil y Comercio de Costa Rica', jur: 'CICA / Tribunales de San José', idi: 'Español', mon: 'CRC / USD', imp: 'IVA 13% · Remesas al exterior', req: 'Firma Digital BCCR o protocolización + Apostilla' },
            'Chile': { ley: 'Código Civil de Chile', jur: 'CAM Santiago / Tribunales de Santiago', idi: 'Español', mon: 'CLP / UF / USD', imp: 'IVA 19% · Impuesto Adicional', req: 'Firma Electrónica Avanzada (FEA) o Notario' },
            'México': { ley: 'Código Civil Federal (México)', jur: 'CANACO / Tribunales CDMX', idi: 'Español', mon: 'MXN / USD', imp: 'IVA 16% · Retención ISR residentes extranjero', req: 'e.firma / FIEL o ratificación ante Fedatario' }
        };

        function escC(s) { return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }

        async function cargarContratos() {
            var estado = document.getElementById('ctrEstadoCarga');
            var mensaje = document.getElementById('ctrMensajeCarga');
            var reintentar = document.getElementById('ctrReintentar');
            var vacio = document.getElementById('ctrEmptyState');
            var lista = document.getElementById('ctrMainLayout');

            estado.style.display = 'block';
            mensaje.textContent = 'Cargando contratos…';
            reintentar.style.display = 'none';
            vacio.style.display = 'none';

            var abort = new AbortController();
            var limite = setTimeout(function () { abort.abort(); }, 15000);
            try {
                var respuesta = await fetch('<%= ResolveUrl("~/Legal/ContratoOperacion.ashx") %>?accion=listar', {
                    credentials: 'same-origin',
                    cache: 'no-store',
                    signal: abort.signal
                });
                if (respuesta.status === 401 || respuesta.redirected) {
                    mensaje.textContent = 'Tu sesión expiró. Vuelve a ingresar para consultar los contratos.';
                    return;
                }
                if (!respuesta.ok) throw new Error('HTTP ' + respuesta.status);

                var datos = await respuesta.json();
                if (!datos.success || !Array.isArray(datos.items)) throw new Error('Listado no disponible');

                CTR_LIST = datos.items;
                actualizarKpisCtr();
                if (CTR_LIST.length) {
                    if (!CTR_LIST.some(function (contrato) { return contrato.id === CTR_SEL_ID; })) CTR_SEL_ID = CTR_LIST[0].id;
                    renderListaContratos();
                    renderDetalleContrato();
                }
                estado.style.display = 'none';
                vacio.style.display = CTR_LIST.length ? 'none' : 'block';
                lista.style.display = CTR_LIST.length ? 'grid' : 'none';
            } catch (error) {
                mensaje.textContent = error.name === 'AbortError'
                    ? 'El listado tardó demasiado en responder.'
                    : 'No se pudieron cargar los contratos.';
                reintentar.style.display = 'inline-flex';
            } finally {
                clearTimeout(limite);
            }
        }

        function actualizarKpisCtr() {
            var rev = 0, ap = 0, vig = 0;
            for (var i = 0; i < CTR_LIST.length; i++) {
                var e = CTR_LIST[i].etapa;
                if (e === 'VIGENTE') vig++;
                else if (e === 'APROBACION' || e === 'FIRMA' || e === 'ACUERDO') ap++;
                else rev++;
            }
            document.getElementById('kpiCtrTotal').textContent = CTR_LIST.length;
            document.getElementById('kpiCtrRev').textContent = rev;
            document.getElementById('kpiCtrAprob').textContent = ap;
            document.getElementById('kpiCtrVig').textContent = vig;
        }

        function renderListaContratos() {
            var q = (document.getElementById('txtBuscarCtr').value || '').trim().toLowerCase();
            var filt = CTR_LIST.filter(function (c) {
                var e = c.etapa;
                if (CTR_KPI_FILTRO === 'VIG' && e !== 'VIGENTE') return false;
                if (CTR_KPI_FILTRO === 'APROB' && e !== 'APROBACION' && e !== 'FIRMA' && e !== 'ACUERDO') return false;
                if (CTR_KPI_FILTRO === 'REV' && (e === 'VIGENTE' || e === 'APROBACION' || e === 'FIRMA' || e === 'ACUERDO')) return false;
                return !q || (c.codigo + ' ' + c.titulo + ' ' + c.pais + ' ' + c.cliente).toLowerCase().indexOf(q) >= 0;
            });
            document.getElementById('lblCtrCount').textContent = filt.length;
            var h = '';
            for (var i = 0; i < filt.length; i++) {
                var c = filt[i];
                var pillCls = c.etapa === 'VIGENTE' ? 'ctr-pill--green' : (c.etapa === 'ENVIADO' || c.etapa === 'RESPUESTA' ? 'ctr-pill--amber' : 'ctr-pill--blue');
                h += '<div class="ctr-list-item' + (c.id === CTR_SEL_ID ? ' active' : '') + '" onclick="seleccionarContrato(' + c.id + ')">' +
                    '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;">' +
                    '<span class="font-code" style="font-size:11px;font-weight:800;color:#64748B;">' + escC(c.codigo) + '</span>' +
                    '<span class="ctr-pill ' + pillCls + '">' + escC(c.etapa.replace(/_/g, ' ')) + '</span></div>' +
                    '<div style="font-weight:800;font-size:13.5px;color:#0F172A;margin-bottom:3px;">' + escC(c.titulo) + '</div>' +
                    '<div style="font-size:11.5px;color:#64748B;">' + escC(c.cliente || 'Sin cliente') + ' · ' + escC(c.pais) + '</div>' +
                    '<div style="font-size:11px;color:#0A54A9;font-weight:700;margin-top:5px;">Con: ' + escC(c.quienLoTiene) + ' (hace ' + c.diasConActual + ' día(s))</div>' +
                    '</div>';
            }
            document.getElementById('listaContratos').innerHTML = h || '<div style="padding:24px;text-align:center;color:#94A3B8;">Sin coincidencias.</div>';
        }

        function seleccionarContrato(id) { CTR_SEL_ID = id; renderListaContratos(); renderDetalleContrato(); }

        function buscarContratoSel() {
            for (var i = 0; i < CTR_LIST.length; i++) if (CTR_LIST[i].id === CTR_SEL_ID) return CTR_LIST[i];
            return CTR_LIST[0] || null;
        }

        function renderDetalleContrato() {
            var c = buscarContratoSel();
            var pan = document.getElementById('detalleContratoPanel');
            if (!c || !pan) return;

            var idxEt = 0;
            for (var i = 0; i < ETAPAS.length; i++) if (ETAPAS[i].k === c.etapa) { idxEt = i; break; }
            var stepHtml = '';
            for (var s = 0; s < ETAPAS.length; s++) {
                var cls = s < idxEt ? ' done' : (s === idxEt ? ' current' : '');
                stepHtml += '<div class="ctr-step' + cls + '" onclick="abrirDrawerAvanzarEtapa(\'' + ETAPAS[s].k + '\')">' + ETAPAS[s].n + '</div>';
            }

            var verRows = '';
            var vs = c.versiones || [];
            var hayFinal = false;
            for (var v = 0; v < vs.length; v++) {
                var vr = vs[v];
                if (vr.esFinalFirmada) hayFinal = true;
                verRows += '<tr>' +
                    '<td><strong class="font-code">' + escC(vr.numero) + '</strong> ' + (vr.esFinalFirmada ? '<span class="ctr-pill ctr-pill--green">FINAL FIRMADA · PROTEGIDA</span>' : '') + '</td>' +
                    '<td>' + escC(vr.archivo) + ' <span style="color:#64748B;">(' + escC(vr.tamano) + ')</span>' + (vr.observaciones ? '<div style="font-size:11px;color:#475569;margin-top:2px;">Obs: ' + escC(vr.observaciones) + '</div>' : '') + '</td>' +
                    '<td>' + (vr.enviadoA ? '<span class="ctr-pill ctr-pill--blue">Enviada a ' + escC(vr.enviadoA) + '</span><div style="font-size:11px;color:#64748B;">' + escC(vr.fechaEnvio) + '</div>' : '<span style="color:#94A3B8;">Sin envío</span>') + '</td>' +
                    '<td>' + escC(vr.subidoPor) + '<div style="font-size:11px;color:#64748B;">' + escC(vr.fechaSubida) + '</div></td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                    '<a class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" href="ContratoOperacion.ashx?accion=descargar&versionId=' + vr.versionId + '" target="_blank">Descargar</a> ' +
                    (/\.pdf$/i.test(vr.archivo || '') ? '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" onclick="abrirDrawerValidarFirma(' + vr.versionId + ',\'' + escC(vr.archivo) + '\')">Validar Firma</span> ' : '') +
                    (!hayFinal ? '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" onclick="recuperarVersion(' + c.id + ',' + vr.versionId + ',\'' + escC(vr.numero) + '\')">Recuperar</span>' : '') +
                    '</td></tr>';
            }

            var intlHtml = c.ambito === 'INTERNACIONAL'
                ? '<div class="ctr-card"><div class="ctr-card-head"><h2>Ficha Internacional (' + escC(c.pais) + ')</h2>' +
                  '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 12px;font-size:11.5px;" onclick="abrirDrawerEditarFicha(' + c.id + ')">Editar Ficha</span></div>' +
                  '<div style="padding:14px 18px;display:grid;grid-template-columns:repeat(auto-fit,minmax(190px,1fr));gap:10px;font-size:12.5px;">' +
                  '<div><span class="ctr-lbl">Grupo que contrata</span>' + escC(c.grupoContrata || '-') + '</div>' +
                  '<div><span class="ctr-lbl">Ley aplicable</span>' + escC(c.leyAplicable || '-') + '</div>' +
                  '<div><span class="ctr-lbl">Jurisdicción / Arbitraje</span>' + escC(c.jurisdiccion || '-') + '</div>' +
                  '<div><span class="ctr-lbl">Idioma / Moneda</span>' + escC((c.idioma || '-') + ' · ' + (c.moneda || '-')) + '</div>' +
                  '<div><span class="ctr-lbl">Impuestos / Retenciones</span>' + escC(c.impuestos || '-') + '</div>' +
                  '<div><span class="ctr-lbl">Requisitos de firma</span>' + escC(c.requisitosFirma || '-') + '</div></div></div>'
                : '';

            var adendas = CTR_LIST.filter(function (x) { return x.contratoPadreId === c.id; });
            var adendasHtml = adendas.length
                ? adendas.map(function (ad) {
                    return '<div style="padding:6px 8px;border:1px solid #E2E8F0;border-radius:8px;margin-bottom:6px;cursor:pointer;font-size:12px;" onclick="seleccionarContrato(' + ad.id + ')">' +
                        '<strong style="color:#0A54A9;">' + escC(ad.codigo) + '</strong> · ' + escC(ad.titulo) + '</div>';
                }).join('')
                : '<div style="font-size:12px;color:#94A3B8;margin-bottom:8px;">Sin adendas vinculadas aún.</div>';

            var cierreHtml = '<div class="ctr-card"><div class="ctr-card-head"><h2>Cierre Contractual, Adendas y Vigencia</h2></div>' +
                '<div style="padding:16px 18px;display:grid;grid-template-columns:repeat(auto-fit,minmax(220px,1fr));gap:14px;">' +
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;">' +
                '<div style="font-size:11px;font-weight:800;color:#0F315F;text-transform:uppercase;margin-bottom:6px;">Aprobaciones Internas</div>' +
                '<div style="font-size:12px;margin-bottom:8px;">' + (c.aprobacionGerencia ? '<span class="ctr-pill ctr-pill--green">' + escC(c.aprobacionGerencia) + '</span>' : '<span style="color:#64748B;">Pendiente Gerencia / Directorio</span>') + '</div>' +
                '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" onclick="abrirDrawerAvanzarEtapa(\'\')">Registrar aprobación</span></div>' +
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;">' +
                '<div style="font-size:11px;font-weight:800;color:#0F315F;text-transform:uppercase;margin-bottom:6px;">Adendas Vinculadas (' + adendas.length + ')</div>' +
                adendasHtml +
                '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" onclick="abrirDrawerNuevoContrato(' + c.id + ')">+ Nueva Adenda</span></div>' +
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;">' +
                '<div style="font-size:11px;font-weight:800;color:#0F315F;text-transform:uppercase;margin-bottom:6px;">FirmaEC, Vigencia y Seguimiento</div>' +
                '<div style="font-size:12px;color:#334155;margin-bottom:4px;">Firma: <strong>' + escC(c.validacionFirma || 'Pendiente') + '</strong></div>' +
                '<div style="font-size:12px;color:#334155;margin-bottom:4px;">Vigencia: <strong>' + escC(c.vigencia || 'Por definir') + '</strong> · Vence: <strong>' + escC(c.fechaVencimiento || 'Por definir') + '</strong>' + (c.fechaRenovacion ? ' · Renueva: <strong>' + escC(c.fechaRenovacion) + '</strong>' : '') + '</div>' +
                (c.responsableSeguimiento ? '<div style="font-size:12px;color:#334155;margin-bottom:4px;">Seguimiento: <strong>' + escC(c.responsableSeguimiento) + '</strong></div>' : '') +
                (c.respaldoFirmaRuta ? '<div style="font-size:12px;color:#334155;margin-bottom:4px;">Respaldo PDF: <a href="' + escC(c.respaldoFirmaRuta) + '" target="_blank" style="color:#0A54A9;font-weight:700;text-decoration:underline;">' + escC(c.respaldoFirmaArchivo || c.respaldoFirmaRuta) + '</a></div>' : '') +
                (c.obligaciones ? '<div style="font-size:11.5px;color:#475569;margin-bottom:8px;">Obligaciones: ' + escC(c.obligaciones) + '</div>' : '<div style="margin-bottom:6px;"></div>') +
                (!hayFinal ? '<span role="button" tabindex="0" class="ctr-btn-sec" style="padding:4px 10px;font-size:11px;" onclick="abrirDrawerFirmar(' + c.id + ')">Registrar Firma / Vigencia</span>' : '<span class="ctr-pill ctr-pill--green">Seguimiento programado</span>') +
                '</div></div></div>';

            pan.innerHTML =
                '<div class="ctr-card">' +
                '<div class="ctr-card-head"><div><span class="font-code" style="font-size:11.5px;color:#64748B;font-weight:800;">' + escC(c.codigo) + '</span>' +
                '<h2 style="font-size:17px;margin-top:2px;">' + escC(c.titulo) + '</h2></div>' +
                '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                (!hayFinal ? '<span role="button" tabindex="0" class="ctr-btn-sec" onclick="abrirDrawerSubirVersion(' + c.id + ')">+ Subir versión</span>' : '<span role="button" tabindex="0" class="ctr-btn-sec" onclick="abrirDrawerNuevoContrato(' + c.id + ')">+ Crear Adenda</span>') +
                (!hayFinal ? '<span role="button" tabindex="0" class="ctr-btn-hero" style="padding:7px 14px;font-size:12px;" onclick="abrirDrawerFirmar(' + c.id + ')">Firmar y Proteger Final</span>' : '') +
                '</div></div>' +
                '<div class="ctr-stepper">' + stepHtml + '</div>' +
                '<div style="padding:14px 18px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;background:#fff;">' +
                '<div style="font-size:12.5px;"><strong>Custodia actual:</strong> <span style="color:#0A54A9;font-weight:700;">' + escC(c.quienLoTiene) + '</span> (hace ' + c.diasConActual + ' día(s)) · ' +
                (c.aprobadoPor ? '<span class="ctr-pill ctr-pill--green">Aprobado por ' + escC(c.aprobadoPor) + '</span>' : '<span class="ctr-pill ctr-pill--amber">Sin aprobación principal</span>') +
                (c.validacionFirma ? ' · <span class="ctr-pill ctr-pill--green">' + escC(c.tipoFirma + ': ' + c.validacionFirma) + '</span>' : '') +
                '</div>' +
                '<span role="button" tabindex="0" class="ctr-btn-sec" onclick="abrirDrawerAvanzarEtapa(\'\')">Cambiar etapa / Enviar</span></div></div>' +
                intlHtml +
                '<div class="ctr-card"><div class="ctr-card-head"><h2>Historial de versiones (' + vs.length + ')</h2>' +
                (vs.length >= 2 ? '<span role="button" tabindex="0" class="ctr-btn-sec" onclick="abrirDrawerComparar(' + c.id + ')">Comparar versiones</span>' : '') +
                '</div><table class="ctr-table"><thead><tr><th>Versión</th><th>Archivo / Observaciones</th><th>Envío</th><th>Autor / Fecha</th><th style="text-align:right;">Acciones</th></tr></thead><tbody>' +
                (verRows || '<tr><td colspan="5" style="text-align:center;color:#94A3B8;padding:24px;">No hay versiones subidas aún. Usa <strong>+ Subir versión</strong>.</td></tr>') +
                '</tbody></table></div>' + cierreHtml;
        }

        function abrirCtrDrawer(titulo, bodyHtml, footHtml, subtituloHero) {
            var pan = document.getElementById('ctrDrawerPanel');
            var hd = document.getElementById('ctrDrawerHead');
            var tit = document.getElementById('ctrDrawerTit');
            var sub = document.getElementById('ctrDrawerSub');
            var clsBtn = document.getElementById('ctrDrawerCloseBtn');
            if (subtituloHero) {
                pan.classList.add('ctr-drw--wide');
                hd.classList.add('ctr-drw-head--hero');
                tit.style.color = '#FFFFFF';
                sub.textContent = subtituloHero;
                sub.style.display = 'block';
                clsBtn.style.background = 'rgba(255,255,255,0.16)';
                clsBtn.style.borderColor = 'rgba(255,255,255,0.35)';
                clsBtn.style.color = '#FFFFFF';
            } else {
                pan.classList.remove('ctr-drw--wide');
                pan.classList.remove('ctr-drw--xl');
                hd.classList.remove('ctr-drw-head--hero');
                tit.style.color = '#0F172A';
                sub.style.display = 'none';
                clsBtn.style.background = '#FFFFFF';
                clsBtn.style.borderColor = '#E2E8F0';
                clsBtn.style.color = '#0F172A';
            }
            tit.textContent = titulo;
            document.getElementById('ctrDrawerBody').innerHTML = bodyHtml;
            document.getElementById('ctrDrawerFoot').innerHTML = footHtml;
            document.getElementById('ctrDrawerBg').classList.add('open');
        }
        function cerrarCtrDrawer() { document.getElementById('ctrDrawerBg').classList.remove('open'); }

        function abrirDrawerNuevoContrato(padreId) {
            var esAdenda = (padreId || 0) > 0;
            var padre = null;
            if (esAdenda) {
                for (var i = 0; i < CTR_LIST.length; i++) {
                    if (CTR_LIST[i].id === padreId) { padre = CTR_LIST[i]; break; }
                }
            }
            var numAdenda = esAdenda ? (CTR_LIST.filter(function (x) { return x.contratoPadreId === padreId; }).length + 1) : 1;

            var cliOpts = '<option value="">-- Seleccionar cliente --</option>' + (CTR_CAT.clientes || []).map(function (x) { return '<option value="' + escC(x) + '">' + escC(x) + '</option>'; }).join('');
            var respOpts = '<option value="">-- Seleccionar responsable --</option>' + (CTR_CAT.responsables || []).map(function (x) { return '<option value="' + escC(x) + '">' + escC(x) + '</option>'; }).join('');
            var paisOpts = (CTR_CAT.paises && CTR_CAT.paises.length ? CTR_CAT.paises : ['Ecuador', 'Perú', 'Colombia', 'Costa Rica', 'Chile', 'México']).map(function (x) { return '<option value="' + escC(x) + '">' + escC(x) + '</option>'; }).join('');

            var bannerHtml = (esAdenda && padre)
                ? '<div style="background:#EFF6FF;border:1px solid #BFDBFE;border-left:4px solid #2563EB;border-radius:10px;padding:10px 12px;font-size:12.5px;color:#1E3A8A;display:flex;align-items:center;gap:8px;">' +
                  '<span style="font-weight:800;">Vinculada a:</span> ' +
                  '<span class="font-code" style="font-weight:700;background:#DBEAFE;padding:2px 6px;border-radius:5px;">' + escC(padre.codigo) + '</span>' +
                  '<span style="font-weight:600;color:#0F172A;">· ' + escC(padre.titulo) + '</span></div>'
                : '';

            var titPlaceholder = esAdenda
                ? 'Ej. Adenda N.° 1 - Modificación de plazo o condiciones'
                : 'Ej. Contrato de Distribución Perú';

            abrirCtrDrawer(esAdenda ? 'Nueva Adenda Vinculada' : 'Nuevo Contrato',
                bannerHtml +
                '<div><label class="ctr-lbl">Título del contrato / adenda *</label><input id="ncTit" class="ctr-inp" maxlength="200" placeholder="' + titPlaceholder + '" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="ctr-lbl">Cliente</label><select id="ncCli" class="ctr-inp">' + cliOpts + '</select></div>' +
                '<div><label class="ctr-lbl">Abogada responsable</label><select id="ncResp" class="ctr-inp">' + respOpts + '</select></div></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="ctr-lbl">Ámbito</label><select id="ncAmb" class="ctr-inp"><option value="LOCAL">Local (Ecuador)</option><option value="INTERNACIONAL">Internacional</option></select></div>' +
                '<div><label class="ctr-lbl">País</label><select id="ncPais" class="ctr-inp" onchange="autocompletarPaisCtr(this.value)">' + paisOpts + '</select></div></div>' +
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px;display:flex;flex-direction:column;gap:8px;">' +
                '<div style="font-size:11px;font-weight:800;color:#0F315F;">FICHA INTERNACIONAL / PARÁMETROS LEGALES</div>' +
                '<div><label class="ctr-lbl">Grupo que contrata</label><input id="ncGrp" class="ctr-inp" maxlength="150" placeholder="Grupo que contrata (ej. Nipponflex)" /></div>' +
                '<div><label class="ctr-lbl">Ley aplicable</label><input id="ncLey" class="ctr-inp" maxlength="150" placeholder="Ley aplicable" /></div>' +
                '<div><label class="ctr-lbl">Jurisdicción / Arbitraje</label><input id="ncJur" class="ctr-inp" maxlength="150" placeholder="Jurisdicción o arbitraje" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                '<div><label class="ctr-lbl">Idioma</label><input id="ncIdi" class="ctr-inp" maxlength="60" placeholder="Idioma" /></div>' +
                '<div><label class="ctr-lbl">Moneda</label><input id="ncMon" class="ctr-inp" maxlength="40" placeholder="Moneda" /></div></div>' +
                '<div><label class="ctr-lbl">Impuestos / Retenciones</label><input id="ncImp" class="ctr-inp" maxlength="150" placeholder="Impuestos / Retenciones" /></div>' +
                '<div><label class="ctr-lbl">Requisitos de firma</label><input id="ncReq" class="ctr-inp" maxlength="200" placeholder="Requisitos de firma (Apostilla / FirmaEC)" /></div></div>' +
                '<div><label class="ctr-lbl">Modelo inicial v1.0 (.docx / .pdf opcional)</label><input type="file" id="ncFile" class="ctr-inp" /></div>',
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cancelar</span>' +
                '<span role="button" class="ctr-btn-hero" onclick="guardarNuevoContrato(' + (padreId || 0) + ')">' + (esAdenda ? 'Crear adenda' : 'Crear contrato') + '</span>');

            function setSelectVal(selId, val) {
                var el = document.getElementById(selId);
                if (!el || !val) return;
                el.value = val;
                if (el.value !== val) {
                    var o = document.createElement('option');
                    o.value = val; o.textContent = val;
                    el.appendChild(o);
                    el.value = val;
                }
            }

            if (esAdenda && padre) {
                document.getElementById('ncTit').value = 'Adenda N.° ' + numAdenda + ' - ' + (padre.titulo || '');
                setSelectVal('ncCli', padre.cliente || '');
                setSelectVal('ncResp', padre.responsable || '');
                setSelectVal('ncPais', padre.pais || '');
                document.getElementById('ncAmb').value = padre.ambito || (padre.pais === 'Ecuador' ? 'LOCAL' : 'INTERNACIONAL');
                document.getElementById('ncGrp').value = padre.grupoContrata || '';
                document.getElementById('ncLey').value = padre.leyAplicable || '';
                document.getElementById('ncJur').value = padre.jurisdiccion || '';
                document.getElementById('ncIdi').value = padre.idioma || '';
                document.getElementById('ncMon').value = padre.moneda || '';
                document.getElementById('ncImp').value = padre.impuestos || '';
                document.getElementById('ncReq').value = padre.requisitosFirma || '';
            } else {
                autocompletarPaisCtr(document.getElementById('ncPais').value);
            }
        }

        function autocompletarPaisCtr(pais) {
            var p = (CTR_CAT.paisesParams && CTR_CAT.paisesParams[pais]) || PAIS_PARAMS[pais] || PAIS_PARAMS['Ecuador'];
            document.getElementById('ncAmb').value = (pais === 'Ecuador') ? 'LOCAL' : 'INTERNACIONAL';
            document.getElementById('ncLey').value = p.ley || '';
            document.getElementById('ncJur').value = p.jur || '';
            document.getElementById('ncIdi').value = p.idi || '';
            document.getElementById('ncMon').value = p.mon || '';
            document.getElementById('ncImp').value = p.imp || '';
            document.getElementById('ncReq').value = p.req || '';
        }

        function abrirDrawerEditarFicha(cid) {
            var c = buscarContratoSel();
            if (!c) return;
            abrirCtrDrawer('Editar Ficha Internacional (' + c.pais + ')',
                '<div><label class="ctr-lbl">Grupo que contrata</label><input id="efGrp" class="ctr-inp" value="' + escC(c.grupoContrata) + '" /></div>' +
                '<div><label class="ctr-lbl">Ley aplicable</label><input id="efLey" class="ctr-inp" value="' + escC(c.leyAplicable) + '" /></div>' +
                '<div><label class="ctr-lbl">Jurisdicción / Arbitraje</label><input id="efJur" class="ctr-inp" value="' + escC(c.jurisdiccion) + '" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;"><div><label class="ctr-lbl">Idioma</label><input id="efIdi" class="ctr-inp" value="' + escC(c.idioma) + '" /></div>' +
                '<div><label class="ctr-lbl">Moneda</label><input id="efMon" class="ctr-inp" value="' + escC(c.moneda) + '" /></div></div>' +
                '<div><label class="ctr-lbl">Impuestos / Retenciones</label><input id="efImp" class="ctr-inp" value="' + escC(c.impuestos) + '" /></div>' +
                '<div><label class="ctr-lbl">Requisitos de firma</label><input id="efReq" class="ctr-inp" value="' + escC(c.requisitosFirma) + '" /></div>',
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cancelar</span>' +
                '<span role="button" class="ctr-btn-hero" onclick="guardarFichaIntl(' + cid + ')">Guardar ficha</span>');
        }

        function guardarFichaIntl(cid) {
            fetch('ContratoOperacion.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: 'editarficha', contratoId: cid,
                    grupoContrata: document.getElementById('efGrp').value,
                    leyAplicable: document.getElementById('efLey').value,
                    jurisdiccion: document.getElementById('efJur').value,
                    idioma: document.getElementById('efIdi').value,
                    moneda: document.getElementById('efMon').value,
                    impuestos: document.getElementById('efImp').value,
                    requisitosFirma: document.getElementById('efReq').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarCtrDrawer(); cargarContratos(); Swal.fire({ icon: 'success', title: 'Ficha actualizada', timer: 1200, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo actualizar.' });
            });
        }

        function cargarScriptOnce(url, checkFn) {
            return new Promise(function (resolve, reject) {
                if (checkFn()) { resolve(); return; }
                var s = document.createElement('script');
                s.src = url;
                s.onload = function () { resolve(); };
                s.onerror = function () { reject(new Error('No se pudo cargar ' + url)); };
                document.head.appendChild(s);
            });
        }

        function extraerTextoArchivoCliente(file) {
            if (!file) return Promise.resolve({ texto: '', metodo: '' });
            var nom = (file.name || '').toLowerCase();
            if (/\.(docx|txt|csv|md)$/i.test(nom)) return Promise.resolve({ texto: '', metodo: '' });

            if (/\.pdf$/i.test(nom)) {
                return cargarScriptOnce('https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/pdf.min.js', function () { return !!window.pdfjsLib; })
                    .then(function () {
                        window.pdfjsLib.GlobalWorkerOptions.workerSrc = 'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/pdf.worker.min.js';
                        return file.arrayBuffer();
                    })
                    .then(function (buf) { return window.pdfjsLib.getDocument({ data: buf }).promise; })
                    .then(function (pdf) {
                        var paginas = [], maxP = Math.min(pdf.numPages, 15);
                        var chain = Promise.resolve();
                        for (var p = 1; p <= maxP; p++) {
                            (function (pn) {
                                chain = chain.then(function () { return pdf.getPage(pn); }).then(function (pg) {
                                    return pg.getTextContent().then(function (tc) {
                                        var tx = tc.items.map(function (it) { return it.str; }).join(' ').trim();
                                        if (tx) paginas.push(tx);
                                    });
                                });
                            })(p);
                        }
                        return chain.then(function () {
                            var full = paginas.join('\n').trim();
                            if (full.length >= 20) return { texto: full, metodo: 'PDF-Texto' };
                            // PDF escaneado sin texto: renderizar primera(s) página(s) y aplicar OCR
                            return cargarScriptOnce('https://cdn.jsdelivr.net/npm/tesseract.js@5/dist/tesseract.min.js', function () { return !!window.Tesseract; })
                                .then(function () {
                                    var ocrTexts = [], ocrChain = Promise.resolve(), maxOcr = Math.min(pdf.numPages, 4);
                                    for (var op = 1; op <= maxOcr; op++) {
                                        (function (opn) {
                                            ocrChain = ocrChain.then(function () { return pdf.getPage(opn); }).then(function (pg) {
                                                var vp = pg.getViewport({ scale: 1.6 });
                                                var cv = document.createElement('canvas');
                                                cv.width = vp.width; cv.height = vp.height;
                                                return pg.render({ canvasContext: cv.getContext('2d'), viewport: vp }).promise.then(function () {
                                                    return window.Tesseract.recognize(cv, 'spa');
                                                }).then(function (r) { if (r && r.data && r.data.text) ocrTexts.push(r.data.text.trim()); });
                                            });
                                        })(op);
                                    }
                                    return ocrChain.then(function () { return { texto: ocrTexts.join('\n').trim(), metodo: 'OCR-Escaneo' }; });
                                });
                        });
                    })
                    .catch(function () { return { texto: '', metodo: '' }; });
            }

            if (/\.(png|jpe?g|bmp|webp)$/i.test(nom)) {
                return cargarScriptOnce('https://cdn.jsdelivr.net/npm/tesseract.js@5/dist/tesseract.min.js', function () { return !!window.Tesseract; })
                    .then(function () { return window.Tesseract.recognize(file, 'spa'); })
                    .then(function (r) { return { texto: (r && r.data && r.data.text) ? r.data.text.trim() : '', metodo: 'OCR-Escaneo' }; })
                    .catch(function () { return { texto: '', metodo: '' }; });
            }
            return Promise.resolve({ texto: '', metodo: '' });
        }

        function guardarNuevoContrato(padreId) {
            var tit = document.getElementById('ncTit').value.trim();
            if (!tit) { Swal.fire({ icon: 'warning', title: 'Título requerido' }); return; }
            var fd = new FormData();
            fd.append('accion', 'crear');
            fd.append('contratoPadreId', padreId || 0);
            fd.append('titulo', tit);
            fd.append('cliente', document.getElementById('ncCli').value);
            fd.append('responsable', document.getElementById('ncResp').value);
            fd.append('ambito', document.getElementById('ncAmb').value);
            fd.append('pais', document.getElementById('ncPais').value);
            fd.append('grupoContrata', document.getElementById('ncGrp').value);
            fd.append('leyAplicable', document.getElementById('ncLey').value);
            fd.append('jurisdiccion', document.getElementById('ncJur').value);
            fd.append('idioma', document.getElementById('ncIdi').value);
            fd.append('moneda', document.getElementById('ncMon').value);
            fd.append('impuestos', document.getElementById('ncImp').value);
            fd.append('requisitosFirma', document.getElementById('ncReq').value);
            var f = document.getElementById('ncFile').files[0];
            if (f) fd.append('archivo', f);
            Swal.fire({ title: 'Analizando documento...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            extraerTextoArchivoCliente(f).then(function (ext) {
                if (ext && ext.texto) fd.append('textoComparar', ext.texto);
                if (ext && ext.metodo) fd.append('metodoExtraccion', ext.metodo);
                return fetch('ContratoOperacion.ashx', { method: 'POST', body: fd });
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { CTR_SEL_ID = res.contratoId; cerrarCtrDrawer(); cargarContratos(); Swal.fire({ icon: 'success', title: 'Contrato registrado', timer: 1300, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo crear.' });
            });
        }

        function abrirDrawerSubirVersion(cid) {
            abrirCtrDrawer('Subir Nueva Versión (Inmutable)',
                '<div><label class="ctr-lbl">Archivo (.docx / .pdf) *</label><input type="file" id="nvFile" class="ctr-inp" /></div>' +
                '<div><label class="ctr-lbl">Revisado por (Interna / IA / Profesional país)</label><input id="nvRev" class="ctr-inp" placeholder="Ej. Profesional Perú / Revisión Interna" /></div>' +
                '<div><label class="ctr-lbl">Observaciones / Resumen de cambios</label><textarea id="nvObs" class="ctr-inp" rows="3"></textarea></div>',
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cancelar</span>' +
                '<span role="button" class="ctr-btn-hero" onclick="guardarNuevaVersion(' + cid + ')">Guardar versión</span>');
        }

        function guardarNuevaVersion(cid) {
            var f = document.getElementById('nvFile').files[0];
            if (!f) { Swal.fire({ icon: 'warning', title: 'Selecciona un archivo' }); return; }
            var fd = new FormData();
            fd.append('accion', 'version');
            fd.append('contratoId', cid);
            fd.append('revisadoPor', document.getElementById('nvRev').value);
            fd.append('observaciones', document.getElementById('nvObs').value);
            fd.append('archivo', f);
            Swal.fire({ title: 'Analizando documento...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            extraerTextoArchivoCliente(f).then(function (ext) {
                if (ext && ext.texto) fd.append('textoComparar', ext.texto);
                if (ext && ext.metodo) fd.append('metodoExtraccion', ext.metodo);
                return fetch('ContratoOperacion.ashx', { method: 'POST', body: fd });
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarCtrDrawer(); cargarContratos(); Swal.fire({ icon: 'success', title: 'Nueva versión guardada', timer: 1200, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo subir.' });
            });
        }

        function recuperarVersion(cid, vid, num) {
            Swal.fire({ icon: 'question', title: '¿Recuperar ' + num + '?', text: 'Se creará una nueva versión con el contenido de ' + num + ' sin borrar las posteriores.', showCancelButton: true, confirmButtonText: 'Sí, recuperar', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9' })
                .then(function (r) {
                    if (!r.isConfirmed) return;
                    fetch('ContratoOperacion.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ accion: 'recuperar', contratoId: cid, versionId: vid }) })
                        .then(function (x) { return x.json(); }).then(function (res) {
                            if (res && res.success) { cargarContratos(); Swal.fire({ icon: 'success', title: 'Creada ' + res.numero, timer: 1300, showConfirmButton: false }); }
                            else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo recuperar.' });
                        });
                });
        }

        function abrirDrawerAvanzarEtapa(etapaPre) {
            var c = buscarContratoSel();
            if (!c) return;
            var etOpts = ETAPAS.map(function (e) { return '<option value="' + e.k + '"' + ((etapaPre || c.etapa) === e.k ? ' selected' : '') + '>' + e.n + '</option>'; }).join('');
            var vOpts = (c.versiones || []).map(function (v) { return '<option value="' + v.versionId + '">' + escC(v.numero + ' · ' + v.archivo) + '</option>'; }).join('');
            abrirCtrDrawer('Cambiar Etapa y Custodia',
                '<div><label class="ctr-lbl">Etapa</label><select id="avEtapa" class="ctr-inp">' + etOpts + '</select></div>' +
                '<div><label class="ctr-lbl">¿Quién lo tiene ahora?</label><input id="avQuien" class="ctr-inp" value="' + escC(c.quienLoTiene) + '" placeholder="Ej. Contraparte / Profesional de Perú / Abogada Principal" /></div>' +
                '<div><label class="ctr-lbl">Enviado a (si sale de la firma)</label><input id="avEnv" class="ctr-inp" placeholder="Correo o destinatario" /></div>' +
                (vOpts ? '<div><label class="ctr-lbl">Versión enviada</label><select id="avVer" class="ctr-inp">' + vOpts + '</select></div>' : '') +
                '<label style="display:flex;align-items:center;gap:8px;font-size:12.5px;font-weight:700;"><input type="checkbox" id="avAprob" /> Registrar aprobación de Abogada Principal</label>' +
                '<div><label class="ctr-lbl">Aprobación Gerencia / Directorio (si aplica)</label><input id="avGer" class="ctr-inp" value="' + escC(c.aprobacionGerencia) + '" placeholder="Ej. Acta Gerencia 18/11/2026" /></div>',
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cancelar</span>' +
                '<span role="button" class="ctr-btn-hero" onclick="guardarEtapaCtr(' + c.id + ')">Guardar etapa</span>');
        }

        function guardarEtapaCtr(cid) {
            fetch('ContratoOperacion.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: 'avanzaretapa', contratoId: cid,
                    etapa: document.getElementById('avEtapa').value,
                    quienLoTiene: document.getElementById('avQuien').value,
                    enviadoA: document.getElementById('avEnv').value,
                    versionId: (document.getElementById('avVer') || {}).value || 0,
                    aprobarPrincipal: document.getElementById('avAprob').checked ? '1' : '0',
                    aprobacionGerencia: document.getElementById('avGer').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarCtrDrawer(); cargarContratos(); Swal.fire({ icon: 'success', title: 'Etapa actualizada', timer: 1200, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo actualizar.' });
            });
        }

        var FM_SIG_STATE = { pdfDoc: null, page: 1, numPages: 1, slots: [], preview: false, modo: 'P12', draggingId: null, dragOffX: 0, dragOffY: 0 };

        function abrirDrawerFirmar(cid) {
            var c = buscarContratoSel();
            if (!c || !c.versiones || !c.versiones.length) { Swal.fire({ icon: 'warning', title: 'Sube primero al menos una versión' }); return; }
            var vOpts = c.versiones.map(function (v) { return '<option value="' + v.versionId + '" data-archivo="' + escC(v.archivo) + '">' + escC(v.numero + ' · ' + v.archivo) + '</option>'; }).join('');
            var rOpts = '<option value="">-- Seleccionar responsable --</option>' + (CTR_CAT.responsables || []).map(function (x) {
                return '<option value="' + escC(x) + '"' + (x === c.responsable ? ' selected' : '') + '>' + escC(x) + '</option>';
            }).join('');

            FM_SIG_STATE = { pdfDoc: null, page: 1, numPages: 1, slots: [{ id: 1, page: 1, x: 8, y: 74, label: 'Firma 1' }], preview: false, modo: 'P12', draggingId: null, dragOffX: 0, dragOffY: 0 };

            var bodyHtml =
                '<div class="ctr-sig-grid">' +
                '<div>' +
                '<div class="ctr-sig-viewer">' +
                '<div class="ctr-sig-vbar">' +
                '<div style="display:flex;align-items:center;gap:6px;">' +
                '<span role="button" class="ctr-btn-sec" style="padding:3px 9px;font-size:11px;" onclick="fmCambiarPag(-1)">◀</span>' +
                '<span id="fmPagInd" style="font-weight:700;">Pág. 1 / 1</span>' +
                '<span role="button" class="ctr-btn-sec" style="padding:3px 9px;font-size:11px;" onclick="fmCambiarPag(1)">▶</span>' +
                '</div>' +
                '<div style="display:flex;align-items:center;gap:6px;">' +
                '<span role="button" class="ctr-btn-sec" style="padding:3px 9px;font-size:11px;" onclick="fmDetectarMarcadores()">Detectar [FIRMA]</span>' +
                '<span role="button" class="ctr-btn-hero" style="padding:3px 10px;font-size:11px;" onclick="fmAgregarSlot()">+ Firma (<span id="fmSlotCount">1</span>/3)</span>' +
                '</div></div>' +
                '<div id="fmPdfStage" class="ctr-sig-stage">' +
                '<canvas id="fmPdfCanvas"></canvas>' +
                '<div id="fmSigLayer" class="ctr-sig-layer"></div>' +
                '<div id="fmPdfPlaceholder" style="padding:48px 18px;text-align:center;color:#64748B;font-size:12px;">Cargando vista previa PDF...</div>' +
                '</div>' +
                '<div class="ctr-sig-vbar" style="border-top:1px solid #E2E8F0;border-bottom:none;">' +
                '<label style="display:inline-flex;align-items:center;gap:6px;cursor:pointer;font-weight:700;"><input type="checkbox" id="fmPreviewChk" onchange="fmTogglePreview()" /> Previsualizar estampa</label>' +
                '<span id="fmCoordsHint" style="color:#64748B;font-size:11px;">Arrastra las cajas de firma sobre la hoja</span>' +
                '</div></div>' +
                '<div id="fmSlotBadges" style="display:flex;flex-wrap:wrap;gap:6px;margin-top:8px;"></div>' +
                '</div>' +
                '<div style="display:flex;flex-direction:column;gap:10px;">' +
                '<div><label class="ctr-lbl">Versión Final Definitiva *</label><select id="fmVer" class="ctr-inp" onchange="fmCargarPdfDeVersion()">' + vOpts + '</select></div>' +
                '<div><label class="ctr-lbl">Tipo de firma *</label><select id="fmTipo" class="ctr-inp" onchange="fmCambioTipoFirma()"><option value="ELECTRONICA">Electrónica (FirmaEC / PKI)</option><option value="NOTARIAL">Ante Notario</option><option value="FISICA">Física</option></select></div>' +
                '<div id="fmElecBox" style="border:1px solid #CBD5E1;border-radius:10px;padding:10px;background:#F8FAFC;display:flex;flex-direction:column;gap:8px;">' +
                '<div class="ctr-sig-tabs">' +
                '<div id="fmTabP12" class="ctr-sig-tab active" onclick="fmSetModo(\'P12\')">Firmar aquí (.p12)</div>' +
                '<div id="fmTabExt" class="ctr-sig-tab" onclick="fmSetModo(\'EXTERNO\')">Ya firmado (Validar)</div>' +
                '</div>' +
                '<div id="fmModoP12" style="display:flex;flex-direction:column;gap:8px;">' +
                '<div><label class="ctr-lbl">Certificado Electrónico (.p12 / .pfx) *</label><input type="file" id="fmP12File" accept=".p12,.pfx" class="ctr-inp" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                '<div><label class="ctr-lbl">Contraseña (PIN) *</label><input type="password" id="fmP12Pin" class="ctr-inp" placeholder="PIN FirmaEC" autocomplete="off" /></div>' +
                '<div><label class="ctr-lbl">Ubicación</label><input type="text" id="fmUbicacion" class="ctr-inp" value="Quito, Ecuador" /></div></div>' +
                '<div><label class="ctr-lbl">Razón de firma</label><input type="text" id="fmRazon" class="ctr-inp" value="Aprobación y firma de contrato" /></div>' +
                '<div><label class="ctr-lbl">O subir otro PDF puntual a firmar (opcional)</label><input type="file" id="fmPdfCustom" accept=".pdf,application/pdf" class="ctr-inp" onchange="fmCargarPdfCustom(event)" /></div>' +
                '</div>' +
                '<div id="fmModoExt" style="display:none;flex-direction:column;gap:8px;">' +
                '<div><label class="ctr-lbl">PDF ya firmado electrónicamente (.pdf) *</label><input type="file" id="fmFile" accept=".pdf,application/pdf" class="ctr-inp" onchange="fmCargarPdfCustom(event)" /></div>' +
                '<div style="display:flex;gap:8px;align-items:center;">' +
                '<span role="button" class="ctr-btn-sec" style="padding:5px 10px;font-size:11px;" onclick="fmValidarExternoRapido()">Validar FirmaEC ahora</span>' +
                '<span id="fmExtValBadge" style="font-size:11.5px;color:#64748B;"></span></div>' +
                '<div><label class="ctr-lbl">Detalle / Observación de validación</label><input id="fmVal" class="ctr-inp" placeholder="Se autocompleta al validar el PDF" /></div>' +
                '</div></div>' +
                '<div id="fmValManualBox" style="display:none;"><label class="ctr-lbl">Detalle Notaría / Firma Física *</label><input id="fmValManual" class="ctr-inp" placeholder="Ej. Notaría 12 · Escritura pública" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                '<div><label class="ctr-lbl">Vigencia del contrato *</label><input id="fmVig" class="ctr-inp" placeholder="Ej. 12 meses / Indefinida" /></div>' +
                '<div><label class="ctr-lbl">Responsable seguimiento *</label><select id="fmRespSeg" class="ctr-inp">' + rOpts + '</select></div></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                '<div><label class="ctr-lbl">Fecha vencimiento</label><input type="date" id="fmVenc" class="ctr-inp" /></div>' +
                '<div><label class="ctr-lbl">Fecha renovación</label><input type="date" id="fmRenov" class="ctr-inp" /></div></div>' +
                '<div><label class="ctr-lbl">Obligaciones / Entregables post-firma</label><textarea id="fmOblig" class="ctr-inp" rows="2" placeholder="Ej. Reporte trimestral, póliza de fiel cumplimiento..."></textarea></div>' +
                '</div></div>';

            abrirCtrDrawer('Firmar y Proteger Versión Final', bodyHtml,
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cancelar</span>' +
                '<span role="button" class="ctr-btn-hero" onclick="confirmarFirmaCtr(' + cid + ')">Proteger y Firmar</span>',
                'Posiciona hasta 3 firmas sobre el PDF, previsualiza la estampa y firma con certificado .p12');
            document.getElementById('ctrDrawerPanel').classList.add('ctr-drw--xl');
            fmRenderSlots();
            fmCargarPdfDeVersion();
        }

        function fmSetModo(m) {
            FM_SIG_STATE.modo = m;
            document.getElementById('fmTabP12').classList.toggle('active', m === 'P12');
            document.getElementById('fmTabExt').classList.toggle('active', m === 'EXTERNO');
            document.getElementById('fmModoP12').style.display = m === 'P12' ? 'flex' : 'none';
            document.getElementById('fmModoExt').style.display = m === 'EXTERNO' ? 'flex' : 'none';
        }

        function fmCambioTipoFirma() {
            var tipo = (document.getElementById('fmTipo').value || '').trim();
            document.getElementById('fmElecBox').style.display = tipo === 'ELECTRONICA' ? 'flex' : 'none';
            document.getElementById('fmValManualBox').style.display = tipo !== 'ELECTRONICA' ? 'block' : 'none';
        }

        function fmCargarPdfDeVersion() {
            var sel = document.getElementById('fmVer');
            if (!sel || !sel.value) return;
            var opt = sel.options[sel.selectedIndex];
            var arch = opt ? (opt.getAttribute('data-archivo') || '') : '';
            if (!/\.pdf$/i.test(arch)) {
                FM_SIG_STATE.pdfDoc = null;
                var ph = document.getElementById('fmPdfPlaceholder');
                if (ph) { ph.style.display = 'block'; ph.textContent = 'La versión seleccionada (' + arch + ') no es PDF. Sube un .pdf abajo para previsualizar y firmar.'; }
                var cv = document.getElementById('fmPdfCanvas');
                if (cv) cv.style.display = 'none';
                return;
            }
            fetch('ContratoOperacion.ashx?accion=descargar&versionId=' + sel.value)
                .then(function (r) { if (!r.ok) throw new Error('No se pudo cargar PDF'); return r.arrayBuffer(); })
                .then(function (buf) { return fmRenderPdfBuffer(buf); })
                .catch(function () {
                    var ph = document.getElementById('fmPdfPlaceholder');
                    if (ph) { ph.style.display = 'block'; ph.textContent = 'No se pudo cargar la vista previa del PDF.'; }
                });
        }

        function fmCargarPdfCustom(ev) {
            var f = ev.target.files && ev.target.files[0];
            if (!f) return;
            if (!/\.pdf$/i.test(f.name || '')) { Swal.fire({ icon: 'warning', title: 'Formato inválido', text: 'Selecciona un archivo .pdf.' }); ev.target.value = ''; return; }
            f.arrayBuffer().then(function (buf) { fmRenderPdfBuffer(buf); });
        }

        function fmRenderPdfBuffer(buf) {
            return cargarScriptOnce('https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/pdf.min.js', function () { return !!window.pdfjsLib; })
                .then(function () {
                    window.pdfjsLib.GlobalWorkerOptions.workerSrc = 'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/pdf.worker.min.js';
                    return window.pdfjsLib.getDocument({ data: buf }).promise;
                })
                .then(function (pdf) {
                    FM_SIG_STATE.pdfDoc = pdf;
                    FM_SIG_STATE.numPages = pdf.numPages;
                    FM_SIG_STATE.page = 1;
                    return fmRenderPagina(1);
                });
        }

        function fmRenderPagina(pNum) {
            if (!FM_SIG_STATE.pdfDoc) return Promise.resolve();
            FM_SIG_STATE.page = pNum;
            document.getElementById('fmPagInd').textContent = 'Pág. ' + pNum + ' / ' + FM_SIG_STATE.numPages;
            return FM_SIG_STATE.pdfDoc.getPage(pNum).then(function (pg) {
                var vp = pg.getViewport({ scale: 1.35 });
                var cv = document.getElementById('fmPdfCanvas');
                var ph = document.getElementById('fmPdfPlaceholder');
                if (ph) ph.style.display = 'none';
                cv.style.display = 'block';
                cv.width = vp.width; cv.height = vp.height;
                return pg.render({ canvasContext: cv.getContext('2d'), viewport: vp }).promise;
            }).then(function () { fmRenderSlots(); });
        }

        function fmCambiarPag(delta) {
            if (!FM_SIG_STATE.pdfDoc) return;
            var nxt = FM_SIG_STATE.page + delta;
            if (nxt >= 1 && nxt <= FM_SIG_STATE.numPages) fmRenderPagina(nxt);
        }

        function fmAgregarSlot() {
            if (FM_SIG_STATE.slots.length >= 3) { Swal.fire({ icon: 'info', title: 'Máximo 3 firmas', text: 'Puedes ubicar hasta 3 zonas de firma por documento.' }); return; }
            var usados = FM_SIG_STATE.slots.map(function (s) { return s.id; });
            var id = [1, 2, 3].filter(function (n) { return usados.indexOf(n) === -1; })[0] || (FM_SIG_STATE.slots.length + 1);
            var defX = id === 1 ? 8 : (id === 2 ? 36 : 64);
            FM_SIG_STATE.slots.push({ id: id, page: FM_SIG_STATE.page, x: defX, y: 74, label: 'Firma ' + id });
            fmRenderSlots();
        }

        function fmQuitarSlot(id) {
            FM_SIG_STATE.slots = FM_SIG_STATE.slots.filter(function (s) { return s.id !== id; });
            fmRenderSlots();
        }

        function fmTogglePreview() {
            FM_SIG_STATE.preview = !!document.getElementById('fmPreviewChk').checked;
            fmRenderSlots();
        }

        function fmDetectarMarcadores() {
            if (!FM_SIG_STATE.pdfDoc) { Swal.fire({ icon: 'info', title: 'Carga un PDF primero' }); return; }
            FM_SIG_STATE.pdfDoc.getPage(FM_SIG_STATE.page).then(function (pg) {
                var vp = pg.getViewport({ scale: 1.0 });
                return pg.getTextContent().then(function (tc) {
                    var numberedMap = {};
                    var generic = [];
                    tc.items.forEach(function (it) {
                        var str = (it.str || '').trim();
                        var allMatches = str.match(/\[FIRMA(?:[_\s-]?\d+)?\]/gi);
                        if (allMatches && allMatches.length > 1) return;
                        var mNum = str.match(/\[FIRMA[_\s-]?(\d+)\]/i);
                        var mGen = !mNum && /\[FIRMA\]/i.test(str) && !/Detectar\s+\[FIRMA\]/i.test(str);
                        if (mNum || mGen) {
                            var tx = it.transform[4], ty = it.transform[5];
                            var xPct = Math.max(2, Math.min(70, (tx / vp.width) * 100 - 1));
                            var yPct = Math.max(2, Math.min(84, ((vp.height - ty) / vp.height) * 100 - 1.5));
                            var entry = { num: mNum ? parseInt(mNum[1], 10) : 99, x: xPct, y: yPct };
                            if (mNum) {
                                if (!numberedMap[entry.num] || entry.y > numberedMap[entry.num].y) {
                                    numberedMap[entry.num] = entry;
                                }
                            } else {
                                generic.push(entry);
                            }
                        }
                    });
                    var numbered = Object.keys(numberedMap).map(function (k) { return numberedMap[k]; });
                    var picks = (numbered.length ? numbered : generic).sort(function (a, b) { return a.num - b.num || a.x - b.x; }).slice(0, 3);
                    if (!picks.length) {
                        Swal.fire({ icon: 'info', title: 'Sin marcadores [FIRMA_X]', text: 'No se encontró [FIRMA_1], [FIRMA_2] o [FIRMA_3] en esta página; puedes arrastrar las cajas manualmente.' });
                        return;
                    }
                    FM_SIG_STATE.slots = picks.map(function (p, idx) {
                        return { id: idx + 1, page: FM_SIG_STATE.page, x: p.x, y: p.y, label: 'Firma ' + (p.num < 99 ? p.num : (idx + 1)) };
                    });
                    fmRenderSlots();
                });
            });
        }

        function fmRenderSlots() {
            var layer = document.getElementById('fmSigLayer');
            var badges = document.getElementById('fmSlotBadges');
            var cnt = document.getElementById('fmSlotCount');
            if (!layer || !badges) return;
            layer.innerHTML = ''; badges.innerHTML = '';
            if (cnt) cnt.textContent = FM_SIG_STATE.slots.length;

            FM_SIG_STATE.slots.forEach(function (s) {
                var b = document.createElement('span');
                b.className = 'ctr-pill ctr-pill--blue';
                b.style.cssText = 'display:inline-flex;align-items:center;gap:6px;padding:4px 10px;';
                b.innerHTML = escC(s.label) + ' (Pág.' + s.page + ') <span role="button" style="cursor:pointer;color:#BE123C;font-weight:900;" onclick="fmQuitarSlot(' + s.id + ')">×</span>';
                badges.appendChild(b);

                if (s.page !== FM_SIG_STATE.page) return;
                var box = document.createElement('div');
                box.className = 'ctr-sig-box' + (FM_SIG_STATE.preview ? ' ctr-sig-box--stamp' : '');
                box.style.left = s.x + '%';
                box.style.top = s.y + '%';
                if (FM_SIG_STATE.preview) {
                    var ub = (document.getElementById('fmUbicacion') || {}).value || 'Ecuador';
                    box.innerHTML = '<div style="font-size:10px;font-weight:800;color:#0F315F;line-height:1.2;">FIRMADO ELECTRÓNICAMENTE</div>' +
                        '<div style="font-size:9.5px;color:#334155;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">Certificado .p12 · ' + escC(ub) + '</div>' +
                        '<div style="font-size:9px;color:#047857;font-weight:700;">PAdES / FirmaEC</div>';
                } else {
                    box.innerHTML = '<div style="font-size:11px;font-weight:800;color:#084298;">' + escC(s.label) + '</div><div style="font-size:10px;color:#64748B;">Arrastrar</div>';
                }
                box.onmousedown = function (ev) {
                    ev.preventDefault();
                    FM_SIG_STATE.draggingId = s.id;
                    var r = box.getBoundingClientRect();
                    FM_SIG_STATE.dragOffX = ev.clientX - r.left;
                    FM_SIG_STATE.dragOffY = ev.clientY - r.top;
                };
                layer.appendChild(box);
            });
        }

        window.addEventListener('mousemove', function (ev) {
            if (FM_SIG_STATE.draggingId === null) return;
            var st = document.getElementById('fmPdfStage');
            if (!st) return;
            var pr = st.getBoundingClientRect();
            var xPct = Math.max(1, Math.min(71, ((ev.clientX - pr.left - FM_SIG_STATE.dragOffX) / pr.width) * 100));
            var yPct = Math.max(1, Math.min(85, ((ev.clientY - pr.top - FM_SIG_STATE.dragOffY) / pr.height) * 100));
            for (var i = 0; i < FM_SIG_STATE.slots.length; i++) {
                if (FM_SIG_STATE.slots[i].id === FM_SIG_STATE.draggingId) {
                    FM_SIG_STATE.slots[i].x = xPct;
                    FM_SIG_STATE.slots[i].y = yPct;
                    var hint = document.getElementById('fmCoordsHint');
                    if (hint) hint.textContent = FM_SIG_STATE.slots[i].label + ': X=' + Math.round(xPct) + '% Y=' + Math.round(yPct) + '%';
                    fmRenderSlots();
                    break;
                }
            }
        });
        window.addEventListener('mouseup', function () { FM_SIG_STATE.draggingId = null; });

        function fmValidarExternoRapido() {
            var f = document.getElementById('fmFile').files[0];
            if (!f) { Swal.fire({ icon: 'warning', title: 'Selecciona un archivo .pdf primero' }); return; }
            var fd = new FormData();
            fd.append('accion', 'validarfirma');
            fd.append('archivo', f);
            fetch('ContratoOperacion.ashx', { method: 'POST', body: fd })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo validar.' }); return; }
                    var ok = res.tieneFirmaDigital && res.integridadValida;
                    var badge = document.getElementById('fmExtValBadge');
                    if (badge) {
                        badge.textContent = ok ? ('✓ Válida (' + (res.firmanteNombre || 'Firmante') + ')') : ('✗ ' + (res.motivoInvalidez || 'Sin firma válida'));
                        badge.style.color = ok ? '#047857' : '#BE123C';
                    }
                    if (ok && document.getElementById('fmVal')) {
                        document.getElementById('fmVal').value = 'FirmaEC válida · ' + (res.firmanteNombre || '') + (res.entidadCertificadora ? ' · ' + res.entidadCertificadora : '');
                    }
                });
        }

        function abrirDrawerValidarFirma(versionId, nombreArchivo) {
            abrirCtrDrawer('Verificación de Firma Electrónica',
                '<div style="padding:12px 0;text-align:center;color:#64748B;">Revisando firma del documento...</div>',
                '<span role="button" class="ctr-btn-sec" onclick="cerrarCtrDrawer()">Cerrar</span>');
            var fd = new FormData();
            fd.append('accion', 'validarfirma');
            fd.append('versionId', versionId);
            fetch('ContratoOperacion.ashx', { method: 'POST', body: fd })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) {
                        document.getElementById('ctrDrawerBody').innerHTML = '<div class="ctr-pill ctr-pill--rose">' + escC((res && res.error) || 'No se pudo revisar el documento.') + '</div>';
                        return;
                    }
                    if (!res.tieneFirmaDigital) {
                        document.getElementById('ctrDrawerBody').innerHTML =
                            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px;gap:8px;">' +
                            '<strong style="font-size:13px;">' + escC(nombreArchivo) + '</strong>' +
                            '<span class="ctr-pill ctr-pill--amber">SIN FIRMA</span></div>' +
                            '<div style="padding:14px;border:1px solid #FDE68A;border-radius:10px;background:#FFFBEB;font-size:12.5px;color:#92400E;line-height:1.5;">' +
                            '<strong>Este documento aún no tiene firma electrónica.</strong><br/>' +
                            'Cuando esté listo, usa el botón <strong>Firmar y Proteger Final</strong> para firmarlo con tu certificado.' +
                            '</div>';
                        return;
                    }

                    var ok = res.tieneFirmaDigital && res.integridadValida && res.vigenciaEnFirmaValida;
                    var revTxt = res.estadoRevocacion === 'NO_REVOCADO' ? '✓ Activo (no anulado)'
                        : (res.estadoRevocacion === 'REVOCADO' ? '✗ Certificado anulado' : 'Sin novedad');
                    var revColor = res.estadoRevocacion === 'REVOCADO' ? '#BE123C' : '#047857';

                    var firmasHtml = (res.firmas || []).map(function (f) {
                        return '<div style="padding:10px;border:1px solid #E2E8F0;border-radius:10px;background:#fff;margin-bottom:8px;font-size:12px;">' +
                            '<div style="display:flex;justify-content:space-between;font-weight:800;"><span>' + escC(f.firmanteNombre || 'Firmante #' + f.indice) + '</span>' +
                            '<span class="ctr-pill ' + (f.integridadValida ? 'ctr-pill--green' : 'ctr-pill--rose') + '">' + (f.integridadValida ? 'Válida' : 'Observada') + '</span></div>' +
                            '<div style="color:#64748B;margin-top:3px;">Cédula/ID: ' + escC(f.firmanteIdentificacion || 'N/D') + ' · Emisor: ' + escC(f.entidadCertificadora || 'N/D') + ' · ' + escC(f.fechaFirma || '') + '</div>' +
                            (f.motivo ? '<div style="color:#BE123C;margin-top:3px;">' + escC(f.motivo) + '</div>' : '') + '</div>';
                    }).join('');

                    document.getElementById('ctrDrawerBody').innerHTML =
                        '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px;gap:8px;">' +
                        '<strong style="font-size:13px;">' + escC(nombreArchivo) + '</strong>' +
                        '<span class="ctr-pill ' + (ok ? 'ctr-pill--green' : 'ctr-pill--rose') + '">' + (ok ? 'FIRMA VÁLIDA' : 'CON OBSERVACIONES') + '</span></div>' +
                        '<div class="ctr-sig-check"><span>1. Documento sin alteraciones</span><strong style="color:' + (res.integridadValida ? '#047857' : '#BE123C') + ';">' + (res.integridadValida ? '✓ Intacto' : '✗ Documento modificado') + '</strong></div>' +
                        '<div class="ctr-sig-check"><span>2. Entidad emisora oficial</span><strong style="color:' + (res.cadenaConfianzaValida ? '#047857' : '#B45309') + ';">' + (res.cadenaConfianzaValida ? '✓ Verificada' : '⚠ No confirmada') + '</strong></div>' +
                        '<div class="ctr-sig-check"><span>3. Vigencia al momento de firmar</span><strong style="color:' + (res.vigenciaEnFirmaValida ? '#047857' : '#BE123C') + ';">' + (res.vigenciaEnFirmaValida ? '✓ Vigente' : '✗ Certificado caducado') + '</strong></div>' +
                        '<div class="ctr-sig-check"><span>4. Estado del certificado</span><strong style="color:' + revColor + ';">' + revTxt + '</strong></div>' +
                        (firmasHtml ? '<div style="margin-top:10px;"><label class="ctr-lbl">Personas que firmaron (' + res.cantidadFirmas + ')</label>' + firmasHtml + '</div>' : '');
                });
        }

        function confirmarFirmaCtr(cid) {
            var verId = document.getElementById('fmVer').value;
            var tipo = (document.getElementById('fmTipo').value || '').trim();
            var vig = (document.getElementById('fmVig').value || '').trim();
            var respSeg = (document.getElementById('fmRespSeg').value || '').trim();
            var venc = (document.getElementById('fmVenc').value || '').trim();
            var renov = (document.getElementById('fmRenov').value || '').trim();
            var oblig = (document.getElementById('fmOblig').value || '').trim();

            if (!verId) { Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Selecciona la versión final definitiva.' }); return; }
            if (!tipo) { Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Selecciona el tipo de firma.' }); return; }
            if (!vig) { Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Ingresa la vigencia del contrato (ej. 12 meses o Indefinida).' }); return; }
            if (!respSeg) { Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Selecciona el responsable de seguimiento.' }); return; }

            var esIndef = /indefinida/i.test(vig);
            var hoy = new Date();
            var hoyIso = hoy.getFullYear() + '-' + String(hoy.getMonth() + 1).padStart(2, '0') + '-' + String(hoy.getDate()).padStart(2, '0');
            if (!esIndef && (!venc || venc <= hoyIso)) {
                Swal.fire({ icon: 'warning', title: 'Fecha de vencimiento inválida', text: 'Si la vigencia no es Indefinida, la fecha de vencimiento es obligatoria y debe ser posterior a hoy.' });
                return;
            }
            if (renov && venc && renov > venc) {
                Swal.fire({ icon: 'warning', title: 'Fechas incoherentes', text: 'El preaviso / fecha de renovación debe ser anterior o igual a la fecha de vencimiento.' });
                return;
            }

            var fd = new FormData();
            fd.append('accion', 'firmar');
            fd.append('contratoId', cid);
            fd.append('versionId', verId);
            fd.append('tipoFirma', tipo);
            fd.append('vigencia', vig);
            fd.append('responsableSeguimiento', respSeg);
            fd.append('fechaVencimiento', venc);
            fd.append('fechaRenovacion', renov);
            fd.append('obligaciones', oblig);

            if (tipo === 'ELECTRONICA') {
                fd.append('modoFirma', FM_SIG_STATE.modo);
                if (FM_SIG_STATE.modo === 'P12') {
                    var p12File = (document.getElementById('fmP12File') || {}).files ? document.getElementById('fmP12File').files[0] : null;
                    var p12Pin = (document.getElementById('fmP12Pin') || {}).value || '';
                    if (!p12File || !/\.(p12|pfx)$/i.test(p12File.name || '')) {
                        Swal.fire({ icon: 'warning', title: 'Certificado requerido', text: 'Selecciona un archivo .p12 o .pfx válido.' }); return;
                    }
                    if (!p12Pin) {
                        Swal.fire({ icon: 'warning', title: 'Contraseña requerida', text: 'Ingresa la contraseña (PIN) de tu certificado .p12.' }); return;
                    }
                    fd.append('certificadoP12', p12File);
                    fd.append('p12Pin', p12Pin);
                    fd.append('razonFirma', (document.getElementById('fmRazon') || {}).value || '');
                    fd.append('ubicacionFirma', (document.getElementById('fmUbicacion') || {}).value || '');
                    fd.append('zonasFirma', JSON.stringify(FM_SIG_STATE.slots));
                    var fCustom = (document.getElementById('fmPdfCustom') || {}).files ? document.getElementById('fmPdfCustom').files[0] : null;
                    if (fCustom) fd.append('archivo', fCustom);
                } else {
                    var valExt = (document.getElementById('fmVal').value || '').trim();
                    var fExt = (document.getElementById('fmFile') || {}).files ? document.getElementById('fmFile').files[0] : null;
                    if (!valExt && !fExt) {
                        Swal.fire({ icon: 'warning', title: 'Validación requerida', text: 'Adjunta el .pdf firmado o ingresa la validación.' }); return;
                    }
                    fd.append('validacionFirma', valExt);
                    if (fExt) fd.append('archivo', fExt);
                }
            } else {
                var valMan = (document.getElementById('fmValManual').value || '').trim();
                fd.append('validacionFirma', valMan);
            }

            Swal.fire({ title: 'Firmando y protegiendo...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            fetch('ContratoOperacion.ashx', { method: 'POST', body: fd })
                .then(function (r) { return r.json(); }).then(function (res) {
                    if (res && res.success) {
                        cerrarCtrDrawer(); cargarContratos();
                        Swal.fire({ icon: 'success', title: 'Contrato firmado y protegido', text: res.validacion || 'Versión final sellada correctamente.', timer: 2200, showConfirmButton: false });
                    }
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo firmar.' });
                })
                .catch(function () { Swal.fire({ icon: 'error', title: 'Error de red', text: 'No se pudo conectar con el servidor.' }); });
        }

        function abrirDrawerComparar(cid) {
            var c = buscarContratoSel();
            if (!c || !c.versiones || c.versiones.length < 2) return;
            var opts = c.versiones.map(function (v, idx) { return '<option value="' + idx + '">' + escC(v.numero + ' · ' + v.archivo) + '</option>'; }).join('');
            abrirCtrDrawer('Comparar Versiones del Contrato',
                '<div class="cmp-sel-box">' +
                '<div><label class="ctr-lbl">Versión Base (Anterior)</label><select id="cmpA" class="ctr-inp" style="border-radius:9999px;" onchange="ejecutarDiffCtr()">' + opts + '</select></div>' +
                '<div><label class="ctr-lbl">Versión Comparada (Nueva)</label><select id="cmpB" class="ctr-inp" style="border-radius:9999px;" onchange="ejecutarDiffCtr()">' + opts + '</select></div></div>' +
                '<div id="cmpResultado" style="margin-top:6px;"></div>',
                '<span role="button" class="ctr-btn-hero" style="background:#0F315F;" onclick="cerrarCtrDrawer()">Cerrar comparador</span>',
                'Detecta cambios automáticamente aunque la contraparte no haya usado control de cambios.');
            document.getElementById('cmpA').selectedIndex = 1;
            document.getElementById('cmpB').selectedIndex = 0;
            ejecutarDiffCtr();
        }

        function esImagenArchivo(nombre) { return /\.(png|jpe?g|gif|webp|bmp)$/i.test(nombre || ''); }

        function dividirClausulas(texto) {
            var s = String(texto || '').replace(/\r/g, '');
            s = s.replace(/\s+(?=\bCL[ÁA]USULA\s+)/gi, '\n');
            s = s.replace(/(?<!CL[ÁA]USULA)\s+(?=\b(?:PRIMERA|SEGUNDA|TERCERA|CUARTA|QUINTA|SEXTA|S[ÉE]PTIMA|OCTAVA|NOVENA|D[ÉE]CIMA)(?:\s+BIS)?\s*[\.\-:])/gi, '\n');
            return s.split(/\n+/).map(function (x) { return x.replace(/\s+/g, ' ').trim(); }).filter(function (x) { return x.length > 0; });
        }

        function claveClausula(bloque) {
            var m = String(bloque || '').match(/^(?:CL[ÁA]USULA\s+)?(PRIMERA|SEGUNDA|TERCERA|CUARTA|QUINTA|SEXTA|S[ÉE]PTIMA|OCTAVA|NOVENA|D[ÉE]CIMA)(?:\s+BIS)?/i);
            if (m) return m[0].toUpperCase().replace(/[Á]/g, 'A').replace(/[É]/g, 'E').replace(/\s+/g, ' ').trim();
            return String(bloque || '').toLowerCase().replace(/\s+/g, ' ').trim();
        }

        function alinearClausulas(la, lb) {
            var m = la.length, n = lb.length;
            var ka = la.map(claveClausula), kb = lb.map(claveClausula);
            var dp = [];
            for (var i = 0; i <= m; i++) { dp[i] = new Array(n + 1); for (var j = 0; j <= n; j++) dp[i][j] = 0; }
            for (var i1 = m - 1; i1 >= 0; i1--) {
                for (var j1 = n - 1; j1 >= 0; j1--) {
                    dp[i1][j1] = (ka[i1] === kb[j1]) ? (1 + dp[i1 + 1][j1 + 1]) : Math.max(dp[i1 + 1][j1], dp[i1][j1 + 1]);
                }
            }
            var pares = [], p = 0, q = 0;
            while (p < m && q < n) {
                if (ka[p] === kb[q]) { pares.push({ a: la[p], b: lb[q] }); p++; q++; }
                else if (dp[p + 1][q] >= dp[p][q + 1]) { pares.push({ a: la[p], b: '' }); p++; }
                else { pares.push({ a: '', b: lb[q] }); q++; }
            }
            while (p < m) pares.push({ a: la[p++], b: '' });
            while (q < n) pares.push({ a: '', b: lb[q++] });
            return pares;
        }

        function resaltarDiffPalabras(txtA, txtB) {
            var wa = txtA ? txtA.split(/\s+/) : [], wb = txtB ? txtB.split(/\s+/) : [];
            var m = wa.length, n = wb.length;
            if (m * n > 25000) {
                return {
                    htmlA: txtA ? '<del style="background:#FECACA;font-weight:700;padding:1px 3px;border-radius:4px;">' + escC(txtA) + '</del>' : '',
                    htmlB: txtB ? '<ins style="background:#A7F3D0;font-weight:700;text-decoration:underline;padding:1px 3px;border-radius:4px;">' + escC(txtB) + '</ins>' : ''
                };
            }
            var dp = [];
            for (var i = 0; i <= m; i++) {
                dp[i] = new Array(n + 1);
                for (var j = 0; j <= n; j++) dp[i][j] = 0;
            }
            for (var i1 = m - 1; i1 >= 0; i1--) {
                for (var j1 = n - 1; j1 >= 0; j1--) {
                    dp[i1][j1] = (wa[i1] === wb[j1]) ? (1 + dp[i1 + 1][j1 + 1]) : Math.max(dp[i1 + 1][j1], dp[i1][j1 + 1]);
                }
            }
            var outA = [], outB = [], p = 0, q = 0;
            while (p < m && q < n) {
                if (wa[p] === wb[q]) {
                    var ok = escC(wa[p]);
                    outA.push(ok); outB.push(ok); p++; q++;
                } else if (dp[p + 1][q] >= dp[p][q + 1]) {
                    outA.push('<del style="background:#FECACA;font-weight:700;padding:1px 3px;border-radius:4px;">' + escC(wa[p]) + '</del>');
                    p++;
                } else {
                    outB.push('<ins style="background:#A7F3D0;font-weight:700;text-decoration:underline;padding:1px 3px;border-radius:4px;">' + escC(wb[q]) + '</ins>');
                    q++;
                }
            }
            while (p < m) outA.push('<del style="background:#FECACA;font-weight:700;padding:1px 3px;border-radius:4px;">' + escC(wa[p++]) + '</del>');
            while (q < n) outB.push('<ins style="background:#A7F3D0;font-weight:700;text-decoration:underline;padding:1px 3px;border-radius:4px;">' + escC(wb[q++]) + '</ins>');
            return { htmlA: outA.join(' '), htmlB: outB.join(' ') };
        }

        function ejecutarDiffCtr() {
            var c = buscarContratoSel();
            var va = c.versiones[parseInt(document.getElementById('cmpA').value, 10)];
            var vb = c.versiones[parseInt(document.getElementById('cmpB').value, 10)];
            var resEl = document.getElementById('cmpResultado');
            var la = dividirClausulas(va.textoComparar);
            var lb = dividirClausulas(vb.textoComparar);
            if (!la.length && !lb.length && (esImagenArchivo(va.archivo) || esImagenArchivo(vb.archivo))) {
                resEl.innerHTML = '<div style="background:#FFFBEB;border:1px solid #FDE68A;color:#B45309;border-radius:12px;padding:12px 14px;font-size:12.5px;font-weight:600;">Esta versión se subió antes del motor de lectura. Vuelve a subir la imagen o PDF escaneado para extraer el texto automáticamente.</div>';
                return;
            }
            var max = Math.max(la.length, lb.length);
            if (!max) {
                resEl.innerHTML = '<div style="background:#F8FAFC;border:1px solid #E2E8F0;color:#64748B;border-radius:12px;padding:14px;font-size:12.5px;">No hay texto extraíble en estas versiones. Sube archivos .docx, .txt, .pdf o imágenes escaneadas.</div>';
                return;
            }
            var infoMet = '';
            if (va.metodoExtraccion === 'OCR-Escaneo' || vb.metodoExtraccion === 'OCR-Escaneo') {
                infoMet = '<div style="background:#EFF6FF;border:1px solid #BFDBFE;color:#0A54A9;border-radius:10px;padding:8px 12px;font-size:11.5px;font-weight:700;margin-bottom:10px;">Texto extraído automáticamente de documento escaneado</div>';
            }
            var pares = alinearClausulas(la, lb);
            var out = infoMet, difs = 0;
            for (var i = 0; i < pares.length; i++) {
                var a = pares[i].a, b = pares[i].b;
                if (a.toLowerCase() === b.toLowerCase()) continue;
                difs++;
                var diff = resaltarDiffPalabras(a, b);
                var tituloBloque = !a ? ('Cláusula nueva agregada en ' + escC(vb.numero)) : (!b ? ('Cláusula eliminada de ' + escC(va.numero)) : ('Diferencia detectada · Bloque #' + difs));
                out += '<div class="cmp-block">' +
                    '<div class="cmp-block-hd">' + tituloBloque + '</div>' +
                    '<div class="cmp-cols">' +
                    '<div class="cmp-card-old"><div class="cmp-card-tit" style="color:#9F1239;">' + escC(va.numero) + ' · ' + escC(va.fechaSubida) + '</div><div style="line-height:1.55;">' + (diff.htmlA || '<em style="opacity:.7;">(Cláusula no presente en versión base)</em>') + '</div></div>' +
                    '<div class="cmp-card-new"><div class="cmp-card-tit" style="color:#065F46;">' + escC(vb.numero) + ' · ' + escC(vb.fechaSubida) + '</div><div style="line-height:1.55;">' + (diff.htmlB || '<em style="opacity:.7;">(Cláusula eliminada en versión comparada)</em>') + '</div></div>' +
                    '</div></div>';
            }
            if (!difs) {
                out = '<div style="background:#ECFDF5;border:1px solid #A7F3D0;color:#065F46;border-radius:12px;padding:14px;font-size:13px;font-weight:700;text-align:center;">Sin diferencias textuales entre estas dos versiones</div>';
            }
            resEl.innerHTML = out;
        }

        cargarContratos();
    </script>
</asp:Content>
