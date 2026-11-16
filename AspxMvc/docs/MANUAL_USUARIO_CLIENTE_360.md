# Manual breve de usuario — Cliente 360

## 1. Consultar un cliente
1. Ingresa a **Cliente 360** (`GestionTributaria/Xperticia360.aspx`) o accede desde **Oportunidades / Servicio al Cliente** mediante el botón **Ver en Cliente 360**.
2. Busca y selecciona el cliente en el selector superior.
3. En la pestaña **Resumen** verás:
   - **Indicadores clicables:** *Conversaciones*, *Eventos doc. / sistema*, *Compromisos (vigentes/vencidos)*, *Alertas abiertas* y *Preferencias activas*. Al hacer clic en cualquiera se abre **Gestiones** en la vista correspondiente.
   - **Qué hay que hacer:** tareas vigentes/vencidas, alertas abiertas y preferencias vigentes.
   - **Últimas conversaciones:** historial reciente de conversaciones reales (excluyendo eventos técnicos automáticos).

## 2. Registrar una interacción
1. Abre la pestaña **Gestiones** (o **Nueva atención**).
2. Elige el **Contexto**: *Conversación general del cliente (sin venta)* o *Conversación sobre una venta del cliente* (y contacto opcional).
3. Completa **Fecha y hora**, **Canal**, **Motivo** y **Título / asunto**.
4. En **Resumen de la conversación**:
   - Puedes insertar una **Plantilla** (*Llamada*, *Reunión*, *Seguimiento de devolución* o *Reclamo*) y completar la información confirmada.
   - Usa la barra de formato (**H3, H4, B, I, U, listas, tabla sencilla**). Límite: **2.000 caracteres** de texto.
5. Define el **Estado de seguimiento** (*En seguimiento* exige completar **Acuerdos / próxima acción**).
6. Opcionalmente adjunta un respaldo nuevo (se guarda en **Documentos**), vincula documentos existentes o marca **Etiquetas**, y pulsa **Guardar interacción**.

## 3. Buscar, filtrar y exportar
- En **Línea de tiempo**, cambia entre las vistas **Conversaciones**, **Actividad completa** (incluye eventos automáticos del sistema) y **Eventos documentales**.
- Usa la barra combinada para buscar por texto (insensible a tildes) o filtrar por rango de fechas, canal, motivo, estado, autor, venta y etiqueta. Usa **Limpiar filtros** para restablecer.
- Pulsa **Reporte Excel** o **Reporte PDF** en el encabezado para exportar los registros filtrados del cliente actual.

## 4. Corregir una interacción y consultar versiones
- Solo el autor o un administrador ve el botón **Corregir** en la tarjeta.
- Al guardar una corrección debes indicar el **Motivo de la corrección**. El sistema detecta si otra persona editó antes el registro y conserva todas las versiones en **Versiones (N)**.

## 5. Tareas, preferencias y alertas
- **+ Tarea:** crea o vincula una tarea en **Agenda / ToDo** (`gtToDo.aspx`). Los cambios de estado, reasignación o fecha realizados en Agenda se reflejan en Cliente 360.
- **+ Preferencia:** registra preferencias vigentes por cliente o contacto específico (conserva historial al sustituir o retirar).
- **+ Alerta / Avisos automáticos:** registra alertas manuales (*Abierta → Atendida → Resuelta*) con explicación obligatoria al resolver, separadas de los avisos automáticos calculados por causa vigente.
