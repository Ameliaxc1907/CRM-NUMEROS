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
        .od-scope input[type="submit"] {
            background-image: none !important;
            box-shadow: none !important;
            text-shadow: none !important;
        }
        .od-scope input[type="text"] {
            width: 100%;
            box-sizing: border-box !important;
            background-color: #ffffff !important;
            background-image: none !important;
            box-shadow: none !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 10px !important;
            padding: 8px 12px !important;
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
        .od-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 8px 14px;
            border-radius: 10px;
            font-size: 13px;
            font-weight: 600;
            border: 1px solid #cbd5e1;
            background: #ffffff;
            color: #0f172a;
            cursor: pointer;
            text-decoration: none;
            transition: background 0.15s ease, border-color 0.15s ease;
        }
        .od-btn:hover { background: #f8fafc; border-color: #94a3b8; }
        .od-btn-primary {
            background: #0f4c81 !important;
            border-color: #0f4c81 !important;
            color: #ffffff !important;
        }
        .od-btn-primary:hover { background: #0c3d68 !important; }
        .od-btn-danger { color: #dc2626 !important; border-color: #fecaca !important; }
        .od-btn-danger:hover { background: #fef2f2 !important; }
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
                    <span>☁️ OneDrive Legal</span>
                    <span id="odStatusBadge" class="od-badge off">Verificando...</span>
                </h1>
                <p>Acceso en tiempo real exclusivamente a la carpeta <strong id="odRaizLabel">/LEGAL</strong> en OneDrive (0 MB en el servidor).</p>
            </div>
            <div class="od-actions">
                <button type="button" id="btnConectarOd" class="od-btn od-btn-primary" style="display:none;" onclick="vincularOneDriveLegal()">🔗 Conectar OneDrive</button>
                <button type="button" id="btnNuevaCarpetaOd" class="od-btn" style="display:none;" onclick="crearCarpetaOneDrive()">📁 Nueva carpeta</button>
                <button type="button" id="btnSubirOd" class="od-btn od-btn-primary" style="display:none;" onclick="document.getElementById('odFileInp').click()">＋ Subir archivos</button>
                <input type="file" id="odFileInp" multiple style="display:none;" onchange="subirArchivosOneDrive(this.files); this.value='';" />
                <button type="button" id="btnRefrescarOd" class="od-btn" onclick="cargarCarpeta(OD_STATE.rutaActual)">↻ Actualizar</button>
                <button type="button" id="btnDesconectarOd" class="od-btn od-btn-danger" style="display:none;" onclick="desconectarOneDrive()">Desvincular</button>
            </div>
        </div>

        <div class="od-card">
            <div class="od-toolbar">
                <div class="od-breadcrumb" id="odBreadcrumb">
                    <span class="od-crumb current">LEGAL</span>
                </div>
                <div class="od-search-box">
                    <input type="text" id="odBuscar" placeholder="Filtrar en esta carpeta..." oninput="filtrarTabla()" />
                </div>
            </div>
            <div id="odContenido">
                <div class="od-empty">Cargando conexión con OneDrive...</div>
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
            archivos: []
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
                raizLbl.textContent = '/' + res.raiz;
            }

            OD_STATE.conectado = !!(res && res.conectado);
            if (OD_STATE.conectado) {
                badge.className = 'od-badge ok';
                badge.textContent = res.correo ? ('Conectado · ' + res.correo) : 'Conectado';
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
                            '<p style="margin:0 0 12px;">La cuenta de OneDrive aún no está vinculada al CRM.</p>' +
                            '<button type="button" class="od-btn od-btn-primary" onclick="vincularOneDriveLegal()">🔗 Conectar OneDrive (' + odEsc(OD_STATE.raiz) + ')</button>' +
                            '</div>';
                    }
                })
                .catch(function () {
                    document.getElementById('odContenido').innerHTML = '<div class="od-empty">No se pudo verificar el estado de OneDrive.</div>';
                });
        }

        function cargarCarpeta(ruta) {
            OD_STATE.rutaActual = ruta || '';
            renderBreadcrumb();
            document.getElementById('odBuscar').value = '';
            document.getElementById('odContenido').innerHTML = '<div class="od-empty">Consultando OneDrive en tiempo real...</div>';

            fetch(OD_API + '?accion=listar&ruta=' + encodeURIComponent(OD_STATE.rutaActual), { credentials: 'same-origin' })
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

        function renderTabla() {
            var q = (document.getElementById('odBuscar').value || '').trim().toLowerCase();
            var carpetas = OD_STATE.carpetas.filter(function (c) { return !q || c.nombre.toLowerCase().indexOf(q) !== -1; });
            var archivos = OD_STATE.archivos.filter(function (a) { return !q || a.nombre.toLowerCase().indexOf(q) !== -1; });

            if (!carpetas.length && !archivos.length) {
                document.getElementById('odContenido').innerHTML = '<div class="od-empty">No hay carpetas ni archivos para mostrar aquí.</div>';
                return;
            }

            var html = '<table class="od-table"><thead><tr><th>Nombre</th><th>Modificado</th><th>Tamaño</th><th style="text-align:right;">Acciones</th></tr></thead><tbody>';
            carpetas.forEach(function (c) {
                var rEsc = c.ruta.replace(/'/g, "\\'");
                html += '<tr>' +
                    '<td><a class="od-item-link" href="javascript:void(0)" onclick="cargarCarpeta(\'' + rEsc + '\')">📁 ' + odEsc(c.nombre) + '</a></td>' +
                    '<td>' + odEsc(c.modificado) + '</td>' +
                    '<td>' + (c.hijos || 0) + ' elemento(s)</td>' +
                    '<td style="text-align:right;"><button type="button" class="od-btn" onclick="cargarCarpeta(\'' + rEsc + '\')">Abrir</button></td>' +
                    '</tr>';
            });
            archivos.forEach(function (a) {
                var urlDesc = OD_API + '?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
                var urlVer = OD_API + '?accion=descargar&inline=1&ruta=' + encodeURIComponent(a.ruta);
                var esPreview = (a.extension === '.pdf' || a.extension === '.png' || a.extension === '.jpg' || a.extension === '.jpeg');
                html += '<tr>' +
                    '<td><span class="od-item-link" style="cursor:default;">📄 ' + odEsc(a.nombre) + '</span></td>' +
                    '<td>' + odEsc(a.modificado) + '</td>' +
                    '<td>' + odEsc(a.tamanoTexto) + '</td>' +
                    '<td style="text-align:right; white-space:nowrap;">' +
                    (esPreview ? '<a class="od-btn" href="' + urlVer + '" target="_blank">Ver</a> ' : '') +
                    '<a class="od-btn" href="' + urlDesc + '">Descargar</a>' +
                    '</td></tr>';
            });
            html += '</tbody></table>';
            document.getElementById('odContenido').innerHTML = html;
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
                title: 'Nueva carpeta en OneDrive',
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

        cargarEstadoInicial();
    </script>
</asp:Content>
