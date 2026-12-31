(function (window, $) {
    'use strict';

    if (!$) return;

    var config = {};
    var isChecking = false;
    var isSubmitting = false;
    var clockTimer = null;

    function escapeHtml(text) {
        return String(text == null ? '' : text)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function getToken() {
        return $('#asistenciaAntiForgery input[name="__RequestVerificationToken"]').val()
            || $('input[name="__RequestVerificationToken"]').first().val()
            || '';
    }

    function getPostponeKey(data) {
        if (!data || !data.usuarioId || !data.fecha || !data.sesionAlertaId) return null;
        return 'crm_asistencia_pospuesta_' + data.usuarioId + '_' + data.fecha + '_' + data.sesionAlertaId;
    }

    function isPostponed(data) {
        try {
            var key = getPostponeKey(data);
            return !!(key && window.sessionStorage && window.sessionStorage.getItem(key) === '1');
        } catch (e) {
            return false;
        }
    }

    function markPostponed(data) {
        try {
            var key = getPostponeKey(data);
            if (key && window.sessionStorage) {
                window.sessionStorage.setItem(key, '1');
            }
        } catch (e) { }
    }

    function clearPostponed(data) {
        try {
            var key = getPostponeKey(data);
            if (key && window.sessionStorage) {
                window.sessionStorage.removeItem(key);
            }
        } catch (e) { }
    }

    function updatePendingIndicator(entradaPendiente) {
        var $btn = $('#btnAsistencia');
        var $dot = $('#asistenciaPendingDot');
        if ($btn.length) {
            $btn.toggleClass('has-pending-entry', !!entradaPendiente);
            if (entradaPendiente) {
                $btn.attr('title', 'Control de asistencia — Entrada pendiente por registrar');
            } else {
                $btn.attr('title', 'Control de asistencia');
            }
        }
        if ($dot.length) {
            $dot.toggle(!!entradaPendiente);
        }
    }

    function parseServerClockMs(horaActual) {
        if (!horaActual) return null;
        var parts = String(horaActual).split(':');
        if (parts.length < 2) return null;
        var h = parseInt(parts[0], 10) || 0;
        var m = parseInt(parts[1], 10) || 0;
        var s = parseInt(parts[2] || '0', 10) || 0;
        var now = new Date();
        return new Date(now.getFullYear(), now.getMonth(), now.getDate(), h, m, s).getTime() - now.getTime();
    }

    function formatClockFromOffset(offsetMs) {
        var d = new Date(Date.now() + (offsetMs || 0));
        var pad = function (n) { return n < 10 ? '0' + n : String(n); };
        return pad(d.getHours()) + ':' + pad(d.getMinutes()) + ':' + pad(d.getSeconds());
    }

    function stopModalClock() {
        if (clockTimer) {
            window.clearInterval(clockTimer);
            clockTimer = null;
        }
    }

    function handleUnauthorized(msg) {
        var texto = msg || 'Tu sesión ha expirado. Vuelve a iniciar sesión.';
        if (window.Swal) {
            window.Swal.fire({
                icon: 'warning',
                title: 'Sesión expirada',
                text: texto,
                confirmButtonText: 'Ir al ingreso',
                confirmButtonColor: '#0e6687',
                allowOutsideClick: false
            }).then(function () {
                if (config.loginUrl) window.top.location.href = config.loginUrl;
            });
        } else if (config.loginUrl) {
            window.top.location.href = config.loginUrl;
        }
    }

    function showConsultError(message) {
        if (!window.Swal) return;
        window.Swal.fire({
            icon: 'warning',
            title: 'No se pudo verificar tu asistencia',
            text: message || 'Ocurrió un problema de conexión al consultar tu estado de entrada. No se realizó ninguna marcación automática.',
            showCancelButton: true,
            confirmButtonText: 'Reintentar',
            cancelButtonText: 'Cerrar',
            confirmButtonColor: '#0e6687'
        }).then(function (result) {
            if (result.isConfirmed) {
                verificarEstado(true);
            }
        });
    }

    function enviarEntrada(data, observacion) {
        if (isSubmitting) return;
        isSubmitting = true;

        $.ajax({
            url: config.registrarUrl,
            type: 'POST',
            dataType: 'json',
            data: {
                __RequestVerificationToken: getToken(),
                tipoMarcacion: 'Entrada',
                observacion: observacion || ''
            },
            success: function (res) {
                if (res && res.sessionExpired) {
                    handleUnauthorized(res.message);
                    return;
                }
                if (res && res.success) {
                    clearPostponed(data);
                    updatePendingIndicator(false);
                    if (typeof window.consultarEstadoAsistencia === 'function') {
                        window.consultarEstadoAsistencia();
                    }
                    if (window.Swal) {
                        window.Swal.fire({
                            icon: 'success',
                            title: 'Entrada registrada',
                            text: res.message || 'Tu hora de entrada fue registrada correctamente.',
                            confirmButtonText: 'Aceptar',
                            confirmButtonColor: '#16a34a'
                        });
                    }
                } else {
                    if (window.Swal) {
                        window.Swal.fire({
                            icon: 'error',
                            title: 'No se pudo registrar la entrada',
                            text: (res && res.message) || 'El servidor rechazó la marcación.',
                            showCancelButton: true,
                            confirmButtonText: 'Reintentar',
                            cancelButtonText: 'Cerrar',
                            confirmButtonColor: '#0e6687'
                        }).then(function (r) {
                            if (r.isConfirmed) verificarEstado(true);
                        });
                    }
                }
            },
            error: function (xhr) {
                if (xhr && xhr.status === 401) {
                    handleUnauthorized(xhr.responseJSON && xhr.responseJSON.message);
                    return;
                }
                var errMsg = (xhr && xhr.responseJSON && xhr.responseJSON.message)
                    || (xhr && xhr.status === 403 ? 'No tienes autorización o tu token de seguridad expiró. Recarga la página e intenta nuevamente.' : 'Error de conexión al registrar tu entrada.');
                if (window.Swal) {
                    window.Swal.fire({
                        icon: 'error',
                        title: 'Error al registrar entrada',
                        text: errMsg,
                        showCancelButton: true,
                        confirmButtonText: 'Reintentar',
                        cancelButtonText: 'Cerrar',
                        confirmButtonColor: '#0e6687'
                    }).then(function (r) {
                        if (r.isConfirmed) verificarEstado(true);
                    });
                }
            },
            complete: function () {
                isSubmitting = false;
            }
        });
    }

    function confirmarYEnviarEntrada(data, observacion) {
        if (!window.Swal) return;
        window.Swal.fire({
            icon: 'question',
            title: 'Confirmar marcación de entrada',
            html: '<p style="margin:0;color:#334155;">¿Confirmas registrar tu <strong>hora de entrada</strong> para hoy?</p>'
                + '<p style="margin:8px 0 0;font-size:.86rem;color:#64748b;">Hora Ecuador actual: <strong id="asisConfirmClock">' + escapeHtml(data.horaActual || '--:--:--') + '</strong></p>',
            showCancelButton: true,
            confirmButtonText: 'Confirmar entrada',
            cancelButtonText: 'Volver',
            confirmButtonColor: '#16a34a',
            cancelButtonColor: '#64748b',
            allowOutsideClick: false
        }).then(function (result) {
            if (result.isConfirmed) {
                enviarEntrada(data, observacion);
            } else if (result.dismiss === window.Swal.DismissReason.cancel) {
                mostrarAlertaEntrada(data);
            }
        });
    }

    function mostrarAlertaEntrada(data) {
        if (!window.Swal || !data || data.entradaPendiente !== true) return;

        var offsetMs = parseServerClockMs(data.horaActual);
        var html = ''
            + '<div style="text-align:left;">'
            + '  <p style="margin:0 0 14px;color:#334155;font-size:0.95rem;line-height:1.5;">'
            + '    Aún no has registrado tu hora de entrada de hoy. Por favor, confirma tu llegada para iniciar el registro de tu jornada laboral.'
            + '  </p>'
            + '  <div style="background:#f8fafc;border:1px solid #dbe5ef;border-radius:12px;padding:14px;display:grid;gap:8px;margin-bottom:14px;">'
            + '    <div style="display:flex;justify-content:space-between;gap:12px;font-size:0.86rem;">'
            + '      <span style="color:#64748b;font-weight:600;">Fecha</span>'
            + '      <strong style="color:#0f172a;text-align:right;">' + escapeHtml(data.fechaTexto || data.fecha) + '</strong>'
            + '    </div>'
            + '    <div style="display:flex;justify-content:space-between;gap:12px;font-size:0.86rem;">'
            + '      <span style="color:#64748b;font-weight:600;">Hora actual (Ecuador)</span>'
            + '      <strong id="asisLoginClock" style="color:#0e6687;font-variant-numeric:tabular-nums;">' + escapeHtml(data.horaActual || '--:--:--') + '</strong>'
            + '    </div>'
            + '    <div style="display:flex;justify-content:space-between;gap:12px;font-size:0.86rem;">'
            + '      <span style="color:#64748b;font-weight:600;">Horario programado</span>'
            + '      <strong style="color:#0f172a;text-align:right;">' + escapeHtml(data.horarioProgramado || 'No configurado') + '</strong>'
            + '    </div>'
            + '    <div style="display:flex;justify-content:space-between;gap:12px;align-items:center;font-size:0.86rem;">'
            + '      <span style="color:#64748b;font-weight:600;">Estado</span>'
            + '      <span style="display:inline-block;padding:2px 10px;border-radius:999px;background:#fef3c7;color:#92400e;font-size:0.78rem;font-weight:700;">Sin entrada registrada</span>'
            + '    </div>'
            + '  </div>'
            + '  <div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:10px 12px;">'
            + '    <label style="display:flex;align-items:center;gap:8px;font-size:0.82rem;font-weight:600;color:#334155;margin:0;cursor:pointer;">'
            + '      <input type="checkbox" id="asisLoginObsChk" />'
            + '      <span>Agregar observación de llegada (opcional)</span>'
            + '    </label>'
            + '    <textarea id="asisLoginObsTxt" rows="2" placeholder="Motivo u observación para RRHH" style="display:none;width:100%;margin-top:8px;padding:8px 10px;border:1px solid #cbd5e1;border-radius:8px;font-size:0.85rem;resize:none;box-sizing:border-box;"></textarea>'
            + '  </div>'
            + '</div>';

        window.Swal.fire({
            icon: 'info',
            title: '¡Buenos días! Registra tu asistencia.',
            html: html,
            width: 500,
            showCancelButton: true,
            confirmButtonText: 'Timbrar entrada ahora',
            cancelButtonText: 'Recordarme después',
            confirmButtonColor: '#0e6687',
            cancelButtonColor: '#64748b',
            focusConfirm: true,
            allowOutsideClick: false,
            allowEscapeKey: true,
            didOpen: function () {
                stopModalClock();
                if (offsetMs !== null) {
                    clockTimer = window.setInterval(function () {
                        var el = document.getElementById('asisLoginClock');
                        if (el) el.textContent = formatClockFromOffset(offsetMs);
                    }, 1000);
                }
                $('#asisLoginObsChk').on('change', function () {
                    var checked = $(this).is(':checked');
                    $('#asisLoginObsTxt').toggle(checked);
                    if (!checked) $('#asisLoginObsTxt').val('');
                });
            },
            willClose: function () {
                stopModalClock();
            },
            preConfirm: function () {
                var usaObs = $('#asisLoginObsChk').is(':checked');
                var obs = usaObs ? ($('#asisLoginObsTxt').val() || '').trim() : '';
                if (usaObs && !obs) {
                    window.Swal.showValidationMessage('Ingresa la observación o desmarca la casilla.');
                    return false;
                }
                return obs;
            }
        }).then(function (result) {
            if (result.isConfirmed) {
                confirmarYEnviarEntrada(data, result.value || '');
            } else {
                markPostponed(data);
                updatePendingIndicator(true);
            }
        });
    }

    function verificarEstado(forzarMostrar) {
        if (isChecking || !config.estadoUrl) return;
        if (window.self !== window.top && !config.permitirEnIframe) return;

        isChecking = true;
        $.ajax({
            url: config.estadoUrl,
            type: 'GET',
            dataType: 'json',
            cache: false,
            success: function (data) {
                if (!data || typeof data !== 'object') {
                    showConsultError('La respuesta del servidor no tiene el formato esperado.');
                    return;
                }
                if (data.sessionExpired) {
                    handleUnauthorized(data.message);
                    return;
                }
                if (data.error) {
                    showConsultError(data.message);
                    return;
                }

                if (typeof config.onEstadoActualizado === 'function') {
                    config.onEstadoActualizado(data);
                }

                updatePendingIndicator(data.entradaPendiente === true);

                if (data.entradaPendiente !== true) {
                    clearPostponed(data);
                    return;
                }

                if (!forzarMostrar && isPostponed(data)) {
                    return;
                }

                mostrarAlertaEntrada(data);
            },
            error: function (xhr) {
                if (xhr && xhr.status === 401) {
                    handleUnauthorized(xhr.responseJSON && xhr.responseJSON.message);
                    return;
                }
                showConsultError('No se pudo conectar con el servicio de asistencia para validar tu entrada.');
            },
            complete: function () {
                isChecking = false;
            }
        });
    }

    window.AsistenciaAlertaInicio = {
        init: function (opts) {
            config = $.extend({}, opts || {});
            $(function () {
                verificarEstado(false);
            });
        },
        verificar: function (forzarMostrar) {
            verificarEstado(!!forzarMostrar);
        },
        actualizarIndicador: updatePendingIndicator
    };
})(window, window.jQuery);
