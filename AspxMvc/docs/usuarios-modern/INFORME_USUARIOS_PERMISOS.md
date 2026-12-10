# Modernización visual — Administración Usuarios y Permisos Usuarios

**Sistema:** Números One · **Módulo:** Configuración → Usuarios
**Páginas:** Administración Usuarios · Permisos Usuarios
**Fecha:** 2026-12-10
**Entorno:** IIS Express local (`http://localhost:8081`), SQL Server local (`db_aab800_numerosacesores`), Chrome 158 headless, .NET Framework 4.8.
**Alcance:** únicamente presentación. Sin cambios en procesos, consultas, eventos, validaciones, permisos, cuentas ni datos.

---

## 1. Archivos auditados

| Archivo | Revisión |
|---|---|
| `PaginasUsuarios/adminUsers.aspx` | Controles, eventos, UpdatePanel, GridView, carga masiva y formulario. |
| `PaginasUsuarios/adminUsers.aspx.cs` | Búsqueda, selección, creación, actualización, estados, botones y navegación a permisos. |
| `PaginasUsuarios/adminUsers.CargaClientes.cs` | Importación Excel, validación de formatos, limpieza e inserción masiva. |
| `PaginasUsuarios/adminUsers.aspx.designer.cs` | IDs y tipos de controles. |
| `PaginasUsuarios/permisosUsuarios.aspx` | Autocompletado, ListBox, TreeView, cascade de checkboxes y guardado. |
| `PaginasUsuarios/permisosUsuarios.aspx.cs` | Carga de usuarios, carga de permisos por usuario, selección y guardado. |
| `Site1.Master` / `Site1.Master.cs` | RadFormDecorator, RadSkinManager, RadScriptManager, tema, sesión y sidebar. |
| `Content/theme-polish.css` | Estilos globales de Telerik/WebForms que afectan inputs, botones y tablas. |
| `Content/crm-dark-theme.css` | Variables y overrides de modo oscuro. |
| `Scripts/crm-theme.js` | Cambio de tema y persistencia en `localStorage`. |
| `Content/perfiles-modern.css` | Base visual compartida de Configuración (actualizada para ambos árboles). |
| `Scripts/perfiles-modern.js` | Mejora del árbol compartida (actualizada para árbol sin expansión). |
| `Web.config` | Cadenas de conexión usadas por EF y SqlDataSource. |

No se modificó ningún archivo `.cs`, ni el diseñador, ni consultas, ni servicios, ni la base de datos.

---

## 2. Controles, eventos y dependencias encontradas

### 2.1 Administración Usuarios

| Control | Comportamiento auditado |
|---|---|
| `UpdatePanel1` | Postbacks parciales de búsqueda, selección, edición y botones del formulario. |
| `txtConsulta` + `Buscar` | `Button1_Click` consulta `Usuario` por `usu_nombre` o `usu_userName` con `Contains`. |
| `GridView1` | AutoGenerateColumns; `CommandField` con `SelectText="Seleccionar"`; `OnSelectedIndexChanging`. El codebehind usa `Rows[e.NewSelectedIndex].Cells[1].Text` para el ID; el orden de columnas se conservó. |
| `pnlModoEdicion`, `lblModoEdicion`, `btnCancelarEdicion` | Banner de edición y cancelación (solo UI + limpieza). |
| `fuClientesExcel`, `btnCargarClientesExcel`, `txtResultadoCargaClientes` | Carga masiva con `PostBackTrigger`, confirmación previa, validación `.xlsm/.xlsx/.xls`, hoja `Inicio`, limpieza de clientes e inserción transaccional. |
| `txtApellidos`, `txtNombres`, `txtUserName`, `txtPass`, `ddlEstado`, `ddlTipoUsuario` | Datos de cuenta; eventos y validaciones intactos. |
| `CheckBox1`, `txtCodEst`, `txtPtoEmi`, `txtDirEst`, `ddlVendedor`, `txtCodigo`, `Label1`, `Label2`, `btnGrabar0`, `lblid`, `txtNombre`, `lblIdUser`, `lblIdCaja`, `lblIdSucursal` | Campos ocultos/internos usados por la lógica existente; se conservaron todos, con sus IDs y eventos. |
| `btnGrabar`, `Button2`, `Button3` | Crear/actualizar, ir a Permisos y limpiar formulario. |
| `UpdateProgress1` | Indicador de postback; se reemplazó el GIF externo por un spinner CSS. |

### 2.2 Permisos Usuarios

| Control | Comportamiento auditado |
|---|---|
| `RadAutoCompleteBox1` + `SqlDataSource1` | Búsqueda sobre `gc_usuarios` por `user_estado='A'`; `OnEntryAdded`/`OnEntryRemoved` llaman a `llena_usuarios`. Se conservó el control Telerik por sus eventos, tokens y DataSource. |
| `ListBox1` | Lista de usuarios activos de `usuario`; `AutoPostBack` y `OnSelectedIndexChanged` cargan los permisos del usuario. |
| `TreeView1` | `ShowCheckBoxes="All"`, `ShowExpandCollapse="False"`, `NodeIndent="15"`, `OnSelectedNodeChanged`; los nodos se cargan desde `menu` y se marcan desde `menuacceso`. |
| `onTreeViewCheck` | Cascada cliente existente sobre checkboxes; se conservó el script y el atributo `onclick`. |
| `grabar` | `grabar_Click` elimina y reinserta `menuacceso` para el usuario seleccionado. |
| `RadAjaxPanel1` / `RadAjaxLoadingPanel1` | Postbacks parciales y overlay de carga; se conservaron. |

---

## 3. Componentes Telerik: decisión

| Componente | Decisión | Justificación |
|---|---|---|
| `RadAjaxPanel1`, `RadAjaxLoadingPanel1` | **Conservados** | Infraestructura de postback parcial; sustituirla cambiaría el comportamiento. |
| `RadFormDecorator1`, `RadSkinManager`, `RadScriptManager` (master) | **Conservados** | Son globales. Para estas páginas se neutralizó visualmente su decoración (checkboxes del árbol, márgenes de labels, botones) sin tocar el master. |
| `RadAutoCompleteBox1` | **Conservado y re-estilizado** | Depende de DataSource, tokens y eventos `OnEntryAdded`/`OnEntryRemoved`; sustituirlo habría roto la búsqueda de usuarios. |
| `TreeView1` | **Conservado y re-estilizado** | Es un control ASP.NET que sostiene `CheckedNodes`, ViewState, postback de checkboxes y la cascada existente. |
| `GridView1`, `ListBox1`, `FileUpload`, `UpdatePanel`, `UpdateProgress` | **Conservados** | Controles nativos de WebForms; solo se cambió su presentación. |

No se eliminó ningún control de servidor ni se crearon inputs duplicados. Los checkboxes visibles son los mismos `<input type="checkbox">` que envía el formulario.

---

## 4. Archivos modificados / nuevos

| Archivo | Cambio |
|---|---|
| `PaginasUsuarios/adminUsers.aspx` | Markup visual, paneles, búsqueda, tabla, carga masiva, formulario y progreso. Mismos IDs/eventos/consultas. |
| `PaginasUsuarios/permisosUsuarios.aspx` | Markup visual, encabezado, selector, lista, árbol y guardado. Mismos IDs/eventos/consultas. |
| `Content/perfiles-modern.css` | Base compartida ampliada para árboles con y sin expansión; neutralización de `<font>`/`<b>` del TreeView y de las tablas de indentación. |
| `Scripts/perfiles-modern.js` | Profundidad calculada desde la ruta del postback; soporte de celdas sin `onmouseover`; refresco de filas tras la cascada de checkboxes. |
| `Content/usuarios-modern.css` | **Nuevo.** Estilos de búsqueda, GridView, carga de archivo, formulario, autocompletado, lista y spinner. |
| `Scripts/usuarios-modern.js` | **Nuevo.** Limpieza de emojis en botones existentes, nombre del archivo, badges de estado, contador de resultados y placeholder del autocompletado. |
| `AspxMvc.csproj` | Inclusión de los dos archivos nuevos como `Content`. |
| `PaginasUsuarios/Perfiles.aspx` | Solo actualización de versiones de los assets compartidos; se revalidó la página. |
| `docs/usuarios-modern/` | Informe y capturas. |

---

## 5. Mejoras visuales — Administración Usuarios

- Encabezado con icono de usuarios, título, descripción y chip “Gestión de Cuentas”.
- Panel de búsqueda con icono SVG, campo y botón alineados, estados focus/hover y mensaje de ayuda.
- Barra de resultados con contador (`N usuarios`), estado vacío claro y tabla moderna.
- GridView con encabezados legibles, separación de filas, primer/último borde redondeado, enlace “Seleccionar” como botón y badges verde/rojo para Activo/Inactivo.
- Panel de carga masiva con icono, selector de archivo visual conectado al `FileUpload` real, formatos admitidos, nombre del archivo, botón “Cargar clientes” y área de resultado monoespaciada.
- Banner de edición en ámbar con icono, usuario/ID y botón “Cancelar edición” en rojo corporativo.
- Formulario en dos columnas con campos de 46 px, selects con flecha personalizada, ayuda contextual y botones “Guardar cambios” (icono guardar), “Permisos” (llave) y “Nuevo” (más).
- Indicador de progreso con overlay y spinner CSS (sin GIF externo).
- Se conservaron todos los campos ocultos y el panel interno de vendedor, sin mostrarlos.

---

## 6. Mejoras visuales — Permisos Usuarios

- Encabezado con escudo, título, descripción y chips “Seguridad y Accesos” y “Asignación Individual”.
- Panel de usuarios con autocompletado Telerik re-estilizado, placeholder y tokens modernos; lista de usuarios activos con selección clara.
- Panel de permisos con barra “Estructura de menú” y contador dinámico (`N de 88 asignados`).
- Árbol con iconos de módulo, viñetas por nivel, checkbox de 18 px, estados checked/unchecked, hover, foco, filas resaltadas y scroll interno.
- Leyenda Asignado/No asignado y aviso de cambios sin guardar dentro del panel de usuarios.
- Botón “Guardar permisos” con icono; hint de pérdida de cambios al cambiar de usuario.
- No se añadió expansión/contracción porque el control existente tiene `ShowExpandCollapse="False"`. No se inventaron estados parciales ni permisos deshabilitados.

---

## 7. Resultados de pruebas

### 7.1 Administración Usuarios

| Prueba | Resultado | Detalle |
|---|---|---|
| Carga de página | **PASS** | HTTP 200; encabezado y controles correctos. |
| Búsqueda “Admin” | **PASS** | 2 usuarios; columnas Acción/Id_Usuario/Apellidos/Nombre/Nombre_Usuario/Estado; badges “Activo”. |
| Sin resultados | **PASS** | “No se encontraron usuarios.”; contador 0; tabla oculta; sin error. |
| Selección de usuario | **PASS** | Primera fila ID 54; formulario cargado (Admin/Admin/admin, Activo, Administrador); banner “Editando usuario ID 54 (admin).”. |
| Botón Nuevo | **PASS** | Formulario limpio; banner oculto; botón vuelve a “Grabar Usuario”. |
| Cancelar edición | **PASS** | Formulario limpio y banner oculto. |
| Botón Permisos | **PASS** | Navega a `permisosUsuarios.aspx`. |
| Selector de archivo | **PASS** | Nombre `invalid.txt`, estado `has-file`, input real conservado. |
| Validación de formato | **PASS** | Alerta “Solo se permiten archivos Excel .xlsm, .xlsx o .xls”; no se ejecutó importación ni limpieza. |
| Texto de botones | **PASS** | “Grabar Usuario” / “Guardar cambios” sin emojis; “Buscar”, “Cargar clientes”, “Permisos”, “Nuevo”. |
| Creación / actualización / activación real | **NOT EXECUTED** | Se evitó escribir cuentas. El cableado, campos y eventos se conservaron; el codebehind no se modificó. |
| Importación válida de clientes | **NOT EXECUTED** | Se evitó borrar/insertar clientes. La validación de formato y la UI del selector sí se probaron. |

### 7.2 Permisos Usuarios

| Prueba | Resultado | Detalle |
|---|---|---|
| Carga de página | **PASS** | HTTP 200; 88 nodos; 31 módulos raíz, 53 hijos, 4 nietos. |
| Usuario 54 (Admin Admin) | **PASS** | 35 de 88; exactamente los 35 IDs visibles de `menuacceso`; 0 faltantes/0 extras. |
| Usuario 75 (ERICK CEDEÑO) | **PASS** | 23 de 88; exactamente los 23 IDs visibles; sin mezcla con el usuario anterior. |
| Cambio repetido de usuario | **PASS** | Se recargan los permisos correctos y la selección anterior se limpia. |
| Marcar/desmarcar checkbox | **PASS** | 23 → 24 → 23; fila resaltada; sin postback. |
| Cascada existente | **PASS** | El script `onTreeViewCheck` se conservó; la presentación se refresca tras el clic. |
| Guardado (cableado) | **PASS** | Clic interceptado: 1 clic, `MainContent_grabar`, `ctl00$MainContent$grabar`, valor “Guardar permisos”, 23 checkboxes marcados. |
| Persistencia real de permisos | **NOT EXECUTED** | Se evitó modificar `menuacceso`. El codebehind y la consulta de guardado no cambiaron. |
| Autocompletado de usuarios | **BLOCKED (entorno)** | La base local no contiene `gc_usuarios`; el control Telerik se conserva, se estiliza y su consulta no se tocó. La selección por `ListBox` sí se probó. |
| Expandir/contraer | **NOT APPLICABLE** | El TreeView existente usa `ShowExpandCollapse="False"`; se conservó esa configuración. |

### 7.3 Temas, responsive y compilación

| Prueba | Resultado | Detalle |
|---|---|---|
| Modo claro | **PASS** | Ambas páginas, capturas incluidas. |
| Modo oscuro | **PASS** | Inputs, selects, tablas, badges, árbol, lista y botones legibles. |
| 1366×768 / 1024×768 / 768×1024 / 390×844 | **PASS** | Sin scroll horizontal de página; formularios y búsqueda se apilan; tabla con scroll interno. |
| Consola | **PASS con incidencias preexistentes** | Sin errores atribuidos a los assets nuevos. Persisten el error de impresión del master y un error interno de Telerik al procesar estilos en postbacks parciales. |
| Compilación Debug | **PASS** | MSBuild exit 0; `AspxMvc -> bin\AspxMvc.dll`; solo warnings preexistentes. |
| Assets | **PASS** | `perfiles-modern.css?v=20261210g`, `perfiles-modern.js?v=20261210f`, `usuarios-modern.css?v=20261210d`, `usuarios-modern.js?v=20261210c`. |

### 7.4 Integridad de datos

- `menuacceso`: 531 filas antes y después; usuario 54 = 35, usuario 75 = 23.
- No se envió el guardado de permisos ni el guardado de usuarios.
- La prueba de carga usó un archivo `.txt`; la validación rechazó antes de ejecutar la limpieza de clientes. No se ejecutó una importación válida.
- `CLIENTES` quedó en 2682; no se realizó ninguna importación válida.
- Las pruebas de búsqueda, selección, Nuevo y Cancelar no escriben datos.

---

## 8. Incidencias preexistentes / fuera de alcance

1. **Script de impresión del master:** `printWindow.document.write("…<meta charset="utf-8" />…")` genera un `SyntaxError` en todas las páginas que heredan de `Site1.Master`. Ya existía antes de esta intervención. No se modificó el master.
2. **Error interno de Telerik en postbacks parciales** (`RadAjaxPanel.updateHeadStyles` / `insertRule`), en recursos de Telerik. No proviene de los archivos nuevos.
3. **`gc_usuarios` ausente en la base local:** impide probar las sugerencias del autocompletado de Permisos Usuarios. La consulta del control no se modificó; en el entorno real la tabla existe.
4. **Sidebar móvil del master:** al colapsarlo en anchos ≤768 el contenido puede quedar en una columna estrecha. Es un comportamiento previo del master; las páginas se probaron con el contenido a su ancho normal y se apilan correctamente.
5. Los `alert()` nativos del codebehind se conservaron para no alterar el comportamiento.
6. **Nota de concurrencia:** durante la sesión aparecieron modificaciones en archivos SRI/Arrastre ajenos a esta tarea (`Clases/SriComprobantesApiClient.cs`, `GestionTributaria/ArrastreIvaSriService.cs`, `GestionTributaria/AnalisisArrastre.aspx` y su codebehind). No fueron tocados por esta modernización y no forman parte de este cambio.

---

## 9. Capturas

### Antes — Administración Usuarios
![Antes Administración Usuarios](antes-admin-light.png)

### Después — Administración Usuarios
![Después Administración Usuarios](despues-admin-light.png)

### Después — Búsqueda y resultados
![Búsqueda de usuarios](despues-admin-search.png)

### Después — Modo edición
![Modo edición](despues-admin-edit.png)

### Después — Formulario de cuenta
![Formulario de usuario](despues-admin-form.png)

### Después — Administración Usuarios en oscuro
![Administración Usuarios oscuro](despues-admin-dark.png)

### Después — Administración Usuarios en móvil
![Administración Usuarios móvil](despues-admin-movil.png)

### Antes — Permisos Usuarios
![Antes Permisos Usuarios](antes-permisos-light.png)

### Después — Permisos Usuarios
![Después Permisos Usuarios](despues-permisos-light.png)

### Después — Permisos cargados para un usuario
![Permisos del usuario](despues-permisos-user.png)

### Después — Permisos Usuarios en oscuro
![Permisos Usuarios oscuro](despues-permisos-dark.png)

### Después — Permisos Usuarios en móvil
![Permisos Usuarios móvil](despues-permisos-movil.png)

---

## 10. Confirmación de no modificación funcional

- No se modificó ningún `.cs`, diseñador, consulta, servicio, modelo, DTO, procedimiento, regla de seguridad o estructura de datos.
- Se conservaron todos los IDs, nombres, eventos de servidor, `AutoPostBack`, `OnClick`, `OnSelectedIndexChanging`, `OnSelectedIndexChanged`, `OnSelectedNodeChanged`, `DataSourceID`, `OnClientClick`, `PostBackTrigger`, `CheckedNodes` y ViewState.
- Se conservaron las 15 opciones de perfil, los 88 nodos del árbol, los 20 usuarios activos de la lista y las relaciones padre-hijo.
- Se conservó el orden de columnas del GridView, incluido `Cells[1]` como ID de usuario.
- Se conservó el formato de importación (`XLSM`, `XLSX`, `XLS`), la hoja `Inicio`, la limpieza previa y la transacción.
- No se añadieron cuentas, permisos, acciones ni campos.
- No se eliminó ninguna opción aunque no apareciera en la captura.

---

## 11. Clasificación final

| Área | Clasificación |
|---|---|
| Encabezados, tarjetas, búsqueda, tabla, carga masiva y formulario | **PASS** |
| Permisos: selector, árbol, checkboxes, contador y estados | **PASS** |
| Búsqueda y selección de usuarios | **PASS** |
| Carga masiva: selector visual y validación de formato | **PASS** |
| Importación válida de clientes | **NOT EXECUTED** (protegido) |
| Creación/actualización/activación de cuentas | **NOT EXECUTED** (protegido) |
| Carga exacta de permisos por usuario | **PASS** |
| Guardado de permisos (cableado) | **PASS** |
| Persistencia real de permisos | **NOT EXECUTED** (protegido) |
| Autocompletado de usuarios | **BLOCKED** por `gc_usuarios` ausente en la base local |
| Expandir/contraer en permisos | **NOT APPLICABLE** (`ShowExpandCollapse="False"`) |
| Modo claro / oscuro | **PASS** |
| Responsive | **PASS** |
| Compilación | **PASS** |
| Consola sin errores nuevos | **PASS con incidencias preexistentes** |
| **Resultado global** | **PASS** |
