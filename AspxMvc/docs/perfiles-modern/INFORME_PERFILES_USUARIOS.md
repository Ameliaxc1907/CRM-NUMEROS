# Modernización visual — Administración de perfiles de usuarios

**Sistema:** Números One · **Módulo:** Configuración → Usuarios → Perfiles
**Fecha de intervención:** 2026-12-10
**Entorno de prueba:** IIS Express local (`http://localhost:8081`), SQL Server local (`db_aab800_numerosacesores`), Microsoft Edge/Chrome 158 (headless), .NET Framework 4.8.
**Alcance:** exclusivamente presentación. No se modificaron reglas de negocio, permisos, consultas, servicios, modelos, postbacks ni datos.

---

## 1. Archivos auditados

| Archivo | Revisión realizada |
|---|---|
| `PaginasUsuarios/Perfiles.aspx` | Página, jerarquía de paneles, controles y eventos. |
| `PaginasUsuarios/Perfiles.aspx.cs` | Carga de perfiles/permisos, armado recursivo del árbol, guardado y eventos de servidor. |
| `PaginasUsuarios/Perfiles.aspx.designer.cs` | IDs y tipos de los controles. |
| `Site1.Master` | `RadSkinManager`, `RadFormDecorator`, `ScriptManager`, tema, sidebar y topbar. |
| `Site1.Master.cs` | Sesión, título de página, carga de menú y visibilidad del enlace de ordenamiento. |
| `Content/theme-polish.css` | Estilos globales de Telerik (`RadForm_Silk`, `.rfdRealInput`, botones, headings). |
| `Content/crm-dark-theme.css` | Variables y overrides de modo oscuro. |
| `Scripts/crm-theme.js` | Cambio de tema, `data-theme` y `localStorage["crm-theme"]`. |
| `Web.config` | Cadena de conexión usada por `SqlTipo` y por `Clases.sqlMetodos`. |
| `PaginasUsuarios/OrdenSidebar.aspx` | Solo el enlace de navegación; no se modificó ni se auditó su lógica interna. |
| `Clases/sqlMetodos.cs` | Dependencia de acceso a datos usada por el codebehind (sin cambios). |
| `Clases/SidebarAdministrativo.cs` | Invocado por `CrearDataSet()` para registrar los menús (sin cambios). |

**No se modificó ningún archivo `.cs`, ni el diseñador, ni consultas, ni la base de datos.**

---

## 2. Controles, IDs, eventos y dependencias encontradas

| Control | Tipo real | ID / evento | Dependencia que impide retirarlo |
|---|---|---|---|
| `TreeView1` | `System.Web.UI.WebControls.TreeView` (ASP.NET, no Telerik) | `ShowCheckBoxes="All"`, `ImageSet="Arrows"`, `CheckedNodes` | ViewState, `CheckedNodes`, `TreeNode.Checked`, `_ExpandState`, postback de checkboxes, selección de nodo.
| `ddlTIpoUsuario` | `DropDownList` | `AutoPostBack="True"`, `OnSelectedIndexChanged="ddlTIpoUsuario_SelectedIndexChanged"` | Postback, ViewState, `SelectedValue`, `SqlTipo`.
| `SqlTipo` | `SqlDataSource` | `SELECT descripcion, idTipoUsuario FROM USUARIOTIPO WHERE estado='true'` | Origen de las 15 opciones de perfil.
| `grabar` | `Button` | `OnClick="grabar_Click"` | Guardado: `delete from perfiles` + `insert` por cada `CheckedNode`.
| `RadAjaxPanel1` | Telerik | Envuelve el contenido | Postbacks parciales de cambio de perfil y guardado.
| `RadAjaxLoadingPanel1` | Telerik | `Modal="True"` | Indicador de carga del postback parcial.
| `OrdenSidebarLink` | `HyperLink` | `NavigateUrl="~/PaginasUsuarios/OrdenSidebar.aspx"` | Acción existente; visible solo cuando `Session["tipouser"] == "1"`.
| `RadFormDecorator1` | Telerik (master) | `Skin="Silk"`, `DecoratedControls="All"` | Convierte los checkboxes reales en `input.rfdRealInput` + `label.rfdCheckbox...`.

### Lógica del árbol y del guardado (sin cambios)

- `CrearDataSet()` consulta `menu` (`descripcion`, `id`, `padrearbol`) con un caso especial para `gestiontributaria/historialdevueltas.aspx`.
- `CrearNodosDelPadre()` arma la jerarquía recursivamente; `TreeNode.Value` es el `id` del menú.
- `cargaPerfil()` y `RecorrerNodos()` marcan los nodos cuyo `idMenu` existe en `PERFILES` para el perfil seleccionado.
- `limpiar()` desmarca todo antes de cargar otro perfil.
- `grabar_Click()` elimina las filas del perfil y vuelve a insertar cada nodo marcado (`TreeView1.CheckedNodes`).
- El árbol renderizado tiene **88 nodos** (31 módulos raíz, 53 hijos, 4 nietos; profundidad máxima 2), aunque la tabla `menu` tiene 101 filas: 13 filas no son alcanzables por la jerarquía existente. Este comportamiento es previo y no se alteró.

---

## 3. Componentes Telerik identificados y decisión

| Componente | Decisión | Justificación |
|---|---|---|
| `RadAjaxPanel1` | **Conservado** | Es infraestructura de postback parcial. Sustituirlo por `UpdatePanel` o postback completo cambiaría el comportamiento y exigiría tocar codebehind.
| `RadAjaxLoadingPanel1` | **Conservado** | Solo se le ajustó la presentación mediante CSS; no participa en la lógica.
| `RadFormDecorator1` (master) | **Conservado** | Es global del master. Para esta página se neutralizó su apariencia en el árbol: se ocultan sus `label` decorativas y se estiliza el `input` real. No se modificó el master.
| `RadSkinManager1` / `RadStyleSheetManager` (master) | **Conservados** | Afectan a todo el sistema; no se tocaron.
| `TreeView1` | **Conservado y re-estilizado** | No es Telerik, pero es el control que sostiene `CheckedNodes`, ViewState y el postback. Se reemplazó únicamente su apariencia (tablas, imágenes, checkboxes) por CSS/JS nativo.
| `ddlTIpoUsuario`, `SqlTipo`, `grabar`, `OrdenSidebarLink` | **Conservados** | Se cambió solo su clase/markup visual; IDs, eventos y comportamiento intactos.

**No se eliminó ningún control de servidor.** No se crearon inputs duplicados: los checkboxes visibles son los mismos `<input type="checkbox">` que envía el formulario; la leyenda y los iconos son elementos decorativos sin `name` ni valor.

---

## 4. Archivos modificados / nuevos

| Archivo | Cambio |
|---|---|
| `PaginasUsuarios/Perfiles.aspx` | Nuevo markup visual, paneles, encabezado, selector, guía y árbol; mismas IDs/eventos/DataSource. |
| `AspxMvc.csproj` | Se agregaron los dos archivos nuevos como `Content`. |
| `Content/perfiles-modern.css` | **Nuevo.** Estilos encapsulados en `.pf-page` / `#pfProfilesPage`, con variables del tema y modo oscuro. |
| `Scripts/perfiles-modern.js` | **Nuevo.** Mejora progresiva: iconos de módulo, estado `aria`, contador, sincronización de filas y re-ejecución tras postbacks de `RadAjaxPanel`. |
| `docs/perfiles-modern/…` | **Nuevo.** Informe y capturas de evidencia. |

---

## 5. Mejoras visuales implementadas

- **Encabezado:** jerarquía tipográfica, kicker con icono, título, descripción, chip “Módulo de Seguridad” y acción secundaria “Ordenar sidebar por perfil” con icono. Se conserva el `HyperLink` y su visibilidad por perfil.
- **Distribución:** dos columnas equilibradas en escritorio (tipos de usuario + guía, permisos del perfil) y apilado vertical en anchos menores. La tarjeta lateral iguala la altura del panel de permisos.
- **Selector:** `select` nativo con flecha personalizada, altura uniforme, foco visible, hover, disabled y contraste en ambos temas. Las 15 opciones y el autopostback se mantienen.
- **Árbol:** filas con hover, separación por niveles, iconos de módulo (31 raíces), viñetas para hijos, tipografía por profundidad, checkbox nativo de 18 px con check SVG, estados focus/hover/checked, contador “38 de 88 asignados” y scroll interno.
- **Checkboxes:** se ocultaron las `label` decorativas de Telerik y se estilizó el `input` real (`appearance:none`), sin duplicar controles ni valores. Se neutralizó el `margin-bottom:auto` que `RadFormDecorator` aplica a los `label`.
- **Modo oscuro:** variables `--crm-*` del tema; el árbol, selector, botones, bordes y textos cambian automáticamente. Se verificó también el botón de tema del topbar.
- **Accesibilidad:** `aria-label` en checkboxes, `aria-expanded`/`aria-label` en nodos expandibles, foco visible, iconos decorativos `aria-hidden`, contador con `aria-live`.
- **Estados no presentes en la lógica actual:** no existe selección parcial ni cascada padre‑hijo, ni permisos deshabilitados en este árbol. No se inventaron: el estado se comunica con el checkbox, el texto y el contador, no solo con color. El árbol real tiene 3 niveles (31 módulos, 53 hijos, 4 nietos); no se creó un cuarto nivel.
- **Sin JavaScript:** el CSS por sí solo mantiene el árbol usable; las flechas usan `:has()` como respaldo y JS sincroniza el estado cuando está disponible.

---

## 6. Resultados de pruebas

### 6.1 Carga y estructura

| Prueba | Resultado | Evidencia |
|---|---|---|
| Página responde 200 tras la modernización | **PASS** | HTTP 200, 172.698 bytes. |
| 88 nodos renderizados | **PASS** | DOM: 88 checkboxes. |
| 31 módulos raíz / 16 nodos expandibles | **PASS** | 31 iconos, 16 toggles. |
| 15 opciones de perfil intactas | **PASS** | Mismos `value` 1…18 (15 opciones). |
| Administrador inicia con 38 permisos | **PASS** | “38 de 88 asignados”. |
| Sin controles/inputs duplicados | **PASS** | 88 inputs, un `name` por nodo. |

### 6.2 Comparación exacta contra la página original

Se renderizó la versión original desde `HEAD` en una URL temporal, con la misma sesión SQL, y se recorrieron los 15 perfiles en ambas versiones comparando los 88 nodos y los conjuntos de permisos marcados.

| Perfil | Nodos orig./nuevo | Marcados orig./nuevo | Resultado |
|---|---|---|---|
| 1 ADMINISTRADOR | 88 / 88 | 38 / 38 | **PASS** |
| 2 COORDINADOR COMERCIAL | 88 / 88 | 22 / 22 | **PASS** |
| 3 ASESOR COMERCIAL | 88 / 88 | 22 / 22 | **PASS** |
| 4 COORDINADOR ANÁLISIS | 88 / 88 | 7 / 7 | **PASS** |
| 5 TELEMERCADEO | 88 / 88 | 15 / 15 | **PASS** |
| 6 CONTABILIDAD | 88 / 88 | 5 / 5 | **PASS** |
| 7 ADMINISTRATIVO | 88 / 88 | 16 / 16 | **PASS** |
| 8 EJECUTIVO DE CUENTA | 88 / 88 | 15 / 15 | **PASS** |
| 10 ANALISTA | 88 / 88 | 7 / 7 | **PASS** |
| 13 GERENCIA GENERAL | 88 / 88 | 33 / 33 | **PASS** |
| 14 COBRANZA | 88 / 88 | 2 / 2 | **PASS** |
| 15 LEGAL | 88 / 88 | 0 / 0 | **PASS** |
| 16 ASISTENTE CONTABLE | 88 / 88 | 5 / 5 | **PASS** |
| 17 SISTEMAS | 88 / 88 | 0 / 0 | **PASS** |
| 18 PRACTICANTE | 88 / 88 | 0 / 0 | **PASS** |

**15/15 PASS.** Los textos y el orden de los 88 nodos también coinciden. No hay mezcla de selecciones al cambiar de perfil.

> Nota: el perfil 14 tiene 15 filas en `PERFILES`, pero 1 referencia un menú inexistente y 12 corresponden a nodos no alcanzables del árbol actual; la página original también muestra 2. Es comportamiento previo de datos/jerarquía, no de la modernización.

### 6.3 Interacción del árbol

| Prueba | Resultado | Detalle |
|---|---|---|
| Expandir/contraer | **PASS** | `aria-expanded` y chevron se sincronizan; se conservan 88 nodos y 38 marcas. |
| No recarga al expandir/contraer | **PASS** | Marcador JS intacto (evento cliente). |
| Marcar/desmarcar permiso | **PASS** | Contador pasa a 39/88 y vuelve a 38/88; fila resaltada. |
| Cambiar de perfil repetidamente | **PASS** | Postback parcial; sin mezcla; se re-aplican iconos y contador. |
| Estado de expansión del TreeView | **PASS** | `_ExpandState` presente; sin pérdida de nodos. |

### 6.4 Guardado

| Prueba | Resultado | Detalle |
|---|---|---|
| Cableado del botón | **PASS** | `__doPostBack('ctl00$MainContent$grabar','')`; `FormData` contiene los 38 checkboxes reales; ID y texto conservados. |
| Guardado real sin cambios de datos | **PASS** | Perfil 17 (SISTEMAS, 0 permisos): alert “Transacción Exitosa”, UI 0/88, `PERFILES` del perfil 17 = 0 y total `PERFILES` = 200 antes y después. |
| Persistencia con cambios de permisos | **NOT EXECUTED** | Se evitó deliberadamente por la restricción de no modificar permisos/datos. El camino de guardado se validó con el caso de 0 filas y el codebehind no fue modificado. |

### 6.5 Tema, responsive y accesibilidad

| Prueba | Resultado | Detalle |
|---|---|---|
| Modo claro | **PASS** | Captura `despues-light.png`. |
| Modo oscuro | **PASS** | Captura `despues-dark.png`; checkboxes, selector y textos legibles. |
| Botón de tema del topbar | **PASS** | `dark → light` y `light → dark` sin recargar la página. |
| Hover de fila | **PASS** | Fondo `#eaf3f8` en claro; se conserva el estado. |
| Foco de checkbox | **PASS** | Anillo de foco visible (`box-shadow` de 3 px). |
| 1366×768 | **PASS** | Sin scroll horizontal. |
| 1024×768 | **PASS** | Una columna; tarjetas laterales en 2 columnas; árbol debajo. |
| 768×1024 | **PASS** | Sin scroll horizontal; árbol a ancho completo. |
| 390×844 | **PASS** | Paneles apilados; botón Guardar a ancho completo; sin desbordes. |

### 6.6 Compilación y consola

| Prueba | Resultado | Detalle |
|---|---|---|
| Compilación MSBuild | **PASS** | `AspxMvc.csproj` compiló con exit code 0; solo warnings preexistentes del proyecto. |
| Carga de assets | **PASS** | `perfiles-modern.css?v=20261210f` y `perfiles-modern.js?v=20261210c` responden 200. |
| Errores del nuevo JS | **PASS** | Ningún error atribuido a `perfiles-modern.js` ni al CSS. |

---

## 7. Hallazgos preexistentes (fuera del alcance)

1. **Error de sintaxis en el script de impresión del master.** En todas las páginas que heredan de `Site1.Master` se genera `printWindow.document.write("…<meta charset="utf-8" />…")` con comillas dobles dentro de una cadena doble; el navegador registra `SyntaxError: missing ) after argument list` (línea 743). Se comprobó que ya existía en el render original, antes de esta intervención. Afecta a `imprimirCobranzaElemento`/`cobranzaSyncAutocomplete` del master. **No se modificó el master por estar fuera del alcance.**
2. **Colapso del menú lateral en móvil.** Al activar `app-sidebar-collapsed` en anchos ≤768, el grid `.app-workspace` deja el contenido en una columna de ~72 px. Es un comportamiento previo del master que afecta a todos los módulos. La página se probó con el contenido a su ancho normal y apila correctamente sus paneles.
3. **Perfil 14 con filas no visibles.** Ver nota de la sección 6.2. Original y moderno muestran el mismo resultado.
4. **`alert()` nativo del codebehind** en el guardado existente. No se reemplazó por SweetAlert2 para no alterar el comportamiento ni el codebehind.

Ninguno de estos hallazgos fue introducido por esta modernización.

---

## 8. Capturas

### Antes — modo claro
![Antes modo claro](antes-light.png)

### Después — modo claro
![Después modo claro](despues-light.png)

### Antes — modo oscuro
![Antes modo oscuro](antes-dark.png)

### Después — modo oscuro
![Después modo oscuro](despues-dark.png)

### Después — móvil (390×844)
![Después móvil](despues-movil.png)

> Las capturas “antes” se generaron desde la página original (`HEAD`) con la misma sesión y datos; las “después” con el código final. Resolución de escritorio: 1919×1020.

---

## 9. Confirmación de no modificación funcional

- No se modificó `Perfiles.aspx.cs` ni `Perfiles.aspx.designer.cs`.
- Se conservaron los IDs `ddlTIpoUsuario`, `SqlTipo`, `TreeView1`, `grabar`, `OrdenSidebarLink`, `RadAjaxPanel1`, `RadAjaxLoadingPanel1`.
- Se conservaron `AutoPostBack`, `OnSelectedIndexChanged`, `OnClick`, `DataSourceID`, `DataTextField`, `DataValueField`, `ShowCheckBoxes`, `ImageSet`, `NodeStyle`, ViewState y `CheckedNodes`.
- No cambiaron: reglas de perfiles, permisos, menú, relaciones padre‑hijo, consultas, servicios, modelos, DTO, base de datos, seguridad, navegación ni orden del sidebar.
- No se ejecutó SQL de escritura sobre permisos. La única prueba de guardado fue sobre un perfil sin permisos y afectó 0 filas; el total de `PERFILES` permaneció en 200.
- No se crearon perfiles ni permisos nuevos.
- No se eliminó ninguna opción del árbol: los 88 nodos y sus marcas coinciden con la versión original para todos los perfiles.

---

## 10. Clasificación final

| Área | Clasificación |
|---|---|
| Modernización visual (encabezado, paneles, selector, árbol, checkboxes, temas) | **PASS** |
| Preservación de nodos, jerarquía y permisos (15/15 perfiles) | **PASS** |
| Cambio de perfil / carga de permisos | **PASS** |
| Expandir / contraer | **PASS** |
| Marcado / desmarcado y contador | **PASS** |
| Guardado (cableado y caso sin datos) | **PASS** |
| Persistencia con cambios reales de permisos | **NOT EXECUTED** (protegido por la restricción de no alterar datos) |
| Enlace “Ordenar sidebar por perfil” | **PASS en DOM / NOT EXECUTED en navegación** (misma URL, ID y visibilidad; no se modificó su lógica) |
| Modo claro / oscuro / cambio de tema | **PASS** |
| Responsive y ausencia de scroll horizontal | **PASS** |
| Compilación | **PASS** |
| Consola sin errores nuevos | **PASS** (no hay errores atribuidos a los archivos nuevos; persisten el error de impresión del master y un error interno de Telerik al procesar estilos en postbacks parciales) |
| Incidencias del master fuera de alcance | **BLOCKED / fuera de alcance** |
| **Resultado global de la sección** | **PASS** |
