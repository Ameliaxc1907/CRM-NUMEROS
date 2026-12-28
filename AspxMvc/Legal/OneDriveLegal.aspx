<%@ Page Title="OneDrive Legal - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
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
    <script src="https://unpkg.com/lucide@latest"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .od-scope {
            padding: 20px 24px 36px;
            max-width: 1320px;
            margin: 0 auto;
            color: #0f172a;
        }
        .od-scope button,
        .od-scope input[type="button"],
        .od-scope input[type="submit"],
        .od-scope a.od-btn {
            background-image: none !important;
            box-shadow: none !important;
            text-shadow: none !important;
        }
        .od-scope .rfdCheckbox, .od-scope .rfdSelect { display: none !important; }
        .od-scope input[type="text"] {
            width: 100%;
            box-sizing: border-box !important;
            background-color: #ffffff !important;
            background-image: none !important;
            box-shadow: none !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 9999px !important;
            padding: 8px 14px !important;
            font-size: 13px !important;
            color: #0f172a !important;
        }
        .od-header {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 16px;
        }
        .od-title-wrap h1 {
            margin: 0;
            font-size: 22px;
            font-weight: 800;
            color: #0f172a;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .od-title-wrap p {
            margin: 4px 0 0;
            font-size: 13px;
            color: #64748b;
        }
        .od-badge {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 4px 10px;
            border-radius: 9999px;
            font-size: 12px;
            font-weight: 700;
        }
        .od-badge.ok { background: #ecfdf5; color: #047857; border: 1px solid #a7f3d0; }
        .od-badge.off { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .od-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
        }
        .od-scope .od-btn {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 6px !important;
            padding: 8px 16px !important;
            border-radius: 9999px !important;
            font-size: 12.5px !important;
            font-weight: 700 !important;
            line-height: 1.2 !important;
            border: 1px solid #cbd5e1 !important;
            background-color: #ffffff !important;
            color: #0f172a !important;
            cursor: pointer !important;
            text-decoration: none !important;
            transition: background-color 0.15s ease, border-color 0.15s ease !important;
        }
        .od-scope .od-btn:hover { background-color: #f8fafc !important; border-color: #94a3b8 !important; }
        .od-scope .od-btn-primary {
            background-color: #084298 !important;
            border-color: #084298 !important;
            color: #ffffff !important;
        }
        .od-scope .od-btn-primary:hover { background-color: #06357a !important; border-color: #06357a !important; }
        .od-scope .od-btn-danger {
            background-color: #ffffff !important;
            color: #dc2626 !important;
            border-color: #fecaca !important;
        }
        .od-scope .od-btn-danger:hover { background-color: #fef2f2 !important; border-color: #fca5a5 !important; }
        body.dark .od-scope, html.dark .od-scope, body.theme-dark .od-scope { color: #e2e8f0; }
        body.dark .od-scope .od-title-wrap h1, html.dark .od-scope .od-title-wrap h1 { color: #f8fafc; }
        body.dark .od-scope .od-card, html.dark .od-scope .od-card { background: #1e293b; border-color: #334155; }
        body.dark .od-scope .od-toolbar, body.dark .od-scope .od-table th, html.dark .od-scope .od-toolbar, html.dark .od-scope .od-table th { background: #0f172a; border-color: #334155; color: #cbd5e1; }
        body.dark .od-scope .od-table td, html.dark .od-scope .od-table td { border-color: #334155; color: #e2e8f0; }
        body.dark .od-scope .od-table tr:hover td, html.dark .od-scope .od-table tr:hover td { background: #263349; }
        body.dark .od-scope .od-item-link, html.dark .od-scope .od-item-link { color: #f1f5f9; }
        body.dark .od-scope .od-btn, html.dark .od-scope .od-btn { background-color: #0f172a !important; border-color: #334155 !important; color: #f1f5f9 !important; }
        body.dark .od-scope .od-btn-primary, html.dark .od-scope .od-btn-primary { background-color: #0f4c81 !important; border-color: #0f4c81 !important; color: #ffffff !important; }
        body.dark .od-scope input[type="text"], html.dark .od-scope input[type="text"] { background-color: #0f172a !important; border-color: #334155 !important; color: #f1f5f9 !important; }
        .od-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            overflow: hidden;
        }
        .od-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            padding: 12px 16px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }
        .od-breadcrumb {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 6px;
            font-size: 13px;
            font-weight: 600;
            color: #334155;
        }
        .od-crumb {
            color: #0f4c81;
            cursor: pointer;
            text-decoration: none;
            padding: 3px 7px;
            border-radius: 6px;
        }
        .od-crumb:hover { background: #e0f2fe; }
        .od-crumb.current { color: #0f172a; cursor: default; background: transparent; }
        .od-search-box { width: 260px; max-width: 100%; }
        .od-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
        }
        .od-table th {
            text-align: left;
            padding: 10px 16px;
            background: #f8fafc;
            color: #475569;
            font-weight: 700;
            border-bottom: 1px solid #e2e8f0;
            font-size: 12px;
            text-transform: uppercase;
            letter-spacing: 0.03em;
        }
        .od-table td {
            padding: 10px 16px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .od-table tr:hover td { background: #f8fafc; }
        .od-item-link {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-weight: 600;
            color: #0f172a;
            text-decoration: none;
            cursor: pointer;
        }
        .od-item-link:hover { color: #0f4c81; }
        .od-empty {
            text-align: center;
            padding: 44px 20px;
            color: #64748b;
            font-size: 14px;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="od-scope">
        <div class="od-header">
            <div class="od-title-wrap">
                <h1>
                    <span>Archivos Legales</span>
                    <span id="odStatusBadge" class="od-badge off">Verificando...</span>
                </h1>
                <p>Repositorio de documentos y carpetas del área legal en la nube.</p>
            </div>
            <div class="od-actions">
                <span role="button" tabindex="0" id="btnConectarOd" class="od-btn od-btn-primary" style="display:none;" onclick="vincularOneDriveLegal()">🔗 Conectar OneDrive</span>
                <span role="button" tabindex="0" id="btnNuevaCarpetaOd" class="od-btn" style="display:none;" onclick="crearCarpetaOneDrive()">📁 Nueva carpeta</span>
                <span role="button" tabindex="0" id="btnSubirOd" class="od-btn od-btn-primary" style="display:none;" onclick="document.getElementById('odFileInp').click()">＋ Subir archivos</span>
                <input type="file" id="odFileInp" multiple style="display:none;" onchange="subirArchivosOneDrive(this.files); this.value='';" />
                <span role="button" tabindex="0" id="btnRefrescarOd" class="od-btn" onclick="cargarCarpeta(OD_STATE.rutaActual)">↻ Actualizar</span>
                <span role="button" tabindex="0" id="btnDesconectarOd" class="od-btn od-btn-danger" style="display:none;" onclick="desconectarOneDrive()">Desvincular</span>
            </div>
        </div>

        <div class="od-card" id="odDropZone" ondragover="event.preventDefault();this.style.borderColor='#084298';" ondragleave="this.style.borderColor='#e2e8f0';" ondrop="manejarDropOD(event)">
            <div class="od-toolbar">
                <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                    <span role="button" tabindex="0" id="btnSubirNivelOd" class="od-btn" onclick="subirNivelOD()" style="padding:5px 12px !important;font-size:12px !important;display:none !important;">↑ Subir</span>
                    <div class="od-breadcrumb" id="odBreadcrumb">
                        <span class="od-crumb current">LEGAL</span>
                    </div>
                </div>
                <div class="od-search-box">
                    <input type="text" id="odBuscar" placeholder="Filtrar en esta carpeta..." oninput="filtrarTabla()" />
                </div>
            </div>
            <div id="odContenido">
                <div class="od-empty">Cargando documentos...</div>
            </div>
            <div id="odFooter" style="padding:8px 16px;background:#f8fafc;border-top:1px solid #e2e8f0;font-size:12px;color:#64748b;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                <span id="odStatusCount">0 elementos</span>
                <span>Arrastra archivos aquí para subirlos directamente</span>
            </div>
        </div>
    </div>

    <script>
        var OD_API = 'OneDriveLegalOperacion.ashx';
        var OD_STATE = {
            conectado: false,
            raiz: 'LEGAL',
            rutaActual: '',
            carpetas: [],
            archivos: [],
            sortCol: 'nombre',
            sortAsc: true
        };

        function odEsc(s) {
            return String(s || '').replace(/[&<>"']/g, function (m) {
                return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m];
            });
        }

        function actualizarUIConexion(res) {
            var badge = document.getElementById('odStatusBadge');
            var btnCon = document.getElementById('btnConectarOd');
            var btnNew = document.getElementById('btnNuevaCarpetaOd');
            var btnSub = document.getElementById('btnSubirOd');
            var btnDes = document.getElementById('btnDesconectarOd');
            var raizLbl = document.getElementById('odRaizLabel');

            if (res && res.raiz) {
                OD_STATE.raiz = res.raiz;
                if (raizLbl) raizLbl.textContent = '/' + res.raiz;
            }

            OD_STATE.conectado = !!(res && res.conectado);
            if (OD_STATE.conectado) {
                badge.className = 'od-badge ok';
                badge.textContent = 'Activo';
                btnCon.style.display = 'none';
                btnNew.style.display = 'inline-flex';
                btnSub.style.display = 'inline-flex';
                btnDes.style.display = 'inline-flex';
            } else {
                badge.className = 'od-badge off';
                badge.textContent = 'Sin vincular';
                btnCon.style.display = 'inline-flex';
                btnNew.style.display = 'none';
                btnSub.style.display = 'none';
                btnDes.style.display = 'none';
            }
        }

        function renderBreadcrumb() {
            var bc = document.getElementById('odBreadcrumb');
            var parts = OD_STATE.rutaActual ? OD_STATE.rutaActual.split('/') : [];
            var html = '<span class="od-crumb ' + (parts.length === 0 ? 'current' : '') + '" onclick="cargarCarpeta(\'\')">📁 ' + odEsc(OD_STATE.raiz) + '</span>';
            var acc = '';
            parts.forEach(function (p, idx) {
                acc = acc ? (acc + '/' + p) : p;
                var isLast = idx === parts.length - 1;
                var rEsc = acc.replace(/'/g, "\\'");
                html += '<span>/</span><span class="od-crumb ' + (isLast ? 'current' : '') + '"' +
                    (isLast ? '' : (' onclick="cargarCarpeta(\'' + rEsc + '\')"')) + '>' + odEsc(p) + '</span>';
            });
            bc.innerHTML = html;
        }

        function cargarEstadoInicial() {
            fetch(OD_API + '?accion=estado', { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    actualizarUIConexion(res);
                    if (res && res.conectado) {
                        cargarCarpeta('');
                    } else {
                        document.getElementById('odContenido').innerHTML =
                            '<div class="od-empty">' +
                            '<p style="margin:0 0 12px;">El repositorio de archivos aún no está conectado.</p>' +
                            '<button type="button" class="od-btn od-btn-primary" onclick="vincularOneDriveLegal()">Conectar repositorio</button>' +
                            '</div>';
                    }
                })
                .catch(function () {
                    document.getElementById('odContenido').innerHTML = '<div class="od-empty">No se pudo verificar el estado de los archivos.</div>';
                });
        }

        function cargarCarpeta(ruta) {
            OD_STATE.rutaActual = ruta || '';
            renderBreadcrumb();
            document.getElementById('odBuscar').value = '';
            document.getElementById('odContenido').innerHTML = '<div class="od-empty">Cargando documentos...</div>';

            fetch(OD_API + '?accion=listar&ruta=' + encodeURIComponent(OD_STATE.rutaActual) + '&_t=' + Date.now(), { credentials: 'same-origin', cache: 'no-store' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.ok) {
                        document.getElementById('odContenido').innerHTML = '<div class="od-empty" style="color:#dc2626;">' + odEsc((res && res.mensaje) || 'Error al consultar OneDrive.') + '</div>';
                        return;
                    }
                    if (!res.conectado) {
                        actualizarUIConexion(res);
                        cargarEstadoInicial();
                        return;
                    }
                    if (res.noEncontrada) {
                        document.getElementById('odContenido').innerHTML =
                            '<div class="od-empty">La carpeta <strong>/' + odEsc(OD_STATE.raiz + (OD_STATE.rutaActual ? '/' + OD_STATE.rutaActual : '')) + '</strong> no existe todavía en OneDrive.</div>';
                        return;
                    }
                    OD_STATE.carpetas = res.carpetas || [];
                    OD_STATE.archivos = res.archivos || [];
                    renderTabla();
                })
                .catch(function () {
                    document.getElementById('odContenido').innerHTML = '<div class="od-empty" style="color:#dc2626;">Error de red al consultar OneDrive.</div>';
                });
        }

        function filtrarTabla() {
            renderTabla();
        }

        function subirNivelOD() {
            if (!OD_STATE.rutaActual) return;
            var pts = OD_STATE.rutaActual.split('/');
            pts.pop();
            cargarCarpeta(pts.join('/'));
        }

        function manejarDropOD(ev) {
            ev.preventDefault();
            var dz = document.getElementById('odDropZone');
            if (dz) dz.style.borderColor = '#e2e8f0';
            if (OD_STATE.conectado && ev.dataTransfer && ev.dataTransfer.files && ev.dataTransfer.files.length) {
                subirArchivosOneDrive(ev.dataTransfer.files);
            }
        }

        function ordenarPorOD(col) {
            if (OD_STATE.sortCol === col) OD_STATE.sortAsc = !OD_STATE.sortAsc;
            else { OD_STATE.sortCol = col; OD_STATE.sortAsc = true; }
            renderTabla();
        }

        function tipoArchivoInfo(ext) {
            ext = String(ext || '').toLowerCase();
            if (ext === '.pdf') return { icon: '📕', label: 'Documento PDF' };
            if (ext === '.doc' || ext === '.docx') return { icon: '📘', label: 'Documento Word' };
            if (ext === '.xls' || ext === '.xlsx' || ext === '.xlsm' || ext === '.csv') return { icon: '📗', label: 'Hoja de cálculo' };
            if (ext === '.ppt' || ext === '.pptx') return { icon: '📙', label: 'Presentación' };
            if (ext === '.png' || ext === '.jpg' || ext === '.jpeg' || ext === '.gif' || ext === '.webp' || ext === '.bmp') return { icon: '🖼️', label: 'Imagen' };
            if (ext === '.mp4' || ext === '.webm' || ext === '.mov') return { icon: '🎬', label: 'Video' };
            if (ext === '.mp3' || ext === '.wav' || ext === '.ogg') return { icon: '🎵', label: 'Audio' };
            if (ext === '.zip' || ext === '.rar' || ext === '.7z') return { icon: '🗜️', label: 'Archivo comprimido' };
            return { icon: '📄', label: ext ? ('Archivo ' + ext.replace('.', '').toUpperCase()) : 'Archivo' };
        }

        function renderTabla() {
            var btnUp = document.getElementById('btnSubirNivelOd');
            if (btnUp) btnUp.style.setProperty('display', OD_STATE.rutaActual ? 'inline-flex' : 'none', 'important');

            var q = (document.getElementById('odBuscar').value || '').trim().toLowerCase();
            var carpetas = OD_STATE.carpetas.filter(function (c) { return !q || c.nombre.toLowerCase().indexOf(q) !== -1; }).slice();
            var archivos = OD_STATE.archivos.filter(function (a) { return !q || a.nombre.toLowerCase().indexOf(q) !== -1; }).slice();

            var dir = OD_STATE.sortAsc ? 1 : -1;
            var col = OD_STATE.sortCol;
            var cmpTxt = function (x, y) { return String(x || '').localeCompare(String(y || ''), 'es', { sensitivity: 'base' }) * dir; };
            carpetas.sort(function (a, b) {
                if (col === 'modificado') return cmpTxt(a.modificado, b.modificado);
                if (col === 'tamano') return ((a.hijos || 0) - (b.hijos || 0)) * dir;
                return cmpTxt(a.nombre, b.nombre);
            });
            archivos.sort(function (a, b) {
                if (col === 'modificado') return cmpTxt(a.modificado, b.modificado);
                if (col === 'tamano') return ((a.tamanoBytes || 0) - (b.tamanoBytes || 0)) * dir;
                if (col === 'tipo') return cmpTxt(tipoArchivoInfo(a.extension).label, tipoArchivoInfo(b.extension).label);
                return cmpTxt(a.nombre, b.nombre);
            });

            var stEl = document.getElementById('odStatusCount');
            if (stEl) stEl.textContent = (carpetas.length + archivos.length) + ' elemento(s) (' + carpetas.length + ' carpeta(s), ' + archivos.length + ' archivo(s))';

            if (!carpetas.length && !archivos.length) {
                document.getElementById('odContenido').innerHTML = '<div class="od-empty">No hay carpetas ni archivos para mostrar aquí.</div>';
                return;
            }

            var sInd = function (c) { return col === c ? (OD_STATE.sortAsc ? ' ↑' : ' ↓') : ''; };
            var thStyle = 'cursor:pointer;user-select:none;';
            var btnSm = 'padding:5px 11px !important;font-size:12px !important;margin-right:4px;';

            var html = '<table class="od-table"><thead><tr>' +
                '<th style="' + thStyle + '" onclick="ordenarPorOD(\'nombre\')">Nombre' + sInd('nombre') + '</th>' +
                '<th style="' + thStyle + '" onclick="ordenarPorOD(\'modificado\')">Modificado' + sInd('modificado') + '</th>' +
                '<th style="' + thStyle + '" onclick="ordenarPorOD(\'tipo\')">Tipo' + sInd('tipo') + '</th>' +
                '<th style="' + thStyle + '" onclick="ordenarPorOD(\'tamano\')">Tamaño' + sInd('tamano') + '</th>' +
                '<th style="text-align:right;">Acciones</th></tr></thead><tbody>';

            carpetas.forEach(function (c) {
                var rEsc = c.ruta.replace(/'/g, "\\'");
                var nEsc = c.nombre.replace(/'/g, "\\'");
                html += '<tr>' +
                    '<td><a class="od-item-link" href="javascript:void(0)" onclick="cargarCarpeta(\'' + rEsc + '\')">📁 ' + odEsc(c.nombre) + '</a></td>' +
                    '<td>' + odEsc(c.modificado) + '</td>' +
                    '<td style="color:#64748b;">Carpeta de archivos</td>' +
                    '<td>' + (c.hijos || 0) + ' elemento(s)</td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                    '<span role="button" tabindex="0" class="od-btn" style="' + btnSm + '" onclick="cargarCarpeta(\'' + rEsc + '\')">Abrir</span>' +
                    '<span role="button" tabindex="0" class="od-btn" style="' + btnSm + 'margin-right:0;" onclick="renombrarElementoOD(\'' + rEsc + '\',\'' + nEsc + '\')">Renombrar</span>' +
                    '</td></tr>';
            });
            archivos.forEach(function (a, idx) {
                var urlDesc = OD_API + '?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
                var rEsc = a.ruta.replace(/'/g, "\\'");
                var nEsc = a.nombre.replace(/'/g, "\\'");
                var ext = String(a.extension || '').toLowerCase();
                var tInfo = tipoArchivoInfo(ext);
                var esSistema = (a.nombre || '').toLowerCase() === 'thumbs.db' || (a.nombre || '').toLowerCase() === 'desktop.ini';
                var esPreview = !esSistema && (
                    ext === '.pdf' || ext === '.png' || ext === '.jpg' || ext === '.jpeg' || ext === '.gif' || ext === '.webp' || ext === '.bmp' ||
                    ext === '.txt' || ext === '.csv' || ext === '.mp4' || ext === '.webm' || ext === '.mov' || ext === '.mp3' || ext === '.wav' ||
                    ext === '.docx' || ext === '.doc' || ext === '.xlsx' || ext === '.xlsm' || ext === '.xls' || ext === '.pptx' || ext === '.ppt' || !!a.webUrl
                );
                var nameClick = esPreview
                    ? '<a class="od-item-link" href="javascript:void(0)" onclick="abrirVistaPreviaOD(' + idx + ')">' + tInfo.icon + ' ' + odEsc(a.nombre) + '</a>'
                    : '<span class="od-item-link" style="cursor:default;">' + tInfo.icon + ' ' + odEsc(a.nombre) + '</span>';
                html += '<tr>' +
                    '<td>' + nameClick + '</td>' +
                    '<td>' + odEsc(a.modificado) + '</td>' +
                    '<td style="color:#64748b;">' + odEsc(tInfo.label) + '</td>' +
                    '<td>' + odEsc(a.tamanoTexto) + '</td>' +
                    '<td style="text-align:right; white-space:nowrap;">' +
                    (esPreview ? '<span role="button" tabindex="0" class="od-btn" onclick="abrirVistaPreviaOD(' + idx + ')" style="' + btnSm + '">Vista previa</span>' : '') +
                    '<a class="od-btn" href="' + urlDesc + '" style="' + btnSm + '">Descargar</a>' +
                    '<span role="button" tabindex="0" class="od-btn" style="' + btnSm + 'margin-right:0;" onclick="renombrarElementoOD(\'' + rEsc + '\',\'' + nEsc + '\')">Renombrar</span>' +
                    '</td></tr>';
            });
            OD_STATE._archivosVisibles = archivos;
            html += '</tbody></table>';
            document.getElementById('odContenido').innerHTML = html;
        }

        function renombrarElementoOD(ruta, nombreActual) {
            Swal.fire({
                title: 'Cambiar nombre',
                input: 'text',
                inputValue: nombreActual,
                showCancelButton: true,
                confirmButtonText: 'Guardar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0f4c81',
                inputValidator: function (v) { if (!v || !v.trim()) return 'Ingresa un nombre válido.'; }
            }).then(function (r) {
                if (!r.isConfirmed) return;
                var nuevo = r.value.trim();
                if (nuevo === nombreActual) return;
                fetch(OD_API, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'renombrar', ruta: ruta, nuevoNombre: nuevo })
                }).then(function (res) { return res.json(); }).then(function (d) {
                    if (d && d.ok) {
                        Swal.fire({ icon: 'success', title: 'Nombre actualizado', timer: 1100, showConfirmButton: false });
                        cargarCarpeta(OD_STATE.rutaActual);
                    } else {
                        Swal.fire('Error', (d && d.mensaje) || 'No se pudo cambiar el nombre.', 'error');
                    }
                });
            });
        }

        function vincularOneDriveLegal() {
            var w = 540, h = 660;
            var left = Math.max(0, Math.round((screen.width - w) / 2));
            var top = Math.max(0, Math.round((screen.height - h) / 2));
            window.open('VincularCuentaOAuth.ashx?op=iniciar&prov=ONEDRIVE_LEGAL', 'oauthOneDriveLegal',
                'width=' + w + ',height=' + h + ',left=' + left + ',top=' + top + ',resizable=yes,scrollbars=yes');
        }

        window.addEventListener('message', function (ev) {
            if (!ev || !ev.data || ev.data.tipo !== 'legal-oauth-resultado') return;
            if (ev.data.prov !== 'ONEDRIVE_LEGAL') return;
            if (ev.data.ok) {
                Swal.fire({ icon: 'success', title: 'OneDrive conectado', text: ev.data.correo || '', timer: 1600, showConfirmButton: false });
                cargarEstadoInicial();
            } else {
                Swal.fire('No se pudo vincular', ev.data.mensaje || 'Error de autorización.', 'error');
            }
        });

        function crearCarpetaOneDrive() {
            Swal.fire({
                title: 'Nueva carpeta',
                input: 'text',
                inputPlaceholder: 'Nombre de la carpeta',
                showCancelButton: true,
                confirmButtonText: 'Crear',
                cancelButtonText: 'Cancelar',
                inputValidator: function (v) { if (!v || !v.trim()) return 'Ingresa un nombre válido.'; }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                Swal.fire({ title: 'Creando carpeta...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
                fetch(OD_API, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'crear_carpeta', ruta: OD_STATE.rutaActual, nombre: r.value.trim() })
                }).then(function (x) { return x.json(); }).then(function (res) {
                    if (!res || !res.ok) { Swal.fire('Error', (res && res.mensaje) || 'No se pudo crear.', 'error'); return; }
                    Swal.fire({ icon: 'success', title: 'Carpeta creada', timer: 1200, showConfirmButton: false });
                    cargarCarpeta(OD_STATE.rutaActual);
                });
            });
        }

        function subirArchivosOneDrive(files) {
            if (!files || !files.length) return;
            var fd = new FormData();
            fd.append('ruta', OD_STATE.rutaActual);
            for (var i = 0; i < files.length; i++) fd.append('archivos', files[i]);
            Swal.fire({ title: 'Subiendo directo a OneDrive...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
            fetch(OD_API + '?accion=subir', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.ok) { Swal.fire('Error', (res && res.mensaje) || 'No se pudo subir.', 'error'); return; }
                    Swal.fire({ icon: 'success', title: 'Archivo(s) subido(s) a OneDrive', timer: 1400, showConfirmButton: false });
                    cargarCarpeta(OD_STATE.rutaActual);
                })
                .catch(function () {
                    Swal.fire('Error', 'Error de red al subir archivos.', 'error');
                });
        }

        function desconectarOneDrive() {
            Swal.fire({
                icon: 'warning',
                title: '¿Desvincular OneDrive?',
                text: 'Los archivos en OneDrive no se eliminarán.',
                showCancelButton: true,
                confirmButtonText: 'Sí, desvincular',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch(OD_API, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'desconectar' })
                }).then(function () { cargarEstadoInicial(); });
            });
        }

        function abrirVistaPreviaOD(idx) {
            var a = (OD_STATE._archivosVisibles || [])[idx];
            if (!a) return;
            var modal = document.getElementById('odPreviewModal');
            var body = document.getElementById('odPreviewBody');
            var urlDesc = OD_API + '?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
            var urlInline = OD_API + '?accion=descargar&inline=1&ruta=' + encodeURIComponent(a.ruta);
            var ext = String(a.extension || '').toLowerCase();

            document.getElementById('odPreviewTitle').textContent = a.nombre;
            var btnWeb = document.getElementById('odPreviewWebLink');
            if (a.webUrl) {
                btnWeb.href = a.webUrl;
                btnWeb.style.display = 'inline-flex';
            } else {
                btnWeb.style.display = 'none';
            }
            document.getElementById('odPreviewDownLink').href = urlDesc;

            if (ext === '.png' || ext === '.jpg' || ext === '.jpeg' || ext === '.gif' || ext === '.webp' || ext === '.bmp') {
                body.innerHTML = '<div style="display:flex;align-items:center;justify-content:center;height:100%;padding:16px;background:#0f172a;"><img src="' + urlInline + '" alt="" style="max-width:100%;max-height:100%;object-fit:contain;border-radius:8px;" /></div>';
            } else if (ext === '.mp4' || ext === '.webm' || ext === '.mov') {
                body.innerHTML = '<div style="display:flex;align-items:center;justify-content:center;height:100%;background:#000;"><video controls autoplay style="max-width:100%;max-height:100%;outline:none;"><source src="' + urlInline + '" /></video></div>';
            } else if (ext === '.mp3' || ext === '.wav' || ext === '.ogg') {
                body.innerHTML = '<div style="display:flex;flex-direction:column;align-items:center;justify-content:center;height:100%;gap:12px;"><div style="font-size:14px;font-weight:700;color:#0f172a;">' + odEsc(a.nombre) + '</div><audio controls autoplay src="' + urlInline + '"></audio></div>';
            } else if (ext === '.pdf' || ext === '.txt' || ext === '.csv') {
                body.innerHTML = '<iframe src="' + urlInline + '" style="width:100%;height:100%;border:none;background:#fff;"></iframe>';
            } else if (ext === '.xlsx' || ext === '.xlsm' || ext === '.xls' || ext === '.docx') {
                var urlOffice = OD_API + '?accion=visor_office&ruta=' + encodeURIComponent(a.ruta);
                body.innerHTML = '<iframe src="' + urlOffice + '" style="width:100%;height:100%;border:none;background:#fff;"></iframe>';
            } else {
                body.innerHTML = '<div style="display:flex;align-items:center;justify-content:center;height:100%;color:#475569;font-size:13px;font-weight:600;">Cargando vista previa...</div>';
                fetch(OD_API + '?accion=preview&ruta=' + encodeURIComponent(a.ruta), { credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        if (res && res.mode === 'pdf') {
                            var pdfUrl = OD_API + '?accion=pdf_preview&ruta=' + encodeURIComponent(a.ruta);
                            body.innerHTML = '<iframe src="' + pdfUrl + '" style="width:100%;height:100%;border:none;background:#fff;"></iframe>';
                        } else if (res && res.previewUrl) {
                            body.innerHTML = '<div style="width:100%;height:100%;overflow:hidden;background:#fff;"><iframe src="' + odEsc(res.previewUrl) + '" style="width:100%;height:calc(100% + 48px);margin-top:-48px;border:none;background:#fff;" allowfullscreen></iframe></div>';
                        } else if (a.webUrl) {
                            body.innerHTML = '<div style="display:flex;flex-direction:column;align-items:center;justify-content:center;height:100%;gap:14px;padding:24px;text-align:center;">' +
                                '<div style="font-size:14px;font-weight:700;color:#0f172a;">Vista previa en navegador</div>' +
                                '<div style="font-size:12.5px;color:#64748b;max-width:440px;">Este documento (' + odEsc(ext || 'archivo') + ') se abre directamente en una pestaña para visualizarlo sin descargarlo.</div>' +
                                '<a href="' + odEsc(a.webUrl) + '" target="_blank" class="od-btn od-btn-primary" style="text-decoration:none;">Abrir documento ↗</a>' +
                            '</div>';
                        } else {
                            body.innerHTML = '<div style="display:flex;flex-direction:column;align-items:center;justify-content:center;height:100%;gap:12px;"><div style="color:#475569;">No hay visor web disponible para este formato.</div><a href="' + urlDesc + '" class="od-btn od-btn-primary">Descargar archivo</a></div>';
                        }
                    })
                    .catch(function () {
                        body.innerHTML = '<div style="display:flex;align-items:center;justify-content:center;height:100%;color:#dc2626;">No se pudo cargar la vista previa.</div>';
                    });
            }

            restaurarVistaPreviaOD();
            modal.style.display = 'flex';
        }

        var _odPreviewMax = false;
        var _odPreviewMin = false;

        function aplicarEstadoVentanaOD() {
            var modal = document.getElementById('odPreviewModal');
            var box = document.getElementById('odPreviewBox');
            var body = document.getElementById('odPreviewBody');
            var btnMax = document.getElementById('odPreviewMaxBtn');
            var btnMin = document.getElementById('odPreviewMinBtn');
            if (!modal || !box || !body) return;

            if (_odPreviewMin) {
                modal.style.background = 'transparent';
                modal.style.pointerEvents = 'none';
                modal.style.padding = '0';
                modal.style.alignItems = 'flex-end';
                modal.style.justifyContent = 'flex-end';
                box.style.pointerEvents = 'auto';
                box.style.width = '380px';
                box.style.maxWidth = 'calc(100vw - 32px)';
                box.style.height = 'auto';
                box.style.margin = '0 24px 18px 0';
                box.style.borderRadius = '12px';
                body.style.display = 'none';
                if (btnMin) btnMin.title = 'Restaurar';
                if (btnMax) btnMax.style.display = 'none';
            } else {
                modal.style.background = 'rgba(11,37,69,.58)';
                modal.style.pointerEvents = 'auto';
                modal.style.alignItems = 'center';
                modal.style.justifyContent = 'center';
                box.style.width = '100%';
                box.style.margin = '0';
                body.style.display = 'block';
                if (btnMin) btnMin.title = 'Minimizar';
                if (btnMax) btnMax.style.display = 'inline-flex';
                if (_odPreviewMax) {
                    modal.style.padding = '0';
                    box.style.maxWidth = '100vw';
                    box.style.height = '100vh';
                    box.style.borderRadius = '0';
                    if (btnMax) { btnMax.title = 'Restaurar tamaño'; btnMax.innerHTML = '❐'; }
                } else {
                    modal.style.padding = '20px';
                    box.style.maxWidth = '1040px';
                    box.style.height = '86vh';
                    box.style.borderRadius = '14px';
                    if (btnMax) { btnMax.title = 'Maximizar'; btnMax.innerHTML = '□'; }
                }
            }
        }

        function restaurarVistaPreviaOD() {
            _odPreviewMin = false;
            _odPreviewMax = false;
            aplicarEstadoVentanaOD();
        }

        function minimizarVistaPreviaOD() {
            _odPreviewMin = !_odPreviewMin;
            aplicarEstadoVentanaOD();
        }

        function toggleMaximizarVistaPreviaOD() {
            _odPreviewMin = false;
            _odPreviewMax = !_odPreviewMax;
            aplicarEstadoVentanaOD();
        }

        function cerrarVistaPreviaOD() {
            var modal = document.getElementById('odPreviewModal');
            var body = document.getElementById('odPreviewBody');
            _odPreviewMin = false;
            _odPreviewMax = false;
            if (body) body.innerHTML = '';
            if (modal) modal.style.display = 'none';
        }

        cargarEstadoInicial();
    </script>

    <div id="odPreviewModal" style="display:none;position:fixed;inset:0;background:rgba(11,37,69,.58);z-index:10050;align-items:center;justify-content:center;padding:20px;" onclick="if(event.target===this && !_odPreviewMin)cerrarVistaPreviaOD();">
        <div id="odPreviewBox" style="width:100%;max-width:1040px;height:86vh;background:#ffffff;border-radius:14px;overflow:hidden;display:flex;flex-direction:column;box-shadow:0 24px 60px rgba(15,23,42,.35);">
            <div style="background:#0f4c81;color:#ffffff;padding:11px 16px;display:flex;align-items:center;justify-content:space-between;gap:12px;">
                <div id="odPreviewTitle" style="font-size:13.5px;font-weight:700;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;cursor:pointer;" onclick="if(_odPreviewMin)minimizarVistaPreviaOD();">Vista previa</div>
                <div style="display:flex;align-items:center;gap:7px;flex-shrink:0;">
                    <a id="odPreviewWebLink" href="#" target="_blank" style="display:none;align-items:center;padding:6px 13px;border-radius:9999px;background:rgba(255,255,255,.16);color:#ffffff;font-size:12px;font-weight:700;text-decoration:none;white-space:nowrap;">Abrir en pestaña ↗</a>
                    <a id="odPreviewDownLink" href="#" style="display:inline-flex;align-items:center;padding:6px 13px;border-radius:9999px;background:#ffffff;color:#0f4c81;font-size:12px;font-weight:700;text-decoration:none;white-space:nowrap;">Descargar</a>
                    <span id="odPreviewMinBtn" role="button" tabindex="0" title="Minimizar" onclick="minimizarVistaPreviaOD()" style="width:30px;height:30px;border-radius:9999px;background:rgba(255,255,255,.18);border:1px solid rgba(255,255,255,.28);color:#ffffff;font-size:14px;font-weight:800;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;user-select:none;">−</span>
                    <span id="odPreviewMaxBtn" role="button" tabindex="0" title="Maximizar" onclick="toggleMaximizarVistaPreviaOD()" style="width:30px;height:30px;border-radius:9999px;background:rgba(255,255,255,.18);border:1px solid rgba(255,255,255,.28);color:#ffffff;font-size:13px;font-weight:800;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;user-select:none;">□</span>
                    <span role="button" tabindex="0" title="Cerrar" onclick="cerrarVistaPreviaOD()" style="width:30px;height:30px;border-radius:9999px;background:rgba(255,255,255,.18);border:1px solid rgba(255,255,255,.28);color:#ffffff;font-size:13px;font-weight:800;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;user-select:none;">✕</span>
                </div>
            </div>
            <div id="odPreviewBody" style="flex:1;overflow:hidden;background:#f8fafc;"></div>
        </div>
    </div>
</asp:Content>
