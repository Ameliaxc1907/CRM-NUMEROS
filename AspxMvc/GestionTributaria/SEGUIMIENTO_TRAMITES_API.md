# Integración API - Seguimiento de Trámites

Este módulo es independiente de `SriComprobantesApiClient`, `Ingresos.aspx`, `Compras.aspx`, `PrincipalFlujo.aspx` y `PrincipalFlujoDev.aspx`.

## Regla de recorrido

1. Leer trámites activos de `GTSEGUIMIENTOTRAMITES`.
2. Consultar el estado usando únicamente el número de trámite.
3. Si el estado NO es `NOTIFICADO`, guardar el estado y continuar con el siguiente registro.
4. Solo cuando el estado sea `NOTIFICADO`, consultar `CLIENTEPASSWORD` por `idCliente` para obtener credenciales SRI.
5. Consultar/descargar providencia y contestación si existen.
6. Una falla de estado, API, credenciales o documentos se registra en `GTSEGUIMIENTOTRAMITESLOG` y nunca detiene el resto del lote.

## Configuración esperada

La página lee estas claves desde `appSettings` cuando la API esté disponible:

- `SriTramitesEstadoUrl`: URL GET para consultar estado. Debe contener `{tramite}`; ejemplo conceptual: `https://servidor/api/tramites/{tramite}/estado`.
- `SriTramitesDocumentosUrl`: URL POST para consultar documentos de un trámite notificado.
- `SriTramitesApiKey`: opcional. Si no existe, se reutiliza `SriApiKey`.
- `SriTramitesTimeoutSeconds`: opcional; por defecto 90 segundos.

No se agregaron estas claves a `Web.config` porque todavía no se conoce el endpoint real de la API de trámites.

## Respuesta de estado

El conector acepta temporalmente cualquiera de estas propiedades JSON:

- `estado`
- `status`
- `estadoTramite`
- `estado_tramite`

También acepta una respuesta de texto simple.

## Solicitud de documentos

La implementación actual enviará un POST JSON solamente después de recibir `NOTIFICADO`:

```json
{
  "tramite": "NUMERO-TRAMITE",
  "usuario": "USUARIO_SRI",
  "usuarioAdicional": "OPCIONAL",
  "password": "PASSWORD_SRI"
}
```

Las credenciales nunca se guardan en la bitácora.

## Campos de documentos que el conector puede mapear

Providencia:
- `nroProvidencia` / `numeroProvidencia` / `providencia`
- `pdfProvidenciaUrl` / `urlProvidencia` / `pdfProvidencia`
- `pdfProvidenciaBase64` / `providenciaBase64`
- `fechaLimite` / `fechaVencimiento`
- `fechaIngresoSri` / `fechaIngresoSRI`

Contestación:
- `nroContestacion` / `numeroContestacion` / `contestacion`
- `pdfContestacionUrl` / `urlContestacion` / `pdfContestacion`
- `pdfContestacionBase64` / `contestacionBase64`
- `fechaContestacion`
- `valorAprobado` / `valorAprobaado`
- `valorAprobadoIntereses` / `valorAprobadoInt`

Si la API real usa otro contrato, únicamente debe adaptarse este mapeo en `Seguimiento.aspx`.

## PDFs

Si la API devuelve Base64 o una URL absoluta, el módulo intenta guardar los PDFs en:

`~/Documentos/SeguimientoTramites/{numeroTramite}/`

La extracción directa de datos desde el contenido del PDF queda pendiente hasta conocer PDFs reales o el contrato definitivo de la API. No se debe inventar un parser sin validar primero los documentos del SRI.

## Ejecución diaria

`Revisar trámites ahora` ya ejecuta el lote completo y tolerante a fallos.

La ejecución desatendida una vez al día debe conectarse después de validar la API real. Se recomienda reutilizar la misma lógica mediante un endpoint/job autenticado y programarlo desde el servidor (Task Scheduler/IIS/servicio), en lugar de depender de que un usuario abra la página.
