<%@ Page Title="Asuntos - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* ===== CONTENEDOR Y PREVENCIÓN DE TELÈRIK DECORATOR ===== */
        .asuntos-container, .asuntos-container * {
            box-sizing: border-box;
        }

        .asuntos-container {
            padding: 24px 28px 40px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
        }

        /* Forzar anulación de anchos 100% de Telerik RadFormDecorator */
        .asuntos-container .rfdSelect,
        .asuntos-container .rfdSelect_Silk,
        .asuntos-container span.rfdSelect,
        .asuntos-container select.filter-select {
            width: auto !important;
            min-width: 160px !important;
            max-width: 220px !important;
            display: inline-flex !important;
            flex: 0 0 auto !important;
            margin: 0 !important;
        }

        /* ===== TOPBAR CABECERA ===== */
        .asuntos-topbar {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .asuntos-topbar-left h1 {
            font-size: 1.5rem;
            font-weight: 800;
            color: #0b2341;
            margin: 0 0 4px 0;
            letter-spacing: -0.015em;
        }
        .asuntos-topbar-left p {
            font-size: 0.84rem;
            color: #64748b;
            margin: 0;
            font-weight: 400;
        }
        .asuntos-topbar-right {
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .btn-new-asunto {
            background: #2563eb;
            color: #ffffff !important;
            border: 1px solid #2563eb;
            border-radius: 8px;
            padding: 8px 18px;
            font-size: 0.83rem;
            font-weight: 600;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: none;
            transition: background 0.15s;
        }
        .btn-new-asunto:hover {
            background: #1d4ed8;
            text-decoration: none;
        }
        .btn-more-dots {
            width: 36px;
            height: 36px;
            border-radius: 8px;
            border: 1px solid #d1d5db;
            background: #ffffff;
            color: #374151;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 1.15rem;
            cursor: pointer;
            transition: background 0.15s;
        }
        .btn-more-dots:hover {
            background: #f9fafb;
        }

        /* ===== TOOLBAR DE FILTROS (2 FILAS COMPACTAS COMO EN CAPTURA) ===== */
        .asuntos-toolbar {
            display: flex;
            flex-direction: column;
            gap: 12px;
            margin-bottom: 18px;
            width: 100%;
        }
        .asuntos-row-filters {
            display: flex !important;
            flex-direction: row !important;
            align-items: center !important;
            gap: 12px !important;
            width: 100% !important;
            flex-wrap: wrap !important;
        }

        /* Pills de Ámbito */
        .scope-pills-wrap {
            display: inline-flex;
            gap: 6px;
            flex-shrink: 0;
        }
        .pill-item {
            border: 1px solid #cbd5e1;
            background: #ffffff;
            color: #334155;
            font-size: 0.82rem;
            font-weight: 600;
            padding: 7px 16px;
            border-radius: 8px;
            cursor: pointer;
            transition: all 0.15s;
        }
        .pill-item:hover {
            background: #f8fafc;
        }
        .pill-item.active {
            background: #2563eb;
            border-color: #2563eb;
            color: #ffffff;
        }
        .pill-intl-tint {
            background: #eff6ff;
            border-color: #bfdbfe;
            color: #1d4ed8;
        }

        /* Selects de Filtros */
        .filter-select {
            background: #ffffff;
            border: 1px solid #d1d5db;
            border-radius: 8px;
            padding: 7px 14px;
            font-size: 0.82rem;
            color: #374151;
            font-weight: 500;
            outline: none;
            cursor: pointer;
            transition: border-color 0.15s;
        }
        .filter-select:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.1);
        }

        /* Input de Búsqueda con Icono */
        .search-box-wrap {
            flex: 1 1 280px;
            min-width: 260px;
            position: relative;
            display: flex;
            align-items: center;
        }
        .search-input-field {
            width: 100%;
            border: 1px solid #d1d5db;
            border-radius: 8px;
            padding: 7px 38px 7px 14px;
            font-size: 0.82rem;
            color: #1f2937;
            background: #ffffff;
            outline: none;
            transition: border-color 0.15s;
        }
        .search-input-field:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.1);
        }
        .search-icon-inside {
            position: absolute;
            right: 12px;
            width: 16px;
            height: 16px;
            color: #6b7280;
            pointer-events: none;
        }

        /* ===== TARJETA DE LA TABLA (IDÉNTICA A CAPTURA) ===== */
        .asuntos-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            overflow: hidden;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04);
        }
        .asuntos-table {
            width: 100%;
            border-collapse: collapse;
        }
        .asuntos-table th {
            background: #ffffff;
            font-size: 0.77rem;
            font-weight: 700;
            color: #374151;
            padding: 13px 16px;
            text-align: left;
            border-bottom: 1px solid #e5e7eb;
            letter-spacing: 0.01em;
        }
        .asuntos-table td {
            padding: 13px 16px;
            font-size: 0.83rem;
            color: #1e293b;
            border-bottom: 1px solid #f3f4f6;
            vertical-align: middle;
        }
        .asuntos-table tbody tr {
            cursor: pointer;
            transition: background 0.15s;
        }
        .asuntos-table tbody tr:hover td {
            background: #f8fafc;
        }

        /* Dots de Estado */
        .dot-circle {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            display: inline-block;
            margin-right: 8px;
            flex-shrink: 0;
        }
        .dot-green { background: #16a34a; }
        .dot-amber { background: #f59e0b; }
        .dot-brown { background: #78350f; }
        .dot-teal { background: #0d9488; }
        .dot-blue { background: #2563eb; }
        .dot-red { background: #dc2626; }

        /* Badges de Estado */
        .badge-status {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 6px;
            font-size: 0.75rem;
            font-weight: 600;
            white-space: nowrap;
        }
        .badge-status.revision { background: #dbeafe; color: #1e40af; border: 1px solid #bfdbfe; }
        .badge-status.proceso { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .badge-status.pendiente { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }
        .badge-status.audiencia { background: #f3e8ff; color: #7e22ce; border: 1px solid #e9d5ff; }
        .badge-status.tramite { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
        .badge-status.urgente { background: #fee2e2; color: #b91c1c; border: 1px solid #fca5a5; }

        /* Vence */
        .date-overdue {
            color: #dc2626 !important;
            font-weight: 700;
        }

        /* Footer de Tabla */
        .asuntos-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 13px 20px;
            font-size: 0.81rem;
            color: #6b7280;
            background: #ffffff;
            border-top: 1px solid #f3f4f6;
        }
        .pagination-cluster {
            display: inline-flex;
            gap: 4px;
        }
        .pag-btn {
            border: 1px solid #e5e7eb;
            background: #ffffff;
            color: #374151;
            width: 32px;
            height: 32px;
            border-radius: 6px;
            font-size: 0.78rem;
            font-weight: 600;
            display: flex;
            align-items: center;
            justify-content: center;
            cursor: pointer;
            transition: all 0.15s;
        }
        .pag-btn:hover {
            background: #f9fafb;
            border-color: #d1d5db;
        }
        .pag-btn.active {
            background: #2563eb;
            border-color: #2563eb;
            color: #ffffff;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="asuntos-container rfdPreventDecorate">

    <!-- ================= CABECERA DE LA PÁGINA ================= -->
    <div class="asuntos-topbar">
        <div class="asuntos-topbar-left">
            <h1>Asuntos</h1>
            <p>Gestiona todos los asuntos de la firma</p>
        </div>
        <div class="asuntos-topbar-right">
            <button type="button" class="btn-new-asunto" onclick="window.location.href='FichaAsunto.aspx'">
                ＋ Nuevo asunto
            </button>
            <button type="button" class="btn-more-dots" onclick="alert('Opciones generales:\n- Exportar catálogo completo de asuntos a Excel\n- Reasignación masiva de expedientes\n- Informe consolidado de carga procesal')">
                ⋮
            </button>
        </div>
    </div>

    <!-- ================= FILTROS COMPACTOS EN 2 FILAS (COPIA FIEL DE LA CAPTURA) ================= -->
    <div class="asuntos-toolbar">

        <!-- FILA 1: Ámbito (Todos, Local, Internacional) + País + Cliente -->
        <div class="asuntos-row-filters">
            <div class="scope-pills-wrap" id="scopePills">
                <button type="button" class="pill-item active" data-scope="ALL">Todos</button>
                <button type="button" class="pill-item" data-scope="LOCAL">Local (Ecuador)</button>
                <button type="button" class="pill-item pill-intl-tint" data-scope="INTL">Internacional</button>
            </div>

            <select id="fltPais" class="filter-select">
                <option value="">País: Todos</option>
                <option value="Perú">Perú</option>
                <option value="Chile">Chile</option>
                <option value="México">México</option>
                <option value="Ecuador">Ecuador</option>
                <option value="Colombia">Colombia</option>
            </select>

            <select id="fltCliente" class="filter-select">
                <option value="">Cliente: Todos</option>
                <option value="Nipponflex">Nipponflex</option>
                <option value="Mendoza">Mendoza</option>
                <option value="Cliente Local">Cliente Local</option>
                <option value="Grupo Andino">Grupo Andino</option>
                <option value="Proveedor Global">Proveedor Global</option>
                <option value="Pérez & Asociados">Pérez &amp; Asociados</option>
            </select>
        </div>

        <!-- FILA 2: Tipo de asunto + Estado + Buscador en tiempo real -->
        <div class="asuntos-row-filters">
            <select id="fltTipo" class="filter-select">
                <option value="">Tipo de asunto: Todos</option>
                <option value="Contrato">Contrato</option>
                <option value="Notarial">Notarial</option>
                <option value="Tributario">Tributario</option>
                <option value="Judicial">Judicial</option>
                <option value="SRI">SRI</option>
                <option value="Societario">Societario</option>
            </select>

            <select id="fltEstado" class="filter-select">
                <option value="">Estado: Todos</option>
                <option value="En revisión">En revisión</option>
                <option value="En proceso">En proceso</option>
                <option value="Pendiente">Pendiente</option>
                <option value="Audiencia">Audiencia</option>
                <option value="En trámite">En trámite</option>
                <option value="Urgente">Urgente</option>
            </select>

            <div class="search-box-wrap">
                <input type="text" id="txtBuscarAsunto" class="search-input-field" placeholder="Buscar por asunto, cliente o número..." autocomplete="off" />
                <svg class="search-icon-inside" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                    <circle cx="11" cy="11" r="8"></circle>
                    <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                </svg>
            </div>
        </div>

    </div>

    <!-- ================= TARJETA DE TABLA PRINCIPAL (EXACTA A CAPTURA) ================= -->
    <div class="asuntos-card">
        <table class="asuntos-table" id="tablaAsuntos">
            <thead>
                <tr>
                    <th style="width:90px;">#</th>
                    <th>Asunto</th>
                    <th>Cliente</th>
                    <th>País</th>
                    <th>Tipo</th>
                    <th>Estado</th>
                    <th>Responsable</th>
                    <th>Vence</th>
                </tr>
            </thead>
            <tbody>
                <!-- 1. A-001 -->
                <tr data-id="A-001" data-scope="INTL" data-pais="Perú" data-cliente="Nipponflex" data-tipo="Contrato" data-estado="En revisión">
                    <td><span class="dot-circle dot-green"></span><strong>A-001</strong></td>
                    <td>Contrato de arrendamiento</td>
                    <td>Nipponflex</td>
                    <td>Perú</td>
                    <td>Contrato</td>
                    <td><span class="badge-status revision">En revisión</span></td>
                    <td>Abogada 1</td>
                    <td>05/11/2026</td>
                </tr>

                <!-- 2. A-002 -->
                <tr data-id="A-002" data-scope="INTL" data-pais="Chile" data-cliente="Nipponflex" data-tipo="Notarial" data-estado="En proceso">
                    <td><span class="dot-circle dot-green"></span><strong>A-002</strong></td>
                    <td>Renovación de poderes</td>
                    <td>Nipponflex</td>
                    <td>Chile</td>
                    <td>Notarial</td>
                    <td><span class="badge-status proceso">En proceso</span></td>
                    <td>Abogada 2</td>
                    <td>10/11/2026</td>
                </tr>

                <!-- 3. A-003 -->
                <tr data-id="A-003" data-scope="INTL" data-pais="México" data-cliente="Nipponflex" data-tipo="Tributario" data-estado="Pendiente">
                    <td><span class="dot-circle dot-amber"></span><strong>A-003</strong></td>
                    <td>Obligación tributaria anual</td>
                    <td>Nipponflex</td>
                    <td>México</td>
                    <td>Tributario</td>
                    <td><span class="badge-status pendiente">Pendiente</span></td>
                    <td>Abogada 1</td>
                    <td class="date-overdue">01/10/2026</td>
                </tr>

                <!-- 4. A-004 -->
                <tr data-id="A-004" data-scope="LOCAL" data-pais="Ecuador" data-cliente="Mendoza" data-tipo="Judicial" data-estado="Audiencia">
                    <td><span class="dot-circle dot-brown"></span><strong>A-004</strong></td>
                    <td>Juicio de alimentos</td>
                    <td>Mendoza</td>
                    <td>Ecuador</td>
                    <td>Judicial</td>
                    <td><span class="badge-status audiencia">Audiencia</span></td>
                    <td>Abogada 2</td>
                    <td>06/11/2026</td>
                </tr>

                <!-- 5. A-005 -->
                <tr data-id="A-005" data-scope="LOCAL" data-pais="Ecuador" data-cliente="Cliente Local" data-tipo="SRI" data-estado="En trámite">
                    <td><span class="dot-circle dot-teal"></span><strong>A-005</strong></td>
                    <td>Devolución de IVA</td>
                    <td>Cliente Local</td>
                    <td>Ecuador</td>
                    <td>SRI</td>
                    <td><span class="badge-status tramite">En trámite</span></td>
                    <td>Colaborador</td>
                    <td>12/11/2026</td>
                </tr>

                <!-- 6. A-006 -->
                <tr data-id="A-006" data-scope="LOCAL" data-pais="Ecuador" data-cliente="Grupo Andino" data-tipo="Societario" data-estado="En proceso">
                    <td><span class="dot-circle dot-green"></span><strong>A-006</strong></td>
                    <td>Constitución de sociedad</td>
                    <td>Grupo Andino</td>
                    <td>Ecuador</td>
                    <td>Societario</td>
                    <td><span class="badge-status proceso">En proceso</span></td>
                    <td>Abogada 1</td>
                    <td>08/11/2026</td>
                </tr>

                <!-- 7. A-007 -->
                <tr data-id="A-007" data-scope="INTL" data-pais="Colombia" data-cliente="Proveedor Global" data-tipo="Contrato" data-estado="En revisión">
                    <td><span class="dot-circle dot-blue"></span><strong>A-007</strong></td>
                    <td>Revisión de contrato</td>
                    <td>Proveedor Global</td>
                    <td>Colombia</td>
                    <td>Contrato</td>
                    <td><span class="badge-status revision">En revisión</span></td>
                    <td>Abogada 2</td>
                    <td>15/11/2026</td>
                </tr>

                <!-- 8. A-008 -->
                <tr data-id="A-008" data-scope="LOCAL" data-pais="Ecuador" data-cliente="Pérez &amp; Asociados" data-tipo="Judicial" data-estado="Urgente">
                    <td><span class="dot-circle dot-red"></span><strong>A-008</strong></td>
                    <td>Escrito de contestación</td>
                    <td>Pérez &amp; Asociados</td>
                    <td>Ecuador</td>
                    <td>Judicial</td>
                    <td><span class="badge-status urgente">Urgente</span></td>
                    <td>Abogada 1</td>
                    <td class="date-overdue">03/11/2026</td>
                </tr>
            </tbody>
        </table>

        <!-- FOOTER PAGINADOR -->
        <div class="asuntos-footer">
            <span id="lblContadorAsuntos">Mostrando 1 - 8 de 48</span>
            <div class="pagination-cluster">
                <button type="button" class="pag-btn">&lt;</button>
                <button type="button" class="pag-btn active">1</button>
                <button type="button" class="pag-btn">2</button>
                <button type="button" class="pag-btn">3</button>
                <span style="display:flex; align-items:center; padding:0 4px; color:#9ca3af;">...</span>
                <button type="button" class="pag-btn">7</button>
                <button type="button" class="pag-btn">&gt;</button>
            </div>
        </div>
    </div>

</div>

<!-- ================= SCRIPT DE FILTRADO Y ENLACE ================= -->
<script>
    (function () {
        var currentScope = 'ALL';
        var pills = document.querySelectorAll('#scopePills .pill-item');
        var fltPais = document.getElementById('fltPais');
        var fltCliente = document.getElementById('fltCliente');
        var fltTipo = document.getElementById('fltTipo');
        var fltEstado = document.getElementById('fltEstado');
        var txtBuscar = document.getElementById('txtBuscarAsunto');
        var rows = document.querySelectorAll('#tablaAsuntos tbody tr');
        var lblContador = document.getElementById('lblContadorAsuntos');

        function aplicarFiltros() {
            var paisVal = (fltPais.value || '').toLowerCase();
            var clienteVal = (fltCliente.value || '').toLowerCase();
            var tipoVal = (fltTipo.value || '').toLowerCase();
            var estadoVal = (fltEstado.value || '').toLowerCase();
            var query = (txtBuscar.value || '').trim().toLowerCase();
            var visibles = 0;

            for (var i = 0; i < rows.length; i++) {
                var row = rows[i];
                var rowScope = row.getAttribute('data-scope');
                var rowPais = (row.getAttribute('data-pais') || '').toLowerCase();
                var rowCliente = (row.getAttribute('data-cliente') || '').toLowerCase();
                var rowTipo = (row.getAttribute('data-tipo') || '').toLowerCase();
                var rowEstado = (row.getAttribute('data-estado') || '').toLowerCase();
                var rowText = row.textContent.toLowerCase();

                var okScope = (currentScope === 'ALL') || (rowScope === currentScope);
                var okPais = !paisVal || (rowPais.indexOf(paisVal) >= 0);
                var okCliente = !clienteVal || (rowCliente.indexOf(clienteVal) >= 0);
                var okTipo = !tipoVal || (rowTipo === tipoVal);
                var okEstado = !estadoVal || (rowEstado === estadoVal);
                var okSearch = !query || (rowText.indexOf(query) >= 0);

                var match = okScope && okPais && okCliente && okTipo && okEstado && okSearch;
                row.style.display = match ? '' : 'none';
                if (match) visibles++;
            }

            lblContador.textContent = 'Mostrando ' + (visibles > 0 ? '1 - ' + visibles : '0') + ' de 48';
        }

        // Eventos de pills
        for (var p = 0; p < pills.length; p++) {
            pills[p].addEventListener('click', function () {
                for (var k = 0; k < pills.length; k++) pills[k].classList.remove('active');
                this.classList.add('active');
                currentScope = this.getAttribute('data-scope');
                aplicarFiltros();
            });
        }

        // Eventos de dropdowns y buscador
        fltPais.addEventListener('change', aplicarFiltros);
        fltCliente.addEventListener('change', aplicarFiltros);
        fltTipo.addEventListener('change', aplicarFiltros);
        fltEstado.addEventListener('change', aplicarFiltros);
        txtBuscar.addEventListener('input', aplicarFiltros);
        txtBuscar.addEventListener('keyup', aplicarFiltros);

        // Clic en fila redirige a FichaAsunto con el ID correcto
        for (var r = 0; r < rows.length; r++) {
            rows[r].addEventListener('click', function () {
                var id = this.getAttribute('data-id') || 'A-001';
                window.location.href = 'FichaAsunto.aspx?id=' + encodeURIComponent(id);
            });
        }
    })();
</script>
</asp:Content>
