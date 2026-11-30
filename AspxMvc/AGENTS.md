# Instruccion De Tokens

- Responde y trabaja usando el minimo posible de tokens sin perder rendimiento, claridad ni funcionalidad.
- Prioriza cambios pequenos, directos y faciles de revertir.

# Reglas De UI, Modulos Y Telerik (Area Legal)

- **Cero controles de Telerik:** No usar ni agregar controles Telerik (`RadMenu`, `RadGrid`, `RadComboBox`, `RadUpload`, etc.) en nuevos modulos o vistas; usar HTML5, CSS encapsulado y JavaScript estandar.
- **Jerarquia de z-index y desplegables:** En tarjetas apiladas verticalmente que contengan dropdowns/popovers, asignar `z-index` decreciente de arriba hacia abajo (ej. superior `z-index: 45`, inferior `z-index: 20`) para que ningun desplegable quede detras de otra tarjeta. Los modales deben estar por encima de la barra superior (`z-index: 10050`) y `SweetAlert2` (`.swal2-container`) por encima de todo (`z-index: 20000 !important`).
- **Aislamiento CSS (`.bj-scope` o equivalente):** Neutralizar gradientes, sombras y estilos de botones/inputs heredados de `Site1.Master` / `theme-polish.css` dentro de cada modulo nuevo.
- **Predictor inline con `Tab`:** En campos de texto con catalogo (paises, responsables, corresponsales, materias), usar texto fantasma inline con autocompletado por `Tab` (sin `<datalist>` nativo).
- **Solo SweetAlert2:** Nunca usar `alert()`, `confirm()` ni `prompt()` nativos; usar siempre `Swal.fire(...)` (asegurando el script `sweetalert2@11` en la pagina).

