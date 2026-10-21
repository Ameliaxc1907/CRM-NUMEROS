/**
 * firma-electronica-venta.js
 * Gestión client-side del panel de venta de Firma Electrónica y Solicitud Efact
 */
(function () {
    'use strict';

    function feGetEl(name) {
        if (!name) return null;
        var el = document.getElementById(name);
        if (el) return el;
        var suffix = name.indexOf('_') >= 0 ? name.split('_').pop() : name;
        return document.querySelector('[id$="' + suffix + '"]') || document.querySelector('[name$="' + suffix + '"]');
    }

    var feDocConfig = {
        'CedulaFrontal': {
            hfBase64: 'hfCedulaFrontalBase64',
            hfNombre: 'hfCedulaFrontalNombre',
            promptId: 'promptCedulaFrontal',
            prevId: 'prevCedulaFrontal',
            nameId: 'nameCedulaFrontal',
            sizeId: 'sizeCedulaFrontal',
            cardId: 'cardDocCedulaFrontal',
            esObligatorio: function (tipoSol) { return true; }
        },
        'CedulaPosterior': {
            hfBase64: 'hfCedulaPosteriorBase64',
            hfNombre: 'hfCedulaPosteriorNombre',
            promptId: 'promptCedulaPosterior',
            prevId: 'prevCedulaPosterior',
            nameId: 'nameCedulaPosterior',
            sizeId: 'sizeCedulaPosterior',
            cardId: 'cardDocCedulaPosterior',
            esObligatorio: function (tipoSol) { return true; }
        },
        'SelfieCedula': {
            hfBase64: 'hfSelfieCedulaBase64',
            hfNombre: 'hfSelfieCedulaNombre',
            promptId: 'promptSelfieCedula',
            prevId: 'prevSelfieCedula',
            nameId: 'nameSelfieCedula',
            sizeId: 'sizeSelfieCedula',
            cardId: 'cardDocSelfie',
            esObligatorio: function (tipoSol) { return true; }
        },
        'RucFile': {
            hfBase64: 'hfRucFileBase64',
            hfNombre: 'hfRucFileNombre',
            promptId: 'promptRucFile',
            prevId: 'prevRucFile',
            nameId: 'nameRucFile',
            sizeId: 'sizeRucFile',
            cardId: 'cardDocRuc',
            esObligatorio: function (tipoSol) { return tipoSol === 'NATURAL_RUC' || tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'Nombramiento': {
            hfBase64: 'hfNombramientoBase64',
            hfNombre: 'hfNombramientoNombre',
            promptId: 'promptNombramiento',
            prevId: 'prevNombramiento',
            nameId: 'nameNombramiento',
            sizeId: 'sizeNombramiento',
            cardId: 'cardDocNombramiento',
            esObligatorio: function (tipoSol) { return tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'Constitucion': {
            hfBase64: 'hfConstitucionBase64',
            hfNombre: 'hfConstitucionNombre',
            promptId: 'promptConstitucion',
            prevId: 'prevConstitucion',
            nameId: 'nameConstitucion',
            sizeId: 'sizeConstitucion',
            cardId: 'cardDocConstitucion',
            esObligatorio: function (tipoSol) { return tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'CedulaRepresentante': {
            hfBase64: 'hfCedulaRepresentanteBase64',
            hfNombre: 'hfCedulaRepresentanteNombre',
            promptId: 'promptCedulaRepresentante',
            prevId: 'prevCedulaRepresentante',
            nameId: 'nameCedulaRepresentante',
            sizeId: 'sizeCedulaRepresentante',
            cardId: 'cardDocCedulaRepresentante',
            esObligatorio: function (tipoSol) { return tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'Autorizacion': {
            hfBase64: 'hfAutorizacionBase64',
            hfNombre: 'hfAutorizacionNombre',
            promptId: 'promptAutorizacion',
            prevId: 'prevAutorizacion',
            nameId: 'nameAutorizacion',
            sizeId: 'sizeAutorizacion',
            cardId: 'cardDocAutorizacion',
            esObligatorio: function (tipoSol) { return tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'AceptacionNombramiento': {
            hfBase64: 'hfAceptacionNombramientoBase64',
            hfNombre: 'hfAceptacionNombramientoNombre',
            promptId: 'promptAceptacionNombramiento',
            prevId: 'prevAceptacionNombramiento',
            nameId: 'nameAceptacionNombramiento',
            sizeId: 'sizeAceptacionNombramiento',
            cardId: 'cardDocAceptacionNombramiento',
            esObligatorio: function (tipoSol) { return tipoSol === 'REPRESENTANTE_LEGAL'; }
        },
        'VideoAceptacion': {
            hfBase64: 'hfVideoAceptacionBase64',
            hfNombre: 'hfVideoAceptacionNombre',
            promptId: 'promptVideoAceptacion',
            prevId: 'prevVideoAceptacion',
            nameId: 'nameVideoAceptacion',
            sizeId: 'sizeVideoAceptacion',
            cardId: 'cardDocVideoAceptacion',
            esObligatorio: function (tipoSol) { return feEsTerceraEdad(); }
        },
        'ArchivoAdicional': {
            hfBase64: 'hfArchivoAdicionalBase64',
            hfNombre: 'hfArchivoAdicionalNombre',
            promptId: 'promptArchivoAdicional',
            prevId: 'prevArchivoAdicional',
            nameId: 'nameArchivoAdicional',
            sizeId: 'sizeArchivoAdicional',
            cardId: 'cardDocAdicional',
            esObligatorio: function (tipoSol) { return false; }
        }
    };

    function feEsTerceraEdad() {
        var fnEl = feGetEl('txtFechaNacimiento');
        var val = fnEl && fnEl.value ? fnEl.value.trim() : '';
        if (!val) {
            var fnMod = feGetEl('txtModFechaNac');
            if (fnMod && fnMod.value) val = fnMod.value.trim();
        }
        if (!val) return false;
        var parts = val.split('-');
        if (parts.length !== 3) parts = val.split('/');
        if (parts.length !== 3) return false;
        var y, m, d;
        if (parts[0].length === 4) {
            y = parseInt(parts[0], 10);
            m = parseInt(parts[1], 10) - 1;
            d = parseInt(parts[2], 10);
        } else if (parts[2].length === 4) {
            d = parseInt(parts[0], 10);
            m = parseInt(parts[1], 10) - 1;
            y = parseInt(parts[2], 10);
        } else {
            return false;
        }
        if (isNaN(y) || isNaN(m) || isNaN(d)) return false;
        var fechaNac = new Date(y, m, d);
        if (isNaN(fechaNac.getTime())) return false;
        var hoy = new Date();
        var edad = hoy.getFullYear() - fechaNac.getFullYear();
        var mDiff = hoy.getMonth() - fechaNac.getMonth();
        if (mDiff < 0 || (mDiff === 0 && hoy.getDate() < fechaNac.getDate())) {
            edad--;
        }
        return edad >= 65;
    }

    function feObtenerCamposFaltantesPaso1() {
        var tipoSolEl = feGetEl('hfSolicitanteTipo');
        var tipoSol = tipoSolEl ? (tipoSolEl.value || 'NATURAL_CEDULA') : 'NATURAL_CEDULA';
        var ddlDoc = feGetEl('ddlTipoDocumento');
        var tipoDoc = ddlDoc ? (ddlDoc.value || 'CEDULA') : 'CEDULA';
        var faltantes = [];

        var val = function (id) {
            var el = feGetEl(id);
            if (!el) return '';
            if (el.tagName === 'SELECT') {
                if (el.selectedIndex >= 0 && el.options && el.options[el.selectedIndex]) {
                    return (el.options[el.selectedIndex].value || '').trim();
                }
                return (el.value || '').trim();
            }
            return (el.value || '').trim();
        };

        var iden = val('txtNumeroIdentificacion');
        if (!iden || iden.length < 10) faltantes.push('Número de identificación');

        if (tipoDoc === 'CEDULA') {
            var dac = val('txtCodigoDactilar');
            if (!dac) faltantes.push('Código dactilar');
        }

        var divRuc = feGetEl('divRucSolicitante');
        var rucVisible = divRuc && (divRuc.style.display !== 'none') && (divRuc.offsetParent !== null);
        if (tipoSol === 'NATURAL_RUC' && rucVisible) {
            var rucSol = val('txtRucSolicitante');
            if (!rucSol || rucSol.length !== 13) faltantes.push('RUC del solicitante (13 dígitos)');
        }

        if (!val('txtNombres')) faltantes.push('Nombres');
        if (!val('txtApellidoP')) faltantes.push('Primer apellido');

        var fn = val('txtFechaNacimiento');
        if (!fn) faltantes.push('Fecha de nacimiento');

        var sexo = val('ddlSexo');
        if (!sexo) faltantes.push('Sexo');

        var cel = val('txtCelular');
        if (!cel || cel.length < 9) faltantes.push('Celular');

        var cor = val('txtCorreo');
        if (!cor || cor.indexOf('@') < 0 || cor.indexOf('.') < 0) faltantes.push('Correo electrónico');

        if (!val('ddlProvincia')) faltantes.push('Provincia');
        if (!val('ddlCanton')) faltantes.push('Cantón');

        var dir = val('txtDireccion');
        if (!dir || dir.length < 5) faltantes.push('Dirección domiciliaria');

        var pnlEmp = feGetEl('pnlDatosEmpresa');
        var empVisible = pnlEmp && (pnlEmp.style.display !== 'none') && (pnlEmp.offsetParent !== null);
        if (tipoSol === 'REPRESENTANTE_LEGAL' && empVisible) {
            var empRuc = val('txtEmpresaRuc');
            if (!empRuc || empRuc.length !== 13) faltantes.push('RUC de la empresa');
            if (!val('txtEmpresaRazonSocial')) faltantes.push('Razón social de la empresa');
            if (!val('txtEmpresaCargo')) faltantes.push('Cargo del representante');
            if (!val('txtIdentificacionRepresentante')) faltantes.push('Identificación del representante legal');
            if (!val('txtNombresRepresentante')) faltantes.push('Nombres del representante legal');
            if (!val('txtApellidosRepresentante')) faltantes.push('Apellidos del representante legal');
        }

        return faltantes;
    }

    function feActualizarBannerPendientes() {
        var pnlIncompleto = feGetEl('pnlAvisoIncompleto');
        var pnlCompleto = feGetEl('pnlAvisoCompleto');
        var details = document.getElementById('feAvisoIncompletoDetails') || (pnlIncompleto ? pnlIncompleto.querySelector('.fe-notice-details') : null);
        var faltantes = feObtenerCamposFaltantesPaso1();

        if (faltantes.length > 0) {
            if (pnlIncompleto) pnlIncompleto.style.setProperty('display', 'flex', 'important');
            if (pnlCompleto) pnlCompleto.style.setProperty('display', 'none', 'important');
            if (details) {
                var badges = faltantes.map(function (f) {
                    return '<span class="fe-missing-badge">' + f + '</span>';
                }).join(' ');
                details.innerHTML = 'Campos obligatorios pendientes: ' + badges;
            }
        } else {
            if (pnlIncompleto) pnlIncompleto.style.setProperty('display', 'none', 'important');
            if (pnlCompleto) pnlCompleto.style.setProperty('display', 'flex', 'important');
            if (details) {
                details.innerHTML = '';
            }
        }
    }

    function feResaltarCamposPendientes(focusFirst) {
        var tipoSolEl = feGetEl('hfSolicitanteTipo');
        var tipoSol = tipoSolEl ? (tipoSolEl.value || 'NATURAL_CEDULA') : 'NATURAL_CEDULA';
        var ddlDoc = feGetEl('ddlTipoDocumento');
        var tipoDoc = ddlDoc ? ddlDoc.value : 'CEDULA';
        var firstPendingInp = null;

        var highlight = function (inputId, isMandatory) {
            var inp = feGetEl(inputId);
            if (!inp) return;
            var fg = inp.closest ? inp.closest('.fe-field-group') : null;
            var ig = inp.closest ? inp.closest('.fe-input-group') : null;
            var val = (inp.value || '').trim();
            if (isMandatory && val === '') {
                if (fg) fg.classList.add('fe-field-pending');
                if (ig) {
                    ig.style.setProperty('border', '2px solid #f59e0b', 'important');
                    ig.style.setProperty('background-color', '#fffbeb', 'important');
                    ig.style.setProperty('box-shadow', '0 0 0 3px rgba(245, 158, 11, 0.35)', 'important');
                }
                var pre = fg ? fg.querySelector('.fe-input-prefix') : null;
                if (pre) {
                    pre.style.setProperty('background-color', '#fffbeb', 'important');
                    pre.style.setProperty('color', '#d97706', 'important');
                }
                inp.style.setProperty('background-color', '#fffbeb', 'important');
                if (!firstPendingInp) {
                    firstPendingInp = inp;
                }
            } else {
                if (fg) fg.classList.remove('fe-field-pending');
                if (ig) {
                    ig.style.removeProperty('border');
                    ig.style.removeProperty('background-color');
                    ig.style.removeProperty('box-shadow');
                }
                var pre = fg ? fg.querySelector('.fe-input-prefix') : null;
                if (pre) {
                    pre.style.removeProperty('background-color');
                    pre.style.removeProperty('color');
                }
                inp.style.removeProperty('background-color');
            }
        };

        highlight('txtNumeroIdentificacion', true);
        highlight('txtCodigoDactilar', tipoDoc === 'CEDULA');
        highlight('txtRucSolicitante', tipoSol === 'NATURAL_RUC');
        highlight('txtNombres', true);
        highlight('txtApellidoP', true);
        highlight('txtFechaNacimiento', true);
        highlight('ddlSexo', true);
        highlight('txtCelular', true);
        highlight('txtCorreo', true);
        highlight('ddlProvincia', true);
        highlight('ddlCanton', true);
        highlight('txtDireccion', true);

        var esRep = (tipoSol === 'REPRESENTANTE_LEGAL');
        highlight('txtEmpresaRuc', esRep);
        highlight('txtEmpresaRazonSocial', esRep);
        highlight('txtEmpresaCargo', esRep);

        highlight('txtModIdentificacion', true);
        highlight('txtModCodigoDactilar', tipoDoc === 'CEDULA');
        highlight('txtModRucSol', tipoSol === 'NATURAL_RUC');
        highlight('txtModNombres', true);
        highlight('txtModApellidoP', true);
        highlight('txtModFechaNac', true);
        highlight('ddlModSexo', true);
        highlight('txtModCelular', true);
        highlight('txtModCorreo', true);
        highlight('ddlModProvincia', true);
        highlight('ddlModCanton', true);
        highlight('txtModDireccion', true);
        highlight('txtModEmpRuc', esRep);
        highlight('txtModEmpRazon', esRep);
        highlight('txtModEmpCargo', esRep);

        if (focusFirst && firstPendingInp) {
            try {
                firstPendingInp.scrollIntoView({ behavior: 'smooth', block: 'center' });
                firstPendingInp.focus();
            } catch (e) {
                firstPendingInp.focus();
            }
        }
    }

    function feValidarCamposPaso1(mostrarAlerta) {
        var faltantes = feObtenerCamposFaltantesPaso1();
        feActualizarBannerPendientes();
        if (faltantes.length > 0) {
            feResaltarCamposPendientes(true);
            if (mostrarAlerta) {
                alert('Para poder pasar a siguiente, debe llenar los campos obligatorios faltantes:\n\n• ' + faltantes.join('\n• '));
            }
            return false;
        }
        feResaltarCamposPendientes(false);
        return true;
    }

    function feCambiarPaso(paso) {
        var p1 = feGetEl('fePaso1Container');
        var p2 = feGetEl('fePaso2Container');
        var tab1 = feGetEl('feStepTab1');
        var tab2 = feGetEl('feStepTab2');
        var hfPaso = feGetEl('hfPasoActivo');

        if (paso === 2) {
            if (p1) p1.style.setProperty('display', 'none', 'important');
            if (p2) p2.style.setProperty('display', 'block', 'important');
            if (tab1) tab1.classList.remove('fe-step-nav-active');
            if (tab2) tab2.classList.add('fe-step-nav-active');
            if (hfPaso) hfPaso.value = '2';
            try { feActualizarVisibilidadRucDoc(); } catch (e) { }
            try { feRestaurarPrevisualizacionesExistentes(); } catch (e) { }
            try { feVerificarEstadoDocsEfact(false); } catch (e) { }
        } else {
            if (p1) p1.style.setProperty('display', 'block', 'important');
            if (p2) p2.style.setProperty('display', 'none', 'important');
            if (tab1) tab1.classList.add('fe-step-nav-active');
            if (tab2) tab2.classList.remove('fe-step-nav-active');
            if (hfPaso) hfPaso.value = '1';
        }
    }

    function feAvanzarASolicitudEfact() {
        if (!feValidarCamposPaso1(true)) {
            return false;
        }
        feCambiarPaso(2);
        try {
            var step2 = feGetEl('fePaso2Container') || feGetEl('pnlFirmaConfig');
            if (step2) {
                step2.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }
        } catch (e) { }
        return false;
    }

    function feNavegarAPaso(paso) {
        if (paso === 2) {
            if (!feValidarCamposPaso1(true)) {
                return false;
            }
        }
        feCambiarPaso(paso);
        return false;
    }

    function feActualizarVisibilidadRucDoc() {
        var tipoSolEl = feGetEl('hfSolicitanteTipo');
        var tipoSol = tipoSolEl ? tipoSolEl.value : 'NATURAL_CEDULA';
        var cardRuc = feGetEl('cardDocRuc');
        var cardNom = feGetEl('cardDocNombramiento');
        var cardCon = feGetEl('cardDocConstitucion');
        var cardCedRep = feGetEl('cardDocCedulaRepresentante');
        var cardAut = feGetEl('cardDocAutorizacion');
        var cardAcep = feGetEl('cardDocAceptacionNombramiento');
        var cardVideo = feGetEl('cardDocVideoAceptacion');
        var badgeModo = feGetEl('feBadgeModoSolicitante');
        var alertModo = feGetEl('feAlertaModoDocs');

        var socDisplay = (tipoSol === 'REPRESENTANTE_LEGAL') ? 'flex' : 'none';
        if (cardNom) cardNom.style.setProperty('display', socDisplay, 'important');
        if (cardCon) cardCon.style.setProperty('display', socDisplay, 'important');
        if (cardCedRep) cardCedRep.style.setProperty('display', socDisplay, 'important');
        if (cardAut) cardAut.style.setProperty('display', socDisplay, 'important');
        if (cardAcep) cardAcep.style.setProperty('display', socDisplay, 'important');

        var es3raEdad = feEsTerceraEdad();
        if (cardVideo) {
            var hfVid = feGetEl('hfVideoAceptacionBase64');
            var tieneVideo = hfVid && hfVid.value && hfVid.value.trim() !== '';
            cardVideo.style.setProperty('display', (es3raEdad || tieneVideo) ? 'flex' : 'none', 'important');
        }

        var notice3ra = document.getElementById('feNoticeTerceraEdad') || feGetEl('feNoticeTerceraEdad');
        if (notice3ra) {
            notice3ra.style.display = es3raEdad ? 'block' : 'none';
        }

        if (tipoSol === 'NATURAL_RUC') {
            if (cardRuc) cardRuc.style.setProperty('display', 'flex', 'important');
            if (badgeModo) badgeModo.innerText = 'Persona Natural con RUC';
            if (alertModo) alertModo.innerHTML = '<i class="fa fa-info-circle fe-alert-icon"></i><div class="fe-alert-text"><strong>Modalidad con RUC:</strong> Se requiere adjuntar la <strong>Copia de RUC</strong> en formato PDF además de los requisitos biométricos' + (es3raEdad ? ' y el <strong>Video de aceptación</strong> por tercera edad.' : '.') + '</div>';
        } else if (tipoSol === 'REPRESENTANTE_LEGAL') {
            if (cardRuc) cardRuc.style.setProperty('display', 'flex', 'important');
            if (badgeModo) badgeModo.innerText = 'Representante Legal (Sociedad)';
            if (alertModo) alertModo.innerHTML = '<i class="fa fa-info-circle fe-alert-icon"></i><div class="fe-alert-text"><strong>Modalidad Representante Legal:</strong> Adjunte Copia de RUC, Nombramiento, Constitución, ID del Representante, Autorización y Aceptación de Nombramiento' + (es3raEdad ? ', más el <strong>Video de aceptación</strong> por tercera edad.' : '.') + '</div>';
        } else {
            if (cardRuc) cardRuc.style.setProperty('display', 'none', 'important');
            if (badgeModo) badgeModo.innerText = 'Persona Natural (Cédula)';
            if (alertModo) alertModo.innerHTML = '<i class="fa fa-info-circle fe-alert-icon"></i><div class="fe-alert-text"><strong>Modalidad Cédula:</strong> Solo se requieren los documentos de identidad y selfie biométrica' + (es3raEdad ? ' y el <strong>Video de aceptación</strong> por tercera edad.' : '. <em>No se exige Copia de RUC.</em>') + '</div>';
        }
    }

    function feSeleccionarArchivo(tipo) {
        var inp = feGetEl('feFileInp_' + tipo);
        if (inp) inp.click();
    }

    function feHandleFileSelect(inputElement, tipo) {
        if (!inputElement || !inputElement.files || inputElement.files.length === 0) return;
        feProcessFile(inputElement.files[0], tipo);
    }

    function feProcessFile(file, tipo) {
        if (!file) return;
        if (file.size > 10 * 1024 * 1024) {
            alert('El archivo "' + file.name + '" supera el tamaño máximo permitido de 10 MB.');
            return;
        }

        var cfg = feDocConfig[tipo];
        if (!cfg) return;

        var reader = new FileReader();
        reader.onload = function (e) {
            var fullUrl = e.target.result;
            var pureBase64 = fullUrl.indexOf(',') >= 0 ? fullUrl.split(',')[1] : fullUrl;
            pureBase64 = pureBase64.replace(/\s+/g, '');

            var hfB = feGetEl(cfg.hfBase64);
            var hfN = feGetEl(cfg.hfNombre);
            if (hfB) hfB.value = pureBase64;
            if (hfN) hfN.value = file.name;

            feActualizarCardUi(tipo, file.name, file.size);

            var card = feGetEl(cfg.cardId);
            if (card) card.classList.remove('fe-doc-card-pending');
        };
        reader.onerror = function () {
            alert('Error al leer o procesar el archivo "' + file.name + '". Intente nuevamente.');
        };
        reader.readAsDataURL(file);
    }

    function feQuitarArchivo(tipo) {
        var cfg = feDocConfig[tipo];
        if (!cfg) return;

        var hfB = feGetEl(cfg.hfBase64);
        var hfN = feGetEl(cfg.hfNombre);
        if (hfB) hfB.value = '';
        if (hfN) hfN.value = '';

        var inp = feGetEl('feFileInp_' + tipo);
        if (inp) inp.value = '';

        feRestaurarCardUi(tipo);
    }

    function feActualizarCardUi(tipo, nombre, tamano) {
        var cfg = feDocConfig[tipo];
        if (!cfg) return;

        var promptEl = feGetEl(cfg.promptId);
        var prevEl = feGetEl(cfg.prevId);
        var nameEl = feGetEl(cfg.nameId);
        var sizeEl = feGetEl(cfg.sizeId);

        if (promptEl) promptEl.style.display = 'none';
        if (prevEl) prevEl.style.display = 'flex';
        if (nameEl) nameEl.innerText = nombre || 'Archivo cargado';
        if (sizeEl) sizeEl.innerText = feFormatearTamano(tamano);
    }

    function feRestaurarCardUi(tipo) {
        var cfg = feDocConfig[tipo];
        if (!cfg) return;

        var promptEl = feGetEl(cfg.promptId);
        var prevEl = feGetEl(cfg.prevId);

        if (promptEl) promptEl.style.display = 'flex';
        if (prevEl) prevEl.style.display = 'none';
    }

    function feFormatearTamano(bytes) {
        if (!bytes || bytes <= 0) return '';
        if (bytes < 1024) return bytes + ' B';
        if (bytes < 1024 * 1024) return (bytes / 1024).toFixed(1) + ' KB';
        return (bytes / (1024 * 1024)).toFixed(2) + ' MB';
    }

    function feRestaurarPrevisualizacionesExistentes() {
        for (var k in feDocConfig) {
            if (!feDocConfig.hasOwnProperty(k)) continue;
            var cfg = feDocConfig[k];
            var hfB = feGetEl(cfg.hfBase64);
            var hfN = feGetEl(cfg.hfNombre);
            if (hfB && hfB.value && hfB.value.trim() !== '') {
                var nombre = (hfN && hfN.value) ? hfN.value : 'Documento cargado';
                var tam = Math.round(hfB.value.length * 0.75);
                feActualizarCardUi(k, nombre, tam);
            }
        }
    }

    function feVerificarEstadoDocsEfact(mostrarAlerta) {
        var tipoSolEl = feGetEl('hfSolicitanteTipo');
        var tipoSol = tipoSolEl ? tipoSolEl.value : 'NATURAL_CEDULA';
        var faltantes = [];

        for (var k in feDocConfig) {
            if (!feDocConfig.hasOwnProperty(k)) continue;
            var cfg = feDocConfig[k];
            var req = cfg.esObligatorio(tipoSol);
            var card = feGetEl(cfg.cardId);
            var hfB = feGetEl(cfg.hfBase64);
            var tieneArchivo = hfB && hfB.value && hfB.value.trim() !== '';

            if (req && !tieneArchivo) {
                if (card) card.classList.add('fe-doc-card-pending');
                var titleEl = card ? card.querySelector('.fe-doc-title') : null;
                faltantes.push(titleEl ? titleEl.innerText : k);
            } else {
                if (card) card.classList.remove('fe-doc-card-pending');
            }
        }

        if (mostrarAlerta) {
            if (faltantes.length > 0) {
                alert('Faltan los siguientes documentos obligatorios para la solicitud Efact:\n- ' + faltantes.join('\n- '));
            } else {
                alert('¡Todos los requisitos documentales requeridos para ' + (tipoSol === 'NATURAL_RUC' ? 'Persona Natural con RUC' : 'Persona Natural') + ' están listos!');
            }
        }
        return faltantes.length === 0;
    }

    function feOnDragOver(e, dropzone) {
        e.preventDefault();
        e.stopPropagation();
        if (dropzone) dropzone.classList.add('fe-drop-hover');
    }
    function feOnDragLeave(e, dropzone) {
        e.preventDefault();
        e.stopPropagation();
        if (dropzone) dropzone.classList.remove('fe-drop-hover');
    }
    function feOnDrop(e, tipo, dropzone) {
        e.preventDefault();
        e.stopPropagation();
        if (dropzone) dropzone.classList.remove('fe-drop-hover');
        if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files.length > 0) {
            feProcessFile(e.dataTransfer.files[0], tipo);
        }
    }

    function feClearFieldHighlight(target) {
        if (!target) return;
        var fg = target.closest ? target.closest('.fe-field-group') : null;
        var ig = target.closest ? target.closest('.fe-input-group') : null;
        if (fg) fg.classList.remove('fe-field-pending');
        if (ig) {
            ig.style.removeProperty('border');
            ig.style.removeProperty('background-color');
            ig.style.removeProperty('box-shadow');
        }
        var pre = fg ? fg.querySelector('.fe-input-prefix') : null;
        if (pre) {
            pre.style.removeProperty('background-color');
            pre.style.removeProperty('color');
        }
        target.style.removeProperty('background-color');
    }

    function feHandleLiveFieldEvent(e) {
        if (e && e.target) {
            if ((e.target.value || '').trim() !== '') {
                feClearFieldHighlight(e.target);
            }
        }
        feActualizarBannerPendientes();
        try { feActualizarVisibilidadRucDoc(); } catch (ex) { }
    }

    function feBindLiveInputs() {
        var container = feGetEl('fePaso1Container') || feGetEl('pnlFirmaConfig');
        if (!container) return;
        var inputs = container.querySelectorAll('input, select, textarea');
        for (var i = 0; i < inputs.length; i++) {
            var inp = inputs[i];
            inp.removeEventListener('input', feHandleLiveFieldEvent);
            inp.removeEventListener('change', feHandleLiveFieldEvent);
            inp.removeEventListener('keyup', feHandleLiveFieldEvent);
            inp.addEventListener('input', feHandleLiveFieldEvent);
            inp.addEventListener('change', feHandleLiveFieldEvent);
            inp.addEventListener('keyup', feHandleLiveFieldEvent);
        }
    }

    function feAbrirModalCompletar() {
        feResaltarCamposPendientes(false);
        var modal = feGetEl('feModalOverlay');
        if (modal) {
            feCopiarValoresAModal();
            feActualizarVisibilidadModal();
            modal.style.display = 'flex';
        }
    }

    function feCerrarModalCompletar() {
        var modal = feGetEl('feModalOverlay');
        if (modal) modal.style.display = 'none';
    }

    function feCopiarValoresAModal() {
        var c = function (srcId, dstId) {
            var s = feGetEl(srcId);
            var d = feGetEl(dstId);
            if (s && d) d.value = s.value;
        };
        c('txtNumeroIdentificacion', 'txtModIdentificacion');
        c('txtCodigoDactilar', 'txtModCodigoDactilar');
        c('txtRucSolicitante', 'txtModRucSol');
        c('txtNombres', 'txtModNombres');
        c('txtApellidoP', 'txtModApellidoP');
        c('txtFechaNacimiento', 'txtModFechaNac');
        c('ddlSexo', 'ddlModSexo');
        c('txtCelular', 'txtModCelular');
        c('txtCorreo', 'txtModCorreo');
        c('ddlProvincia', 'ddlModProvincia');
        c('ddlCanton', 'ddlModCanton');
        c('txtDireccion', 'txtModDireccion');
        c('txtEmpresaRuc', 'txtModEmpRuc');
        c('txtEmpresaRazonSocial', 'txtModEmpRazon');
        c('txtEmpresaCargo', 'txtModEmpCargo');
    }

    function feActualizarVisibilidadModal() {
        var tipoSolEl = feGetEl('hfSolicitanteTipo');
        var tipoSol = tipoSolEl ? tipoSolEl.value : 'NATURAL_CEDULA';
        var ddlDoc = feGetEl('ddlTipoDocumento');
        var tipoDoc = ddlDoc ? ddlDoc.value : 'CEDULA';

        var check = function (itemId, inputId, isMandatory) {
            var item = feGetEl(itemId);
            var inp = feGetEl(inputId);
            if (!item || !inp) return;
            var val = (inp.value || '').trim();
            item.style.display = (isMandatory && val === '') ? 'flex' : 'none';
        };

        check('feModItemIdentificacion', 'txtNumeroIdentificacion', true);
        check('feModItemCodigoDactilar', 'txtCodigoDactilar', tipoDoc === 'CEDULA');
        check('feModItemRucSol', 'txtRucSolicitante', tipoSol === 'NATURAL_RUC');
        check('feModItemNombres', 'txtNombres', true);
        check('feModItemApellidoP', 'txtApellidoP', true);
        check('feModItemFechaNac', 'txtFechaNacimiento', true);
        check('feModItemSexo', 'ddlSexo', true);
        check('feModItemCelular', 'txtCelular', true);
        check('feModItemCorreo', 'txtCorreo', true);
        check('feModItemProvincia', 'ddlProvincia', true);
        check('feModItemCanton', 'ddlCanton', true);
        check('feModItemDireccion', 'txtDireccion', true);

        var esRep = (tipoSol === 'REPRESENTANTE_LEGAL');
        check('feModItemEmpRuc', 'txtEmpresaRuc', esRep);
        check('feModItemEmpRazon', 'txtEmpresaRazonSocial', esRep);
        check('feModItemEmpCargo', 'txtEmpresaCargo', esRep);
    }

    function feSyncModalProvincia(prov) {
        var ddlProvMain = feGetEl('ddlProvincia');
        if (ddlProvMain) {
            ddlProvMain.value = prov;
            if (typeof __doPostBack === 'function') {
                __doPostBack(ddlProvMain.name, '');
            }
        }
    }

    function feSetupAutoResaltado() {
        feActualizarBannerPendientes();
        var aviso = feGetEl('pnlAvisoIncompleto');
        if (aviso && aviso.style.display !== 'none') {
            feResaltarCamposPendientes(false);
        }
        var hfPaso = feGetEl('hfPasoActivo');
        if (hfPaso && hfPaso.value === '2') {
            feCambiarPaso(2);
        } else {
            feCambiarPaso(1);
        }
        try { feRestaurarPrevisualizacionesExistentes(); } catch (e) { }
        try { feActualizarVisibilidadRucDoc(); } catch (e) { }

        feBindLiveInputs();

        var btnSig = feGetEl('feBtnSiguientePaso1');
        if (btnSig) {
            btnSig.onclick = function (e) {
                if (e && e.preventDefault) e.preventDefault();
                return feAvanzarASolicitudEfact();
            };
        }
    }

    // Exponer todas las funciones al objeto global window
    window.feGetEl = feGetEl;
    window.feDocConfig = feDocConfig;
    window.feEsTerceraEdad = feEsTerceraEdad;
    window.feObtenerCamposFaltantesPaso1 = feObtenerCamposFaltantesPaso1;
    window.feActualizarBannerPendientes = feActualizarBannerPendientes;
    window.feResaltarCamposPendientes = feResaltarCamposPendientes;
    window.feValidarCamposPaso1 = feValidarCamposPaso1;
    window.feCambiarPaso = feCambiarPaso;
    window.feAvanzarASolicitudEfact = feAvanzarASolicitudEfact;
    window.feNavegarAPaso = feNavegarAPaso;
    window.feActualizarVisibilidadRucDoc = feActualizarVisibilidadRucDoc;
    window.feSeleccionarArchivo = feSeleccionarArchivo;
    window.feHandleFileSelect = feHandleFileSelect;
    window.feProcessFile = feProcessFile;
    window.feQuitarArchivo = feQuitarArchivo;
    window.feActualizarCardUi = feActualizarCardUi;
    window.feRestaurarCardUi = feRestaurarCardUi;
    window.feFormatearTamano = feFormatearTamano;
    window.feRestaurarPrevisualizacionesExistentes = feRestaurarPrevisualizacionesExistentes;
    window.feVerificarEstadoDocsEfact = feVerificarEstadoDocsEfact;
    window.feOnDragOver = feOnDragOver;
    window.feOnDragLeave = feOnDragLeave;
    window.feOnDrop = feOnDrop;
    window.feClearFieldHighlight = feClearFieldHighlight;
    window.feHandleLiveFieldEvent = feHandleLiveFieldEvent;
    window.feBindLiveInputs = feBindLiveInputs;
    window.feAbrirModalCompletar = feAbrirModalCompletar;
    window.feCerrarModalCompletar = feCerrarModalCompletar;
    window.feCopiarValoresAModal = feCopiarValoresAModal;
    window.feActualizarVisibilidadModal = feActualizarVisibilidadModal;
    window.feSyncModalProvincia = feSyncModalProvincia;
    window.feSetupAutoResaltado = feSetupAutoResaltado;

    // Listeners globales en fase de captura para actualización inmediata de pendientes
    document.addEventListener('input', feHandleLiveFieldEvent, true);
    document.addEventListener('change', feHandleLiveFieldEvent, true);
    document.addEventListener('keyup', feHandleLiveFieldEvent, true);

    if (typeof Sys !== 'undefined' && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_pageLoaded(function () {
            feSetupAutoResaltado();
            feBindLiveInputs();
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            feSetupAutoResaltado();
            feBindLiveInputs();
        });
    } else {
        setTimeout(function () {
            feSetupAutoResaltado();
            feBindLiveInputs();
        }, 0);
    }
})();
