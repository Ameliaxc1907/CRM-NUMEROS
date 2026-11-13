<%@ Page Title="Clientes - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .legal-container .rfdSelect,
        .legal-container select {
            width: auto !important;
            min-width: 145px;
            display: inline-flex !important;
        }
        .legal-container {
            padding: 20px 24px 32px;
            max-width: 100%;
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
        }
        .btn-legal-new:hover { background: #1d4ed8; }

        .filters-panel {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 14px 18px;
            margin-bottom: 16px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }
        .scope-pills { display: inline-flex; gap: 6px; }
        .scope-pill {
            border: 1px solid #cbd5e1;
            background: #fff;
            color: #334155;
            font-size: 0.8rem;
            font-weight: 600;
            padding: 6px 14px;
            border-radius: 8px;
            cursor: pointer;
        }
        .scope-pill.active {
            background: #2563eb;
            border-color: #2563eb;
            color: #fff;
        }
        .select-filter {
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 6px 12px;
            font-size: 0.8rem;
            color: #334155;
            background: #fff;
            cursor: pointer;
        }
        .search-input {
            flex: 1;
            min-width: 220px;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 6px 12px;
            font-size: 0.8rem;
            color: #0f172a;
        }

        .table-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            overflow: hidden;
        }
        .clientes-table {
            width: 100%;
            border-collapse: collapse;
        }
        .clientes-table th {
            background: #f8fafc;
            font-size: 0.75rem;
            font-weight: 700;
            color: #64748b;
            padding: 11px 14px;
            text-align: left;
            border-bottom: 1px solid #e2e8f0;
        }
        .clientes-table td {
            padding: 12px 14px;
            font-size: 0.82rem;
            color: #1e293b;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .clientes-table tr:hover td { background: #f8fafc; }

        .ambito-chip {
            display: inline-block;
            font-size: 0.72rem;
            font-weight: 700;
            padding: 3px 8px;
            border-radius: 6px;
        }
        .ambito-local { background: #dcfce7; color: #15803d; }
        .ambito-intl { background: #eff6ff; color: #1d4ed8; }

        .country-badge {
            display: inline-block;
            background: #f1f5f9;
            color: #334155;
            border: 1px solid #e2e8f0;
            font-size: 0.72rem;
            font-weight: 600;
            padding: 2px 7px;
            border-radius: 5px;
            margin: 2px 3px 2px 0;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">
    <div class="legal-topbar">
        <div class="legal-topbar-left">
            <h1>Clientes</h1>
            <p>Directorio de clientes con clasificación Local (Ecuador) o Internacional y países asignados</p>
        </div>
        <div>
            <button type="button" class="btn-legal-new">＋ Nuevo cliente</button>
        </div>
    </div>

    <div class="filters-panel">
        <div class="scope-pills" id="clientesScopePills">
            <button type="button" class="scope-pill active" data-scope="ALL">Todos</button>
            <button type="button" class="scope-pill" data-scope="LOCAL">Local (Ecuador)</button>
            <button type="button" class="scope-pill" data-scope="INTL">Internacional</button>
        </div>
        <select id="fltCliPais" class="select-filter">
            <option value="">País: Todos</option>
            <option value="Ecuador">Ecuador</option>
            <option value="Perú">Perú</option>
            <option value="Chile">Chile</option>
            <option value="México">México</option>
            <option value="Colombia">Colombia</option>
            <option value="Argentina">Argentina</option>
            <option value="Costa Rica">Costa Rica</option>
            <option value="Paraguay">Paraguay</option>
            <option value="Portugal">Portugal</option>
        </select>
        <select id="fltCliAbogada" class="select-filter">
            <option value="">Abogada responsable: Todas</option>
            <option value="Abogada 1">Abogada 1</option>
            <option value="Abogada 2">Abogada 2</option>
            <option value="Colaboradores">Colaboradores</option>
        </select>
        <input type="text" id="txtBuscarCliente" class="search-input" placeholder="🔍 Buscar por cliente, RUC/ID o país..." />
    </div>

    <div class="table-card">
        <table class="clientes-table" id="tablaClientes">
            <thead>
                <tr>
                    <th>Cliente</th>
                    <th>Identificación</th>
                    <th>Ámbito</th>
                    <th>País / Países que corresponden</th>
                    <th>Tipos de Asunto</th>
                    <th>Abogada Responsable</th>
                    <th>Asuntos Activos</th>
                </tr>
            </thead>
            <tbody>
                <tr data-scope="INTL" data-pais="Colombia,Perú,Argentina,Chile,Costa Rica,Paraguay,México,Portugal" data-abogada="Abogada 1">
                    <td><strong>Nipponflex (Grupo Internacional)</strong></td>
                    <td>INT-NPX-001</td>
                    <td><span class="ambito-chip ambito-intl">Internacional</span></td>
                    <td>
                        <span class="country-badge">Colombia</span>
                        <span class="country-badge">Perú</span>
                        <span class="country-badge">Argentina</span>
                        <span class="country-badge">Chile</span>
                        <span class="country-badge">Costa Rica</span>
                        <span class="country-badge">Paraguay</span>
                        <span class="country-badge">México</span>
                        <span class="country-badge">Portugal</span>
                    </td>
                    <td>Contratos, Tributario, Notarial, Societario</td>
                    <td>Abogada 1</td>
                    <td><strong>30</strong></td>
                </tr>
                <tr data-scope="LOCAL" data-pais="Ecuador" data-abogada="Abogada 1">
                    <td><strong>Pérez &amp; Asociados S.A.</strong></td>
                    <td>1792345678001</td>
                    <td><span class="ambito-chip ambito-local">Local (Ecuador)</span></td>
                    <td><span class="country-badge">Ecuador</span></td>
                    <td>Judicial, Contratos</td>
                    <td>Abogada 1</td>
                    <td><strong>5</strong></td>
                </tr>
                <tr data-scope="LOCAL" data-pais="Ecuador" data-abogada="Abogada 2">
                    <td><strong>Familia Mendoza</strong></td>
                    <td>1714567890</td>
                    <td><span class="ambito-chip ambito-local">Local (Ecuador)</span></td>
                    <td><span class="country-badge">Ecuador</span></td>
                    <td>Judicial (Alimentos y Civil)</td>
                    <td>Abogada 2</td>
                    <td><strong>2</strong></td>
                </tr>
                <tr data-scope="LOCAL" data-pais="Ecuador" data-abogada="Abogada 1">
                    <td><strong>Grupo Andino S.A.S.</strong></td>
                    <td>1798765432001</td>
                    <td><span class="ambito-chip ambito-local">Local (Ecuador)</span></td>
                    <td><span class="country-badge">Ecuador</span></td>
                    <td>Societario (Supercias), Contratos, SRI</td>
                    <td>Abogada 1</td>
                    <td><strong>7</strong></td>
                </tr>
                <tr data-scope="INTL" data-pais="Colombia,Perú,Ecuador" data-abogada="Abogada 2">
                    <td><strong>Proveedor Global Latam Corp.</strong></td>
                    <td>INT-PGL-019</td>
                    <td><span class="ambito-chip ambito-intl">Internacional</span></td>
                    <td>
                        <span class="country-badge">Colombia</span>
                        <span class="country-badge">Perú</span>
                        <span class="country-badge">Ecuador</span>
                    </td>
                    <td>Contratos, Tributario</td>
                    <td>Abogada 2</td>
                    <td><strong>4</strong></td>
                </tr>
            </tbody>
        </table>
    </div>
</div>

<script>
    (function () {
        var scope = 'ALL';
        var pills = document.querySelectorAll('#clientesScopePills .scope-pill');
        var fltPais = document.getElementById('fltCliPais');
        var fltAbog = document.getElementById('fltCliAbogada');
        var txtBuscar = document.getElementById('txtBuscarCliente');
        var rows = document.querySelectorAll('#tablaClientes tbody tr');

        function filterClientes() {
            var p = fltPais.value;
            var a = fltAbog.value;
            var q = (txtBuscar.value || '').toLowerCase();

            for (var i = 0; i < rows.length; i++) {
                var r = rows[i];
                var okScope = (scope === 'ALL') || (r.getAttribute('data-scope') === scope);
                var okPais = !p || (r.getAttribute('data-pais').indexOf(p) >= 0);
                var okAbog = !a || (r.getAttribute('data-abogada') === a);
                var okSearch = !q || (r.textContent.toLowerCase().indexOf(q) >= 0);

                r.style.display = (okScope && okPais && okAbog && okSearch) ? '' : 'none';
            }
        }

        for (var i = 0; i < pills.length; i++) {
            pills[i].addEventListener('click', function () {
                for (var j = 0; j < pills.length; j++) pills[j].classList.remove('active');
                this.classList.add('active');
                scope = this.getAttribute('data-scope');
                filterClientes();
            });
        }
        fltPais.addEventListener('change', filterClientes);
        fltAbog.addEventListener('change', filterClientes);
        txtBuscar.addEventListener('input', filterClientes);
    })();
</script>
</asp:Content>
