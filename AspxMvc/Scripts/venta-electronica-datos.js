(function () {
    'use strict';
    var origenValores;
    function ubicarValoresPaquete() {
        var resumen=document.querySelector('.efact-selection-summary'), valores=document.querySelector('.service-values-panel');
        if(!valores)return;
        if(resumen) {
            if(!valores.classList.contains('efact-values-inline')) {
                origenValores=document.createComment('Resumen económico del servicio');
                valores.parentNode.insertBefore(origenValores,valores);
            }
            var filas=['txtDescuento','txtExtra','lblSaldo'].map(function(id){
                var campo=valores.querySelector('[id$="'+id+'"]'),fila=campo&&campo.closest('.price-row');
                if(fila)fila.classList.add('efact-adjustment-row','efact-amount-cell');
                return fila;
            });
            var importes=resumen.querySelector('.efact-amounts');
            if(importes && importes.children.length && filas.every(Boolean)) {
                valores.appendChild(filas[0]);valores.appendChild(filas[1]);
                Array.from(importes.children).forEach(function(celda){celda.classList.add('efact-amount-cell');valores.appendChild(celda);});
                valores.appendChild(filas[2]);
                importes.hidden=true;
            }
            valores.classList.add('efact-values-inline');
            if(valores.parentNode!==resumen)resumen.appendChild(valores);
            var saldo=valores.querySelector('[id$="lblSaldo"]');
            if(saldo && saldo.textContent.trim()) {
                var importe=Number(saldo.textContent.replace(/^USD\s*\$/i,'').trim().replace(',','.'));
                if(isFinite(importe))saldo.textContent='USD $'+importe.toFixed(2);
            }
        } else if(origenValores && origenValores.isConnected) {
            var importes=document.querySelector('.efact-amounts');
            if(importes) {
                valores.querySelectorAll('.efact-amount-cell:not(.efact-adjustment-row)').forEach(function(celda){
                    celda.classList.remove('efact-amount-cell');importes.appendChild(celda);
                });
                importes.hidden=false;
            }
            origenValores.parentNode.insertBefore(valores,origenValores);
            origenValores.remove();origenValores=null;
            valores.classList.remove('efact-values-inline');
            valores.querySelectorAll('.efact-adjustment-row').forEach(function(fila){fila.classList.remove('efact-adjustment-row','efact-amount-cell');});
        }
    }
    function inicializar() {
        ubicarValoresPaquete();
        document.querySelectorAll('.venta-electronica-datos').forEach(function (root) {
            var paquete=root.querySelector('.paquete-requisitos');
            function requisitos() {
                if(!paquete) return;
                paquete.querySelectorAll('[data-cumplido]').forEach(function(badge) {
                    var key=badge.dataset.cumplido, field=paquete.querySelector('[data-requisito="'+key+'"]');
                    if(field && field.tagName!=='INPUT') field=field.querySelector('input');
                    var archivo=paquete.querySelector('[data-archivo="'+key+'"]');
                    var ok=!!archivo && !!archivo.textContent.trim() || !!field && (field.type==='checkbox'?field.checked:!!field.value.trim());
                    badge.textContent=ok?'✓ Sí':'N/A'; badge.classList.toggle('is-complete',ok);
                });
            }
            requisitos();
            if(root.dataset.inicializado) return;
            root.dataset.inicializado='1';
            root.addEventListener('input',requisitos); root.addEventListener('change',requisitos);
            var hidden=root.querySelector('input[id$="facturasJson"]'), modal=root.querySelector('.ve-modal');
            if(!hidden || !modal) return;
            var indice=-1, ultimoFoco;
            var identificacion=modal.querySelector('[data-campo="Ruc"]'), nombreCliente=modal.querySelector('[data-campo="ClienteFactura"]');
            var estadoIdentificacion=modal.querySelector('[data-identificacion-estado]');
            var esperaConsulta, peticionConsulta, versionConsulta=0, ultimaConsulta='', identificacionAnterior='', nombreAutomatico=null;
            function cancelarConsulta() {
                window.clearTimeout(esperaConsulta);versionConsulta++;
                if(peticionConsulta)peticionConsulta.abort();
                peticionConsulta=null;ultimaConsulta='';
            }
            function mensajeConsulta(texto){if(estadoIdentificacion)estadoIdentificacion.textContent=texto;}
            function consultarNombre() {
                window.clearTimeout(esperaConsulta);
                var valor=identificacion.value.trim(), url=root.dataset.consultaIdentificacion;
                if(!url || !modal.open || !/^(?:[0-9]{10}|[0-9]{13})$/.test(valor) || ultimaConsulta===valor)return;
                cancelarConsulta();ultimaConsulta=valor;
                var version=versionConsulta, nombreInicial=nombreCliente.value;
                peticionConsulta=window.AbortController?new AbortController():null;
                var opciones={credentials:'same-origin',cache:'no-store',headers:{Accept:'application/json'}};
                if(peticionConsulta)opciones.signal=peticionConsulta.signal;
                mensajeConsulta('Consultando nombre…');
                fetch(url+'?identificacion='+encodeURIComponent(valor),opciones).then(function(respuesta){
                    if(!respuesta.ok)throw new Error('Consulta no disponible');
                    return respuesta.json();
                }).then(function(datos){
                    if(version!==versionConsulta || !modal.open || identificacion.value.trim()!==valor || nombreCliente.value!==nombreInicial)return;
                    peticionConsulta=null;
                    if(typeof datos.Nombre==='string' && datos.Nombre.trim()) {
                        nombreCliente.value=datos.Nombre.trim().toUpperCase();nombreAutomatico=nombreCliente.value;
                    }
                    mensajeConsulta(datos.Mensaje || 'No se encontró el nombre. Puede ingresarlo manualmente.');
                }).catch(function(error){
                    if(version!==versionConsulta || !modal.open || error.name==='AbortError')return;
                    peticionConsulta=null;
                    mensajeConsulta('No se pudo consultar el nombre. Puede ingresarlo manualmente.');
                });
            }
            identificacion.addEventListener('input',function(){
                cancelarConsulta();mensajeConsulta('');
                var valor=identificacion.value.trim();
                if(valor!==identificacionAnterior && nombreAutomatico!==null && nombreCliente.value===nombreAutomatico)nombreCliente.value='';
                identificacionAnterior=valor;nombreAutomatico=null;
                if(/^(?:[0-9]{10}|[0-9]{13})$/.test(valor))esperaConsulta=window.setTimeout(consultarNombre,600);
            });
            identificacion.addEventListener('blur',consultarNombre);
            nombreCliente.addEventListener('input',function(){nombreAutomatico=null;cancelarConsulta();ultimaConsulta=identificacion.value.trim();mensajeConsulta('');});
            function lista(){return JSON.parse(hidden.value || '[]');}
            var cantidad=document.getElementById(root.dataset.cantidadControl);
            function mayusculas(c) {
                if(c.tagName!=='INPUT' || c.type!=='text' || c.inputMode==='decimal')return;
                var valor=c.value.toUpperCase();
                if(valor===c.value)return;
                var inicio=c.selectionStart,fin=c.selectionEnd;
                c.value=valor;
                if(inicio!==null)c.setSelectionRange(inicio,fin);
            }
            function dibujar(actualizarPrecio) {
                var tbody=root.querySelector('[data-facturas-filas]'), datos=lista();
                tbody.textContent=''; root.querySelector('[data-facturas-vacias]').hidden=datos.length>0;
                datos.forEach(function(f,i){
                    var tr=document.createElement('tr'); tr.tabIndex=0; tr.setAttribute('role','button'); tr.setAttribute('aria-label','Editar factura de '+f.ClienteFactura);
                    ['ClienteFactura','Ruc','Concepto','Detalle','FacturacionIva0','FacturacionIva15','Iva15','Total'].forEach(function(k){var td=document.createElement('td');td.textContent=f[k]==null?'':f[k];tr.appendChild(td);});
                    var formaPago=document.createElement('td'), estado=document.createElement('td');
                    var opcion=Array.prototype.find.call(modal.querySelector('[data-campo="FormaPago"]').options,function(o){return o.value===f.FormaPago;});
                    formaPago.textContent=opcion && opcion.value?opcion.textContent:'—';estado.textContent='—';
                    tr.appendChild(formaPago);tr.appendChild(estado);
                    tr.addEventListener('click',function(){abrir(i);});tr.addEventListener('keydown',function(e){if(e.key==='Enter'||e.key===' '){e.preventDefault();abrir(i);}});tbody.appendChild(tr);
                });
                if(cantidad && cantidad.value!==String(datos.length)) {
                    cantidad.value=String(datos.length);
                    if(actualizarPrecio)cantidad.dispatchEvent(new Event('change',{bubbles:true}));
                }
            }
            function abrir(i) {
                cancelarConsulta();mensajeConsulta('');
                indice=i; ultimoFoco=document.activeElement;
                var f=i<0?JSON.parse(root.dataset.contexto):lista()[i];
                if(i<0) {
                    f.Cantidad=1;f.ValorUnitario=0;f.FacturacionIva0=0;f.FacturacionIva15=0;f.Iva15=0;f.Total=0;
                    var selector=window.$find && root.dataset.fechaVentaControl?$find(root.dataset.fechaVentaControl):null;
                    var fecha=selector && selector.get_selectedDate();
                    if(fecha)f.FechaEmision=fecha.getFullYear()+'-'+String(fecha.getMonth()+1).padStart(2,'0')+'-'+String(fecha.getDate()).padStart(2,'0');
                    if(!f.FormaPago)f.FormaPago='01';
                }
                modal.querySelectorAll('[data-campo]').forEach(function(c){c.value=f[c.dataset.campo]==null?'':f[c.dataset.campo];mayusculas(c);delete c.dataset.manual;});
                identificacionAnterior=identificacion.value.trim();nombreAutomatico=nombreCliente.value;
                if(nombreCliente.value.trim())ultimaConsulta=identificacionAnterior;
                modal.querySelector('[data-factura-error]').textContent='';modal.showModal();
                if(!nombreCliente.value.trim())esperaConsulta=window.setTimeout(consultarNombre,600);
            }
            function cerrar(){cancelarConsulta();modal.close();if(ultimoFoco)ultimoFoco.focus({preventScroll:true});}
            modal.addEventListener('close',function(){cancelarConsulta();mensajeConsulta('');});
            function numero(k){var c=modal.querySelector('[data-campo="'+k+'"]'), t=c.value.trim();return t===''?0:/^[+-]?(?:\d+(?:[.,]\d*)?|[.,]\d+)$/.test(t)?Number(t.replace(',','.')):NaN;}
            function sugerir(k,v){var c=modal.querySelector('[data-campo="'+k+'"]');if(!c.dataset.manual)c.value=(Math.round((v+Number.EPSILON*Math.max(1,Math.abs(v)))*100)/100).toFixed(2);}
            modal.addEventListener('input',function(e){
                mayusculas(e.target);
                var k=e.target.dataset.campo;
                if(['FacturacionIva0','FacturacionIva15','Iva15','Total'].indexOf(k)>=0)e.target.dataset.manual='1';
                if(['Cantidad','ValorUnitario','FacturacionIva0','FacturacionIva15','Iva15'].indexOf(k)>=0){
                    sugerir('FacturacionIva15',Math.max(0,numero('Cantidad')*numero('ValorUnitario')-numero('FacturacionIva0')));
                    sugerir('Iva15',numero('FacturacionIva15')*.15);
                    sugerir('Total',numero('FacturacionIva0')+numero('FacturacionIva15')+numero('Iva15'));
                }
            });
            root.querySelector('[data-factura-nueva]').addEventListener('click',function(){abrir(-1);});
            root.querySelector('[data-factura-cerrar]').addEventListener('click',cerrar);
            root.querySelector('[data-factura-guardar]').addEventListener('click',function(){
                var f=indice<0?{IdFactura:0}:lista()[indice], numeros=['Cantidad','ValorUnitario','FacturacionIva0','FacturacionIva15','Iva15','Total'];
                modal.querySelectorAll('[data-campo]').forEach(function(c){mayusculas(c);f[c.dataset.campo]=numeros.indexOf(c.dataset.campo)>=0?numero(c.dataset.campo):c.value.trim();});
                if(!f.ClienteFactura||!f.Concepto||!f.FechaEmision||numeros.some(function(k){return !isFinite(f[k])||f[k]<0;})||f.Cantidad<=0){modal.querySelector('[data-factura-error]').textContent='Complete cliente, concepto, fecha y valores válidos.';return;}
                var datos=lista();if(indice<0)datos.push(f);else datos[indice]=f;hidden.value=JSON.stringify(datos);cerrar();dibujar(true);
            });
            dibujar();
        });
        var firma=document.querySelector('[id$="pnlFirmaEleccion"]'), grid=document.querySelector('[id$="rdgRequisitos"]');
        if(firma && grid){var selected=firma.dataset.tipo;firma.querySelectorAll('[data-firma-tipo]').forEach(function(card){card.classList.toggle('is-active',card.dataset.firmaTipo===selected);if(card.dataset.firmaTipo===selected)card.appendChild(grid);});}
        var datos=document.querySelector('.venta-electronica-datos[data-modo="facturacion"] .venta-facturas'), requisitos=document.querySelector('[id$="pnlRequisitos"]');
        if(datos && requisitos && !firma){
            var root=datos.closest('.venta-electronica-datos'), layout=root.closest('.venta-electronica-layout');
            if(!layout){layout=document.createElement('div');layout.className='venta-electronica-layout';requisitos.parentNode.insertBefore(layout,requisitos);layout.appendChild(root);}
            if(requisitos.parentNode!==layout)layout.appendChild(requisitos);
        }
    }
    function iniciar(){inicializar();window.setTimeout(inicializar,150);}
    if(window.Sys&&Sys.Application)Sys.Application.add_load(iniciar);
    if(document.readyState==='loading')document.addEventListener('DOMContentLoaded',iniciar);else iniciar();
}());
