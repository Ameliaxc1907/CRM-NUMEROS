# Efact: comprobación real de conectividad

Ejecución: **15/10/2026, 17:32:05 UTC** (12:32:05, America/Guayaquil).

Destino único: `https://efact.numericasoftware.com/`.

## Resultados observados

| Comprobación | Resultado |
|---|---|
| DNS | Correcto; una dirección resuelta. No se guardan direcciones IP en este informe. |
| TCP 443 | Conexión correcta. |
| TLS | Handshake autenticado y cifrado; protocolo negociado TLS 1.3. |
| Certificado | Subject `CN=efact.numericasoftware.com`. Issuer `CN=YR1, O=Let's Encrypt, C=US`. Vencimiento `2026-12-17T18:41:36Z`. |
| Validación HTTPS | Validación predeterminada de nombre y confianza, sin callbacks personalizados ni omisión de errores. No se cambiaron protocolos TLS, certificados ni ajustes del sistema. |
| HEAD a la raíz | HTTP **405**. |
| GET a la raíz, solo tras HEAD 405 | HTTP **200**, `Content-Type: text/html`. Se consultaron las cabeceras; no se procesó ni almacenó el cuerpo. |
| Redirecciones | Ninguna recibida; seguimiento automático desactivado. |
| Cookies | Desactivadas en el cliente HTTP de la comprobación. No se mostraron cabeceras sensibles. |

El HTTP 200 corresponde a la raíz con contenido declarado HTML. **No demuestra que los endpoints API funcionen, que acepten JSON, que permitan acceso anónimo, ni que este sea un ambiente de pruebas autorizado.** Tampoco acredita autenticación o permisos de ninguna cuenta. No se comprobó una respuesta funcional JSON de las API.

## Configuración local observada

Se leyeron únicamente indicadores de presencia/activación; no se copiaron secretos ni se modificó `Web.config`.

| Setting | Presente | Activo |
|---|---|---|
| `EfactRegistroLocalHabilitado` | No | No |
| `EfactBusquedaLocalHabilitada` | No | No |
| `EfactBusquedaAnonimaConfirmada` | No | No |
| `EfactApiLecturasLocalHabilitadas` | No | No |
| `EfactApiAmbientePruebasConfirmado` | No | No |
| `EfactApiAccesoAnonimoConfirmado` | No | No |

`EfactAmbiente` no está declarado. La base, el endpoint de registro y el endpoint de búsqueda tampoco están confirmados mediante sus settings correspondientes. Por ello las llamadas de integración siguen desactivadas. Los controles independientes adicionales se revisarán en el reporte de activación; su ausencia debe conservar el estado desactivado.

## Alcance y pendientes

- No se llamó a ninguna ruta `/api/`.
- No se utilizaron clientes reales, cuentas de prueba no autorizadas ni identificadores inventados.
- No se hicieron POST, compras, registros, firmas, pagos ni emisiones.
- No se ejecutó SQL en esta comprobación.
- No se validó autenticación: que el código existente no configure credenciales HTTP no demuestra que las API sean públicas.

Para las pruebas funcionales GET faltan un ambiente identificado y una cuenta/operación de prueba expresamente autorizada, con acceso confirmado para cada endpoint. Para cualquier prueba POST se requiere además autorización específica de esa operación. La evidencia de conectividad de este informe no autoriza su activación.
