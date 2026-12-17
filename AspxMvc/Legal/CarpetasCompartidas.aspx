<%@ Page Title="Carpetas Compartidas - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }

        .cc-scope button,
        .cc-scope input[type="button"],
        .cc-scope input[type="submit"] {
            background-image: none !important;
            box-shadow: none !important;
            text-shadow: none !important;
        }
        .cc-scope input[type="text"] {
            width: 100% !important;
            box-sizing: border-box !important;
            background-color: var(--legal-surface, #fffdf5) !important;
            background-image: none !important;
            box-shadow: none !important;
            border: 1px solid #d9cfb8 !important;
            border-radius: 9999px !important;
            padding: 7px 14px !important;
            font-size: 13px !important;
            color: var(--legal-ink, #3b301c) !important;
            height: 36px !important;
        }
        .cc-scope input[type="text"]:focus {
            outline: none !important;
            border-color: var(--legal-accent, #806019) !important;
            box-shadow: 0 0 0 3px rgba(128, 96, 25, 0.14) !important;
        }

        .cc-wrap {
            width: 100%;
            min-height: calc(100vh - 64px);
            background: var(--legal-page, #f5f0df);
            padding: 20px 24px 36px;
            box-sizing: border-box;
            color: var(--legal-ink, #3b301c);
        }

        .cc-head {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 14px;
            background: var(--legal-surface, #fffdf5);
            border: 1px solid #e2d8be;
            border-radius: 16px;
            padding: 16px 20px;
            margin-bottom: 14px;
            box-shadow: 0 2px 10px rgba(62, 53, 37, 0.05);
        }
        .cc-title-row {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }
        .cc-title-row h1 {
            margin: 0;
            font-size: 1.3rem;
            font-weight: 800;
            color: var(--legal-accent, #806019) !important;
        }
        .cc-sync-badge {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 4px 10px;
            border-radius: 9999px;
            font-size: 12px;
            font-weight: 600;
            background: #f3ebd5;
            color: #6b4e13;
            border: 1px solid #dfd0aa;
        }
        .cc-sync-dot {
            width: 8px;
            height: 8px;
            border-radius: 9999px;
            background: #16a34a;
        }
        .cc-sub {
            margin: 4px 0 0;
            font-size: 12.5px;
            color: var(--legal-sub, #756548) !important;
        }

        .cc-actions {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .cc-scope .cc-btn-primary {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 8px 16px !important;
            border-radius: 9999px !important;
            background-color: var(--legal-accent, #806019) !important;
            color: var(--legal-on, #ffffff) !important;
            border: 1px solid var(--legal-accent, #806019) !important;
            font-size: 13px !important;
            font-weight: 600 !important;
            cursor: pointer;
        }
        .cc-scope .cc-btn-primary:hover {
            filter: brightness(0.92);
        }
        .cc-scope .cc-btn-sec {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 8px 14px !important;
            border-radius: 9999px !important;
            background-color: #f6efe0 !important;
            color: var(--legal-ink, #3b301c) !important;
            border: 1px solid #d9cfb8 !important;
            font-size: 13px !important;
            font-weight: 600 !important;
            cursor: pointer;
        }
        .cc-scope .cc-btn-sec:hover {
            background-color: #ede2ca !important;
        }

        .cc-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            background: var(--legal-surface, #fffdf5);
            border: 1px solid #e2d8be;
            border-radius: 14px;
            padding: 10px 14px;
            margin-bottom: 12px;
        }
        .cc-breadcrumb {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 6px;
            font-size: 13px;
        }
        .cc-scope .cc-bc-btn {
            background: transparent !important;
            border: none !important;
            padding: 3px 8px !important;
            border-radius: 8px !important;
            color: var(--legal-sub, #756548) !important;
            font-weight: 500;
            cursor: pointer;
        }
        .cc-scope .cc-bc-btn:hover {
            background: #f3ebd5 !important;
            color: var(--legal-accent, #806019) !important;
        }
        .cc-scope .cc-bc-btn.active {
            background: #f3ebd5 !important;
            color: var(--legal-accent, #806019) !important;
            font-weight: 700 !important;
        }
        .cc-search-wrap {
            display: flex;
            align-items: center;
            gap: 8px;
            min-width: 240px;
            flex: 0 1 320px;
        }

        .cc-dropzone {
            border: 1.5px dashed #cbb88f;
            border-radius: 12px;
            background: #faf4e4;
            padding: 10px 16px;
            text-align: center;
            font-size: 12.5px;
            color: var(--legal-sub, #756548);
            margin-bottom: 12px;
            transition: all 0.15s ease;
        }
        .cc-dropzone.dragover {
            border-color: var(--legal-accent, #806019);
            background: #f3ebd5;
            color: var(--legal-accent, #806019);
        }

        .cc-card {
            background: var(--legal-surface, #fffdf5);
            border: 1px solid #e2d8be;
            border-radius: 14px;
            overflow: hidden;
            box-shadow: 0 2px 10px rgba(62, 53, 37, 0.04);
        }
        .cc-table-wrap { overflow-x: auto; }
        .cc-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
        }
        .cc-table th {
            text-align: left;
            padding: 10px 14px;
            background: #f7f0de;
            color: var(--legal-sub, #756548);
            font-weight: 700;
            font-size: 12px;
            border-bottom: 1px solid #e2d8be;
        }
        .cc-table td {
            padding: 7px 14px;
            border-bottom: 1px solid #f0e8d5;
            vertical-align: middle;
        }
        .cc-table tr:hover td {
            background: #f9f3e3;
        }
        .cc-scope a.cc-item-link {
            display: inline-flex !important;
            align-items: center !important;
            gap: 8px !important;
            background: transparent !important;
            background-color: transparent !important;
            border: none !important;
            box-shadow: none !important;
            padding: 0 !important;
            margin: 0 !important;
            font-size: 13px !important;
            font-weight: 500 !important;
            color: var(--legal-ink, #3b301c) !important;
            text-decoration: none !important;
            cursor: pointer;
            text-align: left;
        }
        .cc-scope a.cc-item-link:hover {
            color: var(--legal-accent, #806019) !important;
            text-decoration: underline !important;
        }
        .cc-scope button.cc-act-btn,
        .cc-scope a.cc-act-btn {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            height: 26px !important;
            min-height: 0 !important;
            line-height: 1 !important;
            background: #f6efe0 !important;
            border: 1px solid #e2d8be !important;
            border-radius: 9999px !important;
            padding: 0 11px !important;
            margin-left: 4px;
            font-size: 12px !important;
            font-weight: 600 !important;
            color: var(--legal-accent, #806019) !important;
            text-decoration: none !important;
            vertical-align: middle !important;
            cursor: pointer;
        }
        .cc-scope button.cc-act-btn:hover,
        .cc-scope a.cc-act-btn:hover {
            background: #ede2ca !important;
        }
        .cc-scope button.cc-act-btn.danger {
            background: #fdf2f2 !important;
            border-color: #f3c6c6 !important;
            color: #b91c1c !important;
        }
        .cc-scope button.cc-act-btn.danger:hover {
            background: #fbe4e4 !important;
        }
        .cc-empty {
            padding: 36px 16px;
            text-align: center;
            font-size: 13px;
            color: var(--legal-sub, #756548);
        }
        .cc-footer {
            display: flex;
            flex-wrap: wrap;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
            margin-top: 10px;
            font-size: 12px;
            color: var(--legal-sub, #756548);
            padding: 0 4px;
        }
        .cc-pager {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            flex-wrap: wrap;
        }
        .cc-scope .cc-pg-btn {
            min-width: 28px;
            height: 28px;
            padding: 0 8px !important;
            border-radius: 8px !important;
            border: 1px solid #d9cfb8 !important;
            background: var(--legal-surface, #fffdf5) !important;
            color: var(--legal-ink, #3b301c) !important;
            font-size: 12px !important;
            font-weight: 600 !important;
            cursor: pointer;
        }
        .cc-scope .cc-pg-btn:hover:not(:disabled) {
            background: #f3ebd5 !important;
            color: var(--legal-accent, #806019) !important;
        }
        .cc-scope .cc-pg-btn.active {
            background: var(--legal-accent, #806019) !important;
            border-color: var(--legal-accent, #806019) !important;
            color: var(--legal-on, #ffffff) !important;
        }
        .cc-scope .cc-pg-btn:disabled {
            opacity: 0.45;
            cursor: default;
        }

        /* Modal Preview */
        .cc-modal-backdrop {
            position: fixed;
            inset: 0;
            background: rgba(15, 23, 42, 0.55);
            display: none;
            align-items: center;
            justify-content: center;
            padding: 20px;
            z-index: 10050;
        }
        .cc-modal-backdrop.open { display: flex; }
        .cc-modal {
            background: var(--legal-surface, #fffdf5);
            border-radius: 16px;
            width: 100%;
            max-width: 900px;
            max-height: 90vh;
            display: flex;
            flex-direction: column;
            overflow: hidden;
            box-shadow: 0 20px 50px rgba(62, 53, 37, 0.25);
        }
        .cc-modal-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 12px 18px;
            border-bottom: 1px solid #e2d8be;
        }
        .cc-modal-head h3 {
            margin: 0;
            font-size: 14px;
            font-weight: 700;
            color: var(--legal-accent, #806019);
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }
        .cc-modal-body {
            flex: 1;
            min-height: 460px;
            background: #f8fafc;
            display: flex;
            align-items: center;
            justify-content: center;
        }
        .cc-modal-body iframe {
            width: 100%;
            height: 70vh;
            border: none;
        }
        .cc-modal-body img {
            max-width: 100%;
            max-height: 70vh;
            object-fit: contain;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cc-scope cc-wrap">
        <div class="cc-head">
            <div>
                <div class="cc-title-row">
                    <h1>Carpetas Compartidas · Área Legal</h1>
                    <span class="cc-sync-badge">
                        <span class="cc-sync-dot"></span>
                        Sincronizado con \\servidor\servidor
                    </span>
                </div>
                <p class="cc-sub">Los documentos subidos aquí se sincronizan con la carpeta compartida del área legal en la oficina.</p>
            </div>
            <div class="cc-actions">
                <button type="button" class="cc-btn-sec" onclick="ccCrearCarpeta()">+ Nueva carpeta</button>
                <button type="button" class="cc-btn-primary" onclick="document.getElementById('ccFileInput').click()">↑ Subir archivo</button>
                <input id="ccFileInput" type="file" multiple style="display:none" onchange="ccSubirArchivos(this.files); this.value='';" />
            </div>
        </div>

        <div class="cc-toolbar">
            <div id="ccBreadcrumb" class="cc-breadcrumb"></div>
            <div class="cc-search-wrap">
                <input id="ccSearch" type="text" placeholder="Buscar en esta carpeta..." oninput="ccPagina = 1; ccRenderLista()" />
                <button type="button" class="cc-btn-sec" onclick="ccCargar(ccRutaActual)" title="Actualizar">↻</button>
            </div>
        </div>

        <div id="ccDropzone" class="cc-dropzone">
            Arrastra archivos aquí para subirlos directamente a <strong id="ccDropTarget">Inicio</strong>
        </div>

        <div class="cc-card">
            <div class="cc-table-wrap">
                <table class="cc-table">
                    <thead>
                        <tr>
                            <th>Nombre</th>
                            <th>Fecha de modificación</th>
                            <th>Tipo</th>
                            <th style="text-align:right;">Tamaño</th>
                            <th style="text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="ccBody"></tbody>
                </table>
            </div>
            <div id="ccEmpty" class="cc-empty" style="display:none;">Esta carpeta está vacía o no hay coincidencias.</div>
        </div>

        <div class="cc-footer">
            <span id="ccCount">0 elementos</span>
            <div id="ccPager" class="cc-pager"></div>
            <span id="ccLastSync"></span>
        </div>

        <!-- Modal Vista Previa -->
        <div id="ccModal" class="cc-modal-backdrop" onclick="if(event.target===this) ccCerrarPreview();">
            <div class="cc-modal">
                <div class="cc-modal-head">
                    <h3 id="ccModalTitle">Vista previa</h3>
                    <div style="display:flex; gap:8px;">
                        <a id="ccModalDownload" href="#" class="cc-btn-primary" style="text-decoration:none;">Descargar</a>
                        <button type="button" class="cc-btn-sec" onclick="ccCerrarPreview()">Cerrar</button>
                    </div>
                </div>
                <div id="ccModalBody" class="cc-modal-body"></div>
            </div>
        </div>
    </div>

    <script>
        var ccRutaActual = '';
        var ccDatos = { carpetas: [], archivos: [] };
        var ccApi = 'CarpetasCompartidasOperacion.ashx';
        var ccPagina = 1;
        var ccPorPagina = 25;

        function ccEsc(str) {
            return String(str || '').replace(/[&<>"']/g, function (m) {
                return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m];
            });
        }

        function ccIcono(ext, esCarpeta) {
            if (esCarpeta) return '📁';
            if (ext === '.pdf') return '📕';
            if (ext === '.xls' || ext === '.xlsx' || ext === '.csv') return '📗';
            if (ext === '.doc' || ext === '.docx') return '📘';
            if (ext === '.png' || ext === '.jpg' || ext === '.jpeg' || ext === '.gif' || ext === '.webp') return '🖼️';
            return '📄';
        }

        function ccTipoTexto(ext, esCarpeta) {
            if (esCarpeta) return 'Carpeta de archivos';
            if (ext === '.pdf') return 'Documento PDF';
            if (ext === '.doc' || ext === '.docx') return 'Documento Word';
            if (ext === '.xls' || ext === '.xlsx' || ext === '.csv') return 'Hoja de cálculo';
            if (ext === '.png' || ext === '.jpg' || ext === '.jpeg' || ext === '.gif' || ext === '.webp') return 'Imagen';
            if (ext === '.txt') return 'Documento de texto';
            return ext ? ('Archivo ' + ext.replace('.', '').toUpperCase()) : 'Archivo';
        }

        function ccCargar(ruta, mantenerPagina) {
            var cambioCarpeta = (ruta || '') !== ccRutaActual;
            ccRutaActual = ruta || '';
            if (cambioCarpeta || !mantenerPagina) ccPagina = 1;
            fetch(ccApi + '?accion=listar&ruta=' + encodeURIComponent(ccRutaActual), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res.ok) {
                        Swal.fire('Error', res.mensaje || 'No se pudo cargar la carpeta.', 'error');
                        return;
                    }
                    ccDatos = res;
                    ccRutaActual = res.rutaActual || '';
                    ccRenderBreadcrumb();
                    ccRenderLista();
                    document.getElementById('ccLastSync').textContent = 'Actualizado: ' + (res.servidorHora || '');
                })
                .catch(function () {
                    Swal.fire('Error', 'Error de conexión al consultar las carpetas.', 'error');
                });
        }

        function ccRenderBreadcrumb() {
            var bc = document.getElementById('ccBreadcrumb');
            var partes = ccRutaActual ? ccRutaActual.split('/').filter(Boolean) : [];
            var html = '<button type="button" class="cc-bc-btn ' + (partes.length === 0 ? 'active' : '') + '" onclick="ccCargar(\'\')">Inicio</button>';
            var acum = [];
            partes.forEach(function (p, i) {
                acum.push(p);
                var ruta = acum.join('/');
                var act = (i === partes.length - 1) ? 'active' : '';
                html += '<span style="color:#94a3b8;">›</span><button type="button" class="cc-bc-btn ' + act + '" onclick="ccCargar(\'' + ccEsc(ruta).replace(/'/g, "\\'") + '\')">' + ccEsc(p) + '</button>';
            });
            bc.innerHTML = html;
            document.getElementById('ccDropTarget').textContent = partes.length ? partes[partes.length - 1] : 'Inicio';
        }

        function ccRenderLista() {
            var q = (document.getElementById('ccSearch').value || '').trim().toLowerCase();
            var carpetas = (ccDatos.carpetas || []).filter(function (c) { return !q || c.nombre.toLowerCase().indexOf(q) >= 0; });
            var archivos = (ccDatos.archivos || []).filter(function (a) { return !q || a.nombre.toLowerCase().indexOf(q) >= 0; });

            var todos = [];
            carpetas.forEach(function (c) { todos.push({ tipo: 'carpeta', data: c }); });
            archivos.forEach(function (a) { todos.push({ tipo: 'archivo', data: a }); });

            var total = todos.length;
            var totalPaginas = Math.max(1, Math.ceil(total / ccPorPagina));
            if (ccPagina > totalPaginas) ccPagina = totalPaginas;
            var inicio = (ccPagina - 1) * ccPorPagina;
            var paginaItems = todos.slice(inicio, inicio + ccPorPagina);

            var rows = '';
            paginaItems.forEach(function (item) {
                if (item.tipo === 'carpeta') {
                    var c = item.data;
                    var rEsc = ccEsc(c.ruta).replace(/'/g, "\\'");
                    var nEsc = ccEsc(c.nombre).replace(/'/g, "\\'");
                    rows += '<tr>' +
                        '<td><a href="javascript:void(0)" class="cc-item-link" onclick="ccCargar(\'' + rEsc + '\')"><span>📁</span><span>' + ccEsc(c.nombre) + '</span></a></td>' +
                        '<td>' + ccEsc(c.modificado) + '</td>' +
                        '<td>Carpeta de archivos</td>' +
                        '<td style="text-align:right;">—</td>' +
                        '<td style="text-align:right; white-space:nowrap;">' +
                            '<button type="button" class="cc-act-btn" onclick="ccCargar(\'' + rEsc + '\')">Abrir</button>' +
                            '<button type="button" class="cc-act-btn" onclick="ccRenombrar(\'' + rEsc + '\', \'' + nEsc + '\')">Renombrar</button>' +
                            '<button type="button" class="cc-act-btn danger" onclick="ccEliminar(\'' + rEsc + '\', \'' + nEsc + '\', true)">Eliminar</button>' +
                        '</td>' +
                    '</tr>';
                } else {
                    var a = item.data;
                    var rEsc = ccEsc(a.ruta).replace(/'/g, "\\'");
                    var nEsc = ccEsc(a.nombre).replace(/'/g, "\\'");
                    var eEsc = ccEsc(a.extension);
                    var puedePreview = (eEsc === '.pdf' || eEsc === '.png' || eEsc === '.jpg' || eEsc === '.jpeg' || eEsc === '.gif' || eEsc === '.webp');
                    var urlDesc = ccApi + '?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
                    rows += '<tr>' +
                        '<td><a href="javascript:void(0)" class="cc-item-link" onclick="' + (puedePreview ? ('ccPreview(\'' + rEsc + '\', \'' + nEsc + '\', \'' + eEsc + '\')') : ('window.location.href=\'' + urlDesc + '\'')) + '"><span>' + ccIcono(eEsc, false) + '</span><span>' + ccEsc(a.nombre) + '</span></a></td>' +
                        '<td>' + ccEsc(a.modificado) + '</td>' +
                        '<td>' + ccEsc(ccTipoTexto(eEsc, false)) + '</td>' +
                        '<td style="text-align:right;">' + ccEsc(a.tamanoTexto) + '</td>' +
                        '<td style="text-align:right; white-space:nowrap;">' +
                            (puedePreview ? '<button type="button" class="cc-act-btn" onclick="ccPreview(\'' + rEsc + '\', \'' + nEsc + '\', \'' + eEsc + '\')">Ver</button>' : '') +
                            '<a class="cc-act-btn" style="text-decoration:none;" href="' + urlDesc + '">Descargar</a>' +
                            '<button type="button" class="cc-act-btn" onclick="ccRenombrar(\'' + rEsc + '\', \'' + nEsc + '\')">Renombrar</button>' +
                            '<button type="button" class="cc-act-btn danger" onclick="ccEliminar(\'' + rEsc + '\', \'' + nEsc + '\', false)">Eliminar</button>' +
                        '</td>' +
                    '</tr>';
                }
            });

            document.getElementById('ccBody').innerHTML = rows;
            document.getElementById('ccEmpty').style.display = (total === 0) ? 'block' : 'none';
            document.getElementById('ccCount').textContent = total + ' elemento(s)';
            ccRenderPaginador(totalPaginas);
        }

        function ccIrPagina(p) {
            ccPagina = p;
            ccRenderLista();
        }

        function ccRenderPaginador(totalPaginas) {
            var pager = document.getElementById('ccPager');
            if (totalPaginas <= 1) { pager.innerHTML = ''; return; }
            var html = '<button type="button" class="cc-pg-btn" ' + (ccPagina <= 1 ? 'disabled' : '') + ' onclick="ccIrPagina(' + (ccPagina - 1) + ')">«</button>';
            var start = Math.max(1, ccPagina - 2);
            var end = Math.min(totalPaginas, start + 4);
            if (end - start < 4) start = Math.max(1, end - 4);
            for (var i = start; i <= end; i++) {
                html += '<button type="button" class="cc-pg-btn ' + (i === ccPagina ? 'active' : '') + '" onclick="ccIrPagina(' + i + ')">' + i + '</button>';
            }
            html += '<button type="button" class="cc-pg-btn" ' + (ccPagina >= totalPaginas ? 'disabled' : '') + ' onclick="ccIrPagina(' + (ccPagina + 1) + ')">»</button>';
            pager.innerHTML = html;
        }

        function ccSubirArchivos(files) {
            if (!files || !files.length) return;
            var fd = new FormData();
            fd.append('ruta', ccRutaActual);
            for (var i = 0; i < files.length; i++) {
                fd.append('archivos', files[i]);
            }
            Swal.fire({ title: 'Subiendo archivo(s)...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            fetch(ccApi + '?accion=subir', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res.ok) {
                        Swal.fire('Error', res.mensaje || 'No se pudieron subir los archivos.', 'error');
                        return;
                    }
                    Swal.fire({ icon: 'success', title: 'Archivo(s) subido(s)', timer: 1600, showConfirmButton: false });
                    ccCargar(ccRutaActual);
                })
                .catch(function () {
                    Swal.fire('Error', 'Error de red al subir archivos.', 'error');
                });
        }

        function ccCrearCarpeta() {
            Swal.fire({
                title: 'Nueva carpeta',
                input: 'text',
                inputPlaceholder: 'Nombre de la carpeta',
                showCancelButton: true,
                confirmButtonText: 'Crear',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0b3c74'
            }).then(function (r) {
                if (!r.isConfirmed || !r.value || !r.value.trim()) return;
                fetch(ccApi, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'crear_carpeta', ruta: ccRutaActual, nombre: r.value.trim() })
                })
                .then(function (res) { return res.json(); })
                .then(function (res) {
                    if (!res.ok) { Swal.fire('Error', res.mensaje, 'error'); return; }
                    ccCargar(ccRutaActual);
                });
            });
        }

        function ccRenombrar(ruta, nombreActual) {
            Swal.fire({
                title: 'Renombrar',
                input: 'text',
                inputValue: nombreActual,
                showCancelButton: true,
                confirmButtonText: 'Guardar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0b3c74'
            }).then(function (r) {
                if (!r.isConfirmed || !r.value || !r.value.trim() || r.value.trim() === nombreActual) return;
                fetch(ccApi, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'renombrar', ruta: ruta, nuevoNombre: r.value.trim() })
                })
                .then(function (res) { return res.json(); })
                .then(function (res) {
                    if (!res.ok) { Swal.fire('Error', res.mensaje, 'error'); return; }
                    ccCargar(ccRutaActual);
                });
            });
        }

        function ccEliminar(ruta, nombre, esCarpeta) {
            Swal.fire({
                title: '¿Eliminar ' + (esCarpeta ? 'carpeta' : 'archivo') + '?',
                text: nombre + (esCarpeta ? ' (incluye su contenido)' : ''),
                icon: 'warning',
                showCancelButton: true,
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#dc2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch(ccApi, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'eliminar', ruta: ruta })
                })
                .then(function (res) { return res.json(); })
                .then(function (res) {
                    if (!res.ok) { Swal.fire('Error', res.mensaje, 'error'); return; }
                    ccCargar(ccRutaActual);
                });
            });
        }

        function ccPreview(ruta, nombre, ext) {
            var urlInline = ccApi + '?accion=descargar&inline=1&ruta=' + encodeURIComponent(ruta);
            var urlDesc = ccApi + '?accion=descargar&ruta=' + encodeURIComponent(ruta);
            document.getElementById('ccModalTitle').textContent = nombre;
            document.getElementById('ccModalDownload').href = urlDesc;
            var body = document.getElementById('ccModalBody');
            if (ext === '.pdf') {
                body.innerHTML = '<iframe src="' + urlInline + '"></iframe>';
            } else {
                body.innerHTML = '<img src="' + urlInline + '" alt="' + ccEsc(nombre) + '" />';
            }
            document.getElementById('ccModal').classList.add('open');
        }

        function ccCerrarPreview() {
            document.getElementById('ccModal').classList.remove('open');
            document.getElementById('ccModalBody').innerHTML = '';
        }

        (function init() {
            var dz = document.getElementById('ccDropzone');
            dz.addEventListener('dragover', function (e) { e.preventDefault(); dz.classList.add('dragover'); });
            dz.addEventListener('dragleave', function () { dz.classList.remove('dragover'); });
            dz.addEventListener('drop', function (e) {
                e.preventDefault();
                dz.classList.remove('dragover');
                if (e.dataTransfer && e.dataTransfer.files) ccSubirArchivos(e.dataTransfer.files);
            });

            ccCargar('');
            setInterval(function () {
                if (!document.hidden && !document.getElementById('ccModal').classList.contains('open')) {
                    ccCargar(ccRutaActual, true);
                }
            }, 25000);
        })();
    </script>
</asp:Content>
