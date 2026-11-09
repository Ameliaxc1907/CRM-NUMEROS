<%@ Page Title="Situación por País - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .legal-container {
            padding: 22px 26px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
        }
        .legal-topbar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 18px;
            flex-wrap: wrap;
            gap: 12px;
        }
        .legal-topbar-left h1 {
            font-size: 1.55rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 2px 0;
        }
        .legal-topbar-left p {
            font-size: 0.84rem;
            color: #64748b;
            margin: 0;
        }
        .btn-legal-new {
            background: #2563eb;
            color: #fff;
            border: none;
            border-radius: 8px;
            padding: 8px 16px;
            font-size: 0.83rem;
            font-weight: 600;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
        }
        .btn-legal-new:hover { background: #1d4ed8; }

        /* Tarjetas de situación por país */
        .country-cards-grid {
            display: grid;
            grid-template-columns: repeat(5, 1fr);
            gap: 12px;
            margin-bottom: 18px;
        }
        .country-stat-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 12px 14px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.03);
        }
        .country-stat-card .c-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            font-weight: 700;
            font-size: 0.84rem;
            color: #0f172a;
            margin-bottom: 6px;
        }
        .country-stat-card .c-metrics {
            display: flex;
            gap: 10px;
            font-size: 0.74rem;
            color: #64748b;
        }
        .country-stat-card .c-metrics strong { color: #0f172a; }
        .country-stat-card .c-metrics .alert-txt { color: #dc2626; font-weight: 700; }

        /* Pestañas de países (Idéntico a captura 6) */
        .country-tabs-bar {
            display: flex;
            gap: 8px;
            flex-wrap: wrap;
            margin-bottom: 16px;
        }
        .country-tab {
            border: 1px solid #cbd5e1;
            background: #fff;
            color: #334155;
            font-size: 0.8rem;
            font-weight: 600;
            padding: 6px 14px;
            border-radius: 8px;
            cursor: pointer;
            transition: all 0.15s;
        }
        .country-tab.active {
            background: #2563eb;
            border-color: #2563eb;
            color: #fff;
        }

        .table-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            overflow: hidden;
        }
        .paises-table {
            width: 100%;
            border-collapse: collapse;
        }
        .paises-table th {
            background: #f8fafc;
            font-size: 0.75rem;
            font-weight: 700;
            color: #64748b;
            padding: 12px 16px;
            text-align: left;
            border-bottom: 1px solid #e2e8f0;
        }
        .paises-table td {
            padding: 14px 16px;
            font-size: 0.83rem;
            color: #1e293b;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .paises-table tr:hover td { background: #f8fafc; }

        .dot { width: 8px; height: 8px; border-radius: 50%; display: inline-block; margin-right: 8px; }
        .dot-green { background: #16a34a; }
        .dot-amber { background: #f59e0b; }
        .dot-red { background: #dc2626; }

        .pais-tag {
            display: inline-block;
            padding: 2px 8px;
            border-radius: 6px;
            font-size: 0.73rem;
            font-weight: 700;
            background: #eff6ff;
            color: #1d4ed8;
        }
        .pais-tag.local {
            background: #dcfce7;
            color: #15803d;
        }

        @media (max-width: 1024px) {
            .country-cards-grid { grid-template-columns: repeat(2, 1fr); }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">
    <div class="legal-topbar">
        <div class="legal-topbar-left">
            <h1>Situación por País · Seguimiento Local e Internacional</h1>
            <p>Tablero consolidado de la situación de cada país, avances y profesionales responsables</p>
        </div>
        <div>
            <button type="button" class="btn-legal-new">＋ Nuevo asunto</button>
        </div>
    </div>

    <!-- RESUMEN DE SITUACIÓN POR PAÍS -->
    <div class="country-cards-grid">
        <div class="country-stat-card">
            <div class="c-head"><span>🇪🇨 Ecuador (Local)</span><span>18</span></div>
            <div class="c-metrics"><span>En curso: <strong>14</strong></span><span class="alert-txt">Urgentes: 2</span></div>
        </div>
        <div class="country-stat-card">
            <div class="c-head"><span>🇵🇪 Perú</span><span>8</span></div>
            <div class="c-metrics"><span>En curso: <strong>6</strong></span><span class="alert-txt">Sin novedad: 1</span></div>
        </div>
        <div class="country-stat-card">
            <div class="c-head"><span>🇨🇱 Chile</span><span>6</span></div>
            <div class="c-metrics"><span>En curso: <strong>5</strong></span><span>Al día</span></div>
        </div>
        <div class="country-stat-card">
            <div class="c-head"><span>🇲🇽 México</span><span>6</span></div>
            <div class="c-metrics"><span>En curso: <strong>4</strong></span><span class="alert-txt">Vencidos: 1</span></div>
        </div>
        <div class="country-stat-card">
            <div class="c-head"><span>🌎 Otros (5 países)</span><span>10</span></div>
            <div class="c-metrics"><span>CO · AR · CR · PY · PT</span></div>
        </div>
    </div>

    <!-- PESTAÑAS DE FILTRO POR PAÍS -->
    <div class="country-tabs-bar" id="countryTabs">
        <button type="button" class="country-tab active" data-pais="ALL">Todos los países</button>
        <button type="button" class="country-tab" data-pais="Ecuador">Ecuador (Local)</button>
        <button type="button" class="country-tab" data-pais="Colombia">Colombia</button>
        <button type="button" class="country-tab" data-pais="Perú">Perú</button>
        <button type="button" class="country-tab" data-pais="Argentina">Argentina</button>
        <button type="button" class="country-tab" data-pais="Chile">Chile</button>
        <button type="button" class="country-tab" data-pais="Costa Rica">Costa Rica</button>
        <button type="button" class="country-tab" data-pais="Paraguay">Paraguay</button>
        <button type="button" class="country-tab" data-pais="México">México</button>
        <button type="button" class="country-tab" data-pais="Portugal">Portugal</button>
    </div>

    <!-- TABLA DE SITUACIÓN POR PAÍS (Idéntica a captura 6) -->
    <div class="table-card">
        <table class="paises-table" id="tablaPaises">
            <thead>
                <tr>
                    <th>País</th>
                    <th>Asunto</th>
                    <th>Qué está haciendo</th>
                    <th>Último avance</th>
                    <th>Siguiente paso</th>
                    <th>Responsable</th>
                </tr>
            </thead>
            <tbody>
                <tr data-pais="Perú">
                    <td><span class="pais-tag">Perú</span></td>
                    <td><span class="dot dot-green"></span><strong>Contrato de arrendamiento</strong></td>
                    <td>Revisión del profesional local</td>
                    <td>20/10: envió observaciones a la cláusula de exclusividad</td>
                    <td>Respuesta nuestra antes del 05/11</td>
                    <td>Estudio Torres</td>
                </tr>
                <tr data-pais="Perú">
                    <td><span class="pais-tag">Perú</span></td>
                    <td><span class="dot dot-amber"></span><strong>Renovación de poderes</strong></td>
                    <td>Trámite notarial</td>
                    <td>15/10: escritura en firma</td>
                    <td>Confirmar inscripción</td>
                    <td>Estudio Torres</td>
                </tr>
                <tr data-pais="Perú">
                    <td><span class="pais-tag">Perú</span></td>
                    <td><span class="dot dot-red"></span><strong>Registro de marca</strong></td>
                    <td>Preparación de la solicitud</td>
                    <td style="color:#dc2626;font-weight:700;">Sin novedades desde el 01/10</td>
                    <td>Pedir estado al profesional</td>
                    <td>Estudio Torres</td>
                </tr>
                <tr data-pais="Chile">
                    <td><span class="pais-tag">Chile</span></td>
                    <td><span class="dot dot-amber"></span><strong>Renovación de poderes</strong></td>
                    <td>Inscripción en Conservador</td>
                    <td>25/10: ingresado a registro</td>
                    <td>Retirar copia inscrita el 10/11</td>
                    <td>Estudio Valdés (Chile)</td>
                </tr>
                <tr data-pais="México">
                    <td><span class="pais-tag">México</span></td>
                    <td><span class="dot dot-red"></span><strong>Obligación tributaria anual</strong></td>
                    <td>Preparación declaración anual</td>
                    <td style="color:#dc2626;font-weight:700;">Sin novedades desde el 01/10</td>
                    <td>Solicitar acuse de presentación</td>
                    <td>Despacho Morales (MX)</td>
                </tr>
                <tr data-pais="Colombia">
                    <td><span class="pais-tag">Colombia</span></td>
                    <td><span class="dot dot-green"></span><strong>Revisión de contrato distribución</strong></td>
                    <td>Ajuste de cláusulas cambiarias</td>
                    <td>28/10: versión 2 validada</td>
                    <td>Aprobación de abogada principal</td>
                    <td>Consultores Andinos (CO)</td>
                </tr>
                <tr data-pais="Ecuador">
                    <td><span class="pais-tag local">Ecuador · Local</span></td>
                    <td><span class="dot dot-red"></span><strong>Juicio de alimentos – Mendoza</strong></td>
                    <td>Preparación de audiencia única</td>
                    <td>02/11: pruebas anunciadas</td>
                    <td>Comparecencia a audiencia 06/11</td>
                    <td>Abogada 2 (Firma Local)</td>
                </tr>
                <tr data-pais="Ecuador">
                    <td><span class="pais-tag local">Ecuador · Local</span></td>
                    <td><span class="dot dot-green"></span><strong>Constitución de sociedad – Grupo Andino</strong></td>
                    <td>Trámite Superintendencia de Compañías</td>
                    <td>01/11: reserva de denominación aprobada</td>
                    <td>Otorgamiento de escritura en Notaría</td>
                    <td>Abogada 1 (Firma Local)</td>
                </tr>
            </tbody>
        </table>
    </div>
</div>

<script>
    (function () {
        var tabs = document.querySelectorAll('#countryTabs .country-tab');
        var rows = document.querySelectorAll('#tablaPaises tbody tr');

        for (var i = 0; i < tabs.length; i++) {
            tabs[i].addEventListener('click', function () {
                for (var j = 0; j < tabs.length; j++) tabs[j].classList.remove('active');
                this.classList.add('active');
                var pais = this.getAttribute('data-pais');

                for (var k = 0; k < rows.length; k++) {
                    var r = rows[k];
                    r.style.display = (pais === 'ALL' || r.getAttribute('data-pais') === pais) ? '' : 'none';
                }
            });
        }
    })();
</script>
</asp:Content>
