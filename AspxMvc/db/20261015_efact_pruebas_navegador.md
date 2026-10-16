# Efact: comprobación de navegador local — 15/10/2026

## Resultado observado para la entrega del 16/10/2026

En la comprobación final del 15/10/2026, `cua.getState()` no pudo iniciar el entorno de navegador: `CreateProcessSecurityEnvironment failed (HRESULT = 0x80070020)`. No se abrió ninguna pantalla del CRM. No se insistió mediante otras vías ni se intentó eludir las restricciones del entorno.

En la comprobación anterior tampoco se pudo acceder a una sesión del CRM:

1. Se leyó la habilidad `computer-use` y sus instrucciones de seguridad antes de intentar la revisión.
2. El inventario real de la herramienta devolvió `apps: []` y `browsers: []`.
3. El intento de abrir `https://localhost:44324/Comercial` mediante el navegador integrado devolvió exactamente `Browser is not available: iab`.

La herramienta no llegó a cargar el CRM. Esto no demuestra un fallo del CRM, de IIS, de su certificado ni del inicio de sesión. Tampoco permite comprobarlos. No se introdujeron credenciales, no se intentó eludir autenticación o avisos HTTPS y no se capturaron pantallas ni datos de clientes.

## Alcance de esta comprobación

| Comprobación visual | Resultado de navegador |
|---|---|
| Registro normal y continuación de Clientes | Pendiente; no se abrió la página ni se guardó ningún cliente. |
| Consulta de clientes | Pendiente; no hubo acceso a una sesión autenticada. |
| Facturación: panel Efact e Información del cliente | Pendiente. |
| Saldo y seguimiento de recargas | Pendiente. Las llamadas Efact siguen desactivadas. |
| Firma electrónica: panel Efact y estados | Pendiente. |
| Mensajes e indicadores de carga | Pendiente de observación visual. |

Las comprobaciones automatizadas de C#, ASPX y respuestas HTTP simuladas son verificaciones distintas y no sustituyen estas pruebas visuales. Este documento no las contabiliza como navegación aprobada.

## Revisión estática que limita las acciones seguras

En Facturación y Firma, la acción `VerGestion` llama a `MostrarGestion(ventaId, true)`; el perfil de consulta muestra **VER VENTA**. Las acciones `Tomar`, `Gestionar` y la URL con `?servicio=` pueden llamar a `TomarGestion` y modificar la asignación. No se utilizaron para esta comprobación.

El panel Efact utiliza textos codificados y evidencia validada. La configuración actual impide efectuar sus consultas reales. Estas observaciones proceden del código, no de una pantalla observada.

## Pruebas manuales reproducibles pendientes

1. Iniciar la aplicación local y autenticarse por el procedimiento habitual. Abrir `https://localhost:44324/Comercial`. En DevTools, abrir **Network**, activar **Preserve log**, limpiar el listado y filtrar `efact.numericasoftware.com`. No compartir HAR, cuerpos, cookies, tokens ni datos personales.
2. Abrir **Clientes → Consultar clientes**. Abrir un formulario en modo consulta y cerrarlo sin guardar: deben conservarse los datos y la navegación habitual. Si solo hay datos reales, terminar aquí la comprobación de escritura; los pasos de alta y edición requieren la copia aislada del paso 3.
3. **Solo en una copia local aislada y autorizada, con un cliente ficticio y sin activar Efact:** crear el cliente mediante el flujo habitual, consultarlo, editar un dato ficticio y volver a consultarlo. Debe continuar el flujo normal del CRM y mostrarse el aviso: **“La información del cliente se guardó en el CRM. Efact está desactivado; no se envió ningún registro.”** No debe mostrarse registro externo confirmado ni un identificador externo nuevo. Reabrir la sesión y confirmar que los datos ficticios guardados se conservan. La autorización de las pruebas SQL anteriores no autoriza estos guardados en la base con datos reales.
4. Abrir las bandejas de **Facturación electrónica** y **Firma electrónica** desde el menú, sin `?servicio=`. Usar únicamente **VER VENTA** con permiso de consulta, o una acción de lectura previamente comprobada. **Tomar**, **Gestionar**, **Guardar** y **Finalizar** pueden modificar datos; no se utilizan en esta verificación sobre la base con datos reales.
5. Dentro de un registro con proveedor Efact, comprobar el panel **Efact · saldo y seguimiento**: debe mostrar **“Integración Efact desactivada. El saldo y los estados externos aún no están disponibles.”** Los botones **Consultar saldo documental** y **Ver operaciones Efact** deben estar desactivados según el modo. No debe afirmarse saldo cero, pago rechazado ni autorización de factura sin una consulta confirmada. En **Información del cliente**, abrir y cerrar el formulario sin guardar.
6. Tras cada paso, revisar **Network**: no debe existir ninguna petición del navegador a Efact. Un POST de WebForms hacia `localhost` es distinto de un POST externo. La ausencia de tráfico en DevTools no demuestra que el servidor no haga HTTP: para certificar también ese tramo se necesita la traza de salida del servidor local, sin cuerpos ni credenciales, o las pruebas de transporte ya existentes. No activar registros sensibles ni cambiar `Web.config` para conseguirla.
7. Los errores HTTP, timeout, saldo cero real y cambios de estado no pueden provocarse de forma segura con las API desactivadas. Permanecen cubiertos por simulación; su prueba visual exige posteriormente cuenta de prueba, operación de prueba y autorización de GET. Entonces comprobar que **Consultando…** vuelve a su texto normal, que un timeout conserva resultado desconocido sin reenvío automático, y que pago, BackOffice, Uanataca, saldo aplicado y SRI se muestran por separado. No interpretar Uanataca aprobado como pago aprobado.
8. Registrar únicamente fecha, pantalla, paso, aprobado/pendiente y mensaje genérico sin datos personales. Para aprobar alta/edición se exige haber ejecutado el paso 3; abrir un formulario o compilar ASPX no sustituye ese resultado. Comunicar cualquier error antes de habilitar una función.

No activar configuraciones ni realizar compras, pagos, solicitudes de firma o emisiones reales como parte de este listado.
