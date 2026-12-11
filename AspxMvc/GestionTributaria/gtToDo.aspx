<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="gtToDo.aspx.cs" Inherits="AspxMvc.GestionTributaria.gtToDo" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Gestión de Tareas</title>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link href="~/Content/crm-dark-theme.css?v=20261127-dark-v4" rel="stylesheet" runat="server" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
    <script src="https://cdn.jsdelivr.net/npm/fullcalendar@6.1.15/index.global.min.js"></script>
    <script src="https://cdn.jsdelivr.net/npm/@fullcalendar/core@6.1.15/locales/es.global.min.js"></script>
    <style>
        * { box-sizing: border-box; }
        body {
            margin: 0;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            background-color: #f1f5f9;
            color: #0f172a;
        }
        .dashboard-wrapper {
            display: grid;
            grid-template-columns: minmax(0, 1fr) 430px;
            gap: 18px;
            padding: 18px;
            background-color: #f1f5f9;
            min-height: 100vh;
            align-items: start;
        }
        @media (max-width: 1024px) {
            .dashboard-wrapper {
                grid-template-columns: 1fr;
            }
        }

        .todo-panel {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.05);
            display: flex;
            flex-direction: column;
            height: 750px;
            overflow: hidden;
        }

        .calendar-section {
            background: #ffffff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            padding: 12px;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.05);
            overflow: hidden;
        }

        .todo-header {
            padding: 14px 16px;
            background: #1e40af;
            color: white;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }
        .todo-header-title {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        .todo-list-container {
            flex-grow: 1;
            overflow-y: auto;
            padding: 12px;
            background: #f8fafc;
        }

        .todo-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-left: 4px solid #1d4ed8;
            padding: 10px 12px;
            margin-bottom: 10px;
            border-radius: 10px;
            transition: box-shadow 0.15s ease, border-color 0.15s ease;
        }
        .todo-card:hover {
            box-shadow: 0 4px 10px rgba(15, 23, 42, 0.06);
        }

        .todo-card.completed {
            opacity: 0.72;
            border-left-color: #16a34a;
            background: #f8fafc;
        }

        /* FullCalendar Números One */
        #fcCalendar { min-height: 680px; }
        .fc .fc-toolbar-title { font-size: 1.05rem; font-weight: 700; color: #0f172a; text-transform: capitalize; }
        .fc .fc-button-primary { background-color: #1e40af; border-color: #1e40af; border-radius: 8px; font-size: 0.82rem; font-weight: 600; padding: 6px 11px; }
        .fc .fc-button-primary:hover, .fc .fc-button-primary:not(:disabled).fc-button-active { background-color: #1d4ed8; border-color: #1d4ed8; }
        .fc .fc-day-today { background-color: #eff6ff !important; }
        .fc .fc-event { border-radius: 6px; padding: 2px 5px; font-size: 0.78rem; cursor: pointer; border: none; }
        [data-theme="dark"] .fc .fc-toolbar-title { color: #f1f5f9; }
        [data-theme="dark"] .fc-theme-standard td, [data-theme="dark"] .fc-theme-standard th, [data-theme="dark"] .fc-theme-standard .fc-scrollgrid { border-color: #334155; }
        [data-theme="dark"] .fc .fc-day-today { background-color: rgba(29, 78, 216, 0.18) !important; }
        .calendar-section .RadScheduler {
            border: none !important;
            font-family: inherit !important;
        }
        .calendar-section .RadScheduler .rsHeader {
            background: #f8fafc !important;
            border: 1px solid #e2e8f0 !important;
            border-radius: 10px !important;
            padding: 6px 10px !important;
            margin-bottom: 10px !important;
        }
        .calendar-section .RadScheduler .rsHeader ul li a {
            border-radius: 7px !important;
            color: #334155 !important;
            font-weight: 500 !important;
        }
        .calendar-section .RadScheduler .rsHeader ul li.rsSelected a,
        .calendar-section .RadScheduler .rsHeader ul li a:hover {
            background: #1d4ed8 !important;
            color: #ffffff !important;
        }
        .calendar-section .RadScheduler .rsContentTable td,
        .calendar-section .RadScheduler .rsHorizontalHeaderTable th,
        .calendar-section .RadScheduler .rsVerticalHeaderTable th {
            border-color: #e2e8f0 !important;
        }
        .calendar-section .RadScheduler .rsTodayCell {
            background: #eff6ff !important;
        }
        .calendar-section .RadScheduler .rsAptContent {
            border-radius: 6px !important;
            font-size: 12px !important;
        }

        /* Modernización visual de controles Telerik en To-Do */
        .todo-panel .RadInput .riTextBox {
            border-radius: 8px !important;
            border: 1px solid #cbd5e1 !important;
            padding: 6px 10px !important;
            font-size: 13px !important;
        }
        .todo-panel .RadInput .riTextBox:focus {
            border-color: #1d4ed8 !important;
            box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.12) !important;
        }
        .todo-panel .RadButton {
            border-radius: 8px !important;
            font-weight: 600 !important;
        }
        [data-theme="dark"] body,
        [data-theme="dark"] .dashboard-wrapper {
            background-color: #0f172a;
            color: #e2e8f0;
        }
        [data-theme="dark"] .calendar-section,
        [data-theme="dark"] .todo-panel,
        [data-theme="dark"] .todo-card {
            background: #1e293b;
            border-color: #334155;
            color: #e2e8f0;
        }
        [data-theme="dark"] .todo-list-container {
            background: #0f172a;
        }

        .label-mini {
            font-size: 10px;
            font-weight: bold;
            color: #999;
            text-transform: uppercase;
            display: block;
        }

        /* Estilos Formulario Avanzado */
        .my-advanced-form {
            padding: 15px;
            width: 400px;
        }

        .field-group {
            margin-bottom: 10px;
        }

        .field-label {
            font-weight: bold;
            display: block;
            margin-bottom: 3px;
            font-size: 12px;
        }

        .time-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 10px;
        }
      /* Ocultar detalles por defecto */
.task-details {
    display: none;
    margin-top: 10px;
    padding-top: 10px;
    border-top: 1px dashed #eee;
}

/* Estilo para el asunto clickable */
.todo-header-row {
    display: flex;
    align-items: center;
    gap: 8px;
    cursor: pointer;
}

/* Indicador visual de que se puede desplegar */
.todo-header-row::after {
    content: '▼';
    font-size: 10px;
    color: #ccc;
    margin-left: auto;
}
.todo-header-row.is-open::after {
    content: '▲';
    color: #007bff;
}
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <telerik:RadScriptManager ID="RadScriptManager1" runat="server" />
        <%-- MinutesPerRow="30"--%>
        <div class="dashboard-wrapper">
            <div class="calendar-section">
                <asp:HiddenField ID="hdnCalendarEventsJson" runat="server" />
                <div id="fcCalendar"></div>
                <div style="display:none;">
                <telerik:RadScheduler ID="RadScheduler1" runat="server"
                    DataKeyField="tar_secuencial" DataSubjectField="tar_asunto"
                    DataStartField="tar_inicio" DataEndField="tar_fin"
                    Culture="es-EC" Height="750px" RenderMode="Lightweight" Skin="Windows7"
                    StartInAdvancedForm="true"
                    OnAppointmentInsert="RadScheduler1_AppointmentInsert"
                    OnAppointmentUpdate="RadScheduler1_AppointmentUpdate"
                    OnAppointmentDelete="RadScheduler1_AppointmentDelete"
                    OnAppointmentCommand="RadScheduler1_AppointmentCommand"
                    OnFormCreated="RadScheduler1_FormCreated" MinutesPerRow="30"
                    RowHeight="30">

                    <AdvancedInsertTemplate>
                        <div class="my-advanced-form">
                            <h3>Nueva Tarea</h3>
                            <div class="field-group">
                                <label class="field-label">Asunto:</label>
                                <telerik:RadTextBox ID="txtAsunto" runat="server" Width="100%" Text='<%# Bind("Subject") %>' />
                            </div>
                            <div class="time-grid">
                                <div>
                                    <label class="field-label">Inicio:</label>
                                    <telerik:RadDateTimePicker ID="dtpInicio" runat="server" Width="100%" SelectedDate='<%# Bind("Start") %>' />
                                </div>
                                <div>
                                    <label class="field-label">Fin:</label>
                                    <telerik:RadDateTimePicker ID="dtpFin" runat="server" Width="100%" SelectedDate='<%# Bind("End") %>' />
                                </div>
                            </div>
                            <div class="field-group">
                                <label class="field-label">Asignar a:</label>
                                <telerik:RadComboBox ID="ddlUsuarios" runat="server" Width="100%" />
                            </div>
                            <div class="field-group">
                                <label class="field-label">Estado:</label>
                                <telerik:RadComboBox ID="ddlEstado" runat="server" Width="100%">
                                    <Items>
                                        <telerik:RadComboBoxItem Text="Pendiente" Value="Pendiente" Selected="true" />
                                        <telerik:RadComboBoxItem Text="En Proceso" Value="En Proceso" />
                                        <telerik:RadComboBoxItem Text="Completada" Value="Completada" />
                                    </Items>
                                </telerik:RadComboBox>
                            </div>
                            <div style="margin-top: 15px;">
                                <asp:Button ID="InsertButton" runat="server" Text="Guardar" CommandName="Insert" />
                                <asp:Button ID="CancelButton" runat="server" Text="Cancelar" CommandName="Cancel" CausesValidation="false" />
                            </div>
                        </div>
                    </AdvancedInsertTemplate>

                    <AdvancedEditTemplate>
                        <div class="my-advanced-form">
                            <h3>Editar Tarea</h3>
                            <div class="field-group">
                                <label class="field-label">Asunto:</label>
                                <telerik:RadTextBox ID="txtAsunto" runat="server" Width="100%" Text='<%# Bind("Subject") %>' />
                            </div>
                            <div class="time-grid">
                                <div>
                                    <label class="field-label">Inicio:</label>
                                    <telerik:RadDateTimePicker ID="dtpInicio" runat="server" Width="100%" SelectedDate='<%# Bind("Start") %>' />
                                </div>
                                <div>
                                    <label class="field-label">Fin:</label>
                                    <telerik:RadDateTimePicker ID="dtpFin" runat="server" Width="100%" SelectedDate='<%# Bind("End") %>' />
                                </div>
                            </div>
                            <div class="field-group">
                                <label class="field-label">Asignar a:</label>
                                <telerik:RadComboBox ID="ddlUsuarios" runat="server" Width="100%" />
                            </div>
                            <div class="field-group">
                                <label class="field-label">Estado:</label>
                                <telerik:RadComboBox ID="ddlEstado" runat="server" Width="100%">
                                    <Items>
                                        <telerik:RadComboBoxItem Text="Pendiente" Value="Pendiente" />
                                        <telerik:RadComboBoxItem Text="En Proceso" Value="En Proceso" />
                                        <telerik:RadComboBoxItem Text="Completada" Value="Completada" />
                                    </Items>
                                </telerik:RadComboBox>
                            </div>
                            <div style="margin-top: 15px;">
                                <asp:Button ID="UpdateButton" runat="server" Text="Actualizar" CommandName="Update" />
                                <asp:Button ID="CancelButton" runat="server" Text="Cancelar" CommandName="Cancel" CausesValidation="false" />
                            </div>
                        </div>
                    </AdvancedEditTemplate>
                </telerik:RadScheduler>
                </div>
            </div>

            <div class="todo-panel">
                <div class="todo-header">
                    <div class="todo-header-title">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m3 17 2 2 4-4"></path><path d="m3 7 2 2 4-4"></path><path d="M13 6h8"></path><path d="M13 12h8"></path><path d="M13 18h8"></path></svg>
                        <h4 style="margin: 0; font-size: 15px; font-weight: 600;">To-Do Hoy</h4>
                    </div>
                    <telerik:RadButton ID="btnOpenQuick" runat="server" Text="+" AutoPostBack="false" OnClientClicked="showQuickInput" />
                </div>

                <div id="quickInput" style="display: none; padding: 15px; background: #f9f9f9; border-bottom: 1px solid #ddd;">
                    <span class="label-mini">Asunto:</span>
                    <telerik:RadTextBox ID="txtNewTaskAsunto" runat="server" Width="100%" />
                    <div class="time-grid" style="margin-top: 10px;">
                        <telerik:RadDateTimePicker ID="dtpNewInicio" runat="server" Width="100%" />
                        <telerik:RadDateTimePicker ID="dtpNewFin" runat="server" Width="100%" />
                    </div>
                    <div style="margin-top: 10px;">
                        <telerik:RadComboBox ID="ddlNewUser" runat="server" Width="100%" />
                    </div>
                    <div style="text-align: right; margin-top: 10px;">
                        <telerik:RadButton ID="btnSaveQuick" runat="server" Text="Crear" OnClick="btnSaveQuick_Click" Primary="true" />
                    </div>
                </div>

         <div class="todo-list-container">
    <asp:Repeater ID="rptTodoList" runat="server" OnItemDataBound="rptTodoList_ItemDataBound">
        <ItemTemplate>
            <div class='<%# "todo-card " + (Eval("tar_estado").ToString() == "Completada" ? "completed" : "") %>'>
                
                <div class="todo-header-row" onclick="toggleTaskDetails(this)">
                    <div style="display: flex; align-items: center; gap: 8px; width: 100%;">
                        <asp:CheckBox ID="chkTask" runat="server" AutoPostBack="true" 
                            OnCheckedChanged="chkTask_CheckedChanged"
                            Checked='<%# Eval("tar_estado").ToString() == "Completada" %>' 
                            ToolTip='<%# Eval("tar_secuencial") %>' 
                            onclick="event.stopPropagation();" />
                        
                        <telerik:RadTextBox ID="txtTodoAsunto" runat="server" Width="100%" 
                            Text='<%# Eval("tar_asunto") %>' 
                            OnClientClicking="stopTelerikProp" />
                        
                        <telerik:RadButton ID="btnUpdateTodo" runat="server" Text="Guardar" 
                            OnClick="btnUpdateTodo_Click" 
                            CommandArgument='<%# Eval("tar_secuencial") %>' 
                            OnClientClicking="stopTelerikProp" />
                    </div>
                </div>

                <div class="task-details">
                    <span class="label-mini">Fechas:</span>
                    <div class="time-grid">
                        <telerik:RadDateTimePicker ID="dtpTodoInicio" runat="server" Width="100%" SelectedDate='<%# Eval("tar_inicio") %>' />
                        <telerik:RadDateTimePicker ID="dtpTodoFin" runat="server" Width="100%" SelectedDate='<%# Eval("tar_fin") %>' />
                    </div>
                    <div style="margin-top: 8px;">
                        <span class="label-mini">Responsable:</span>
                        <telerik:RadComboBox ID="ddlTodoUser" runat="server" Width="100%" />
                    </div>
                    <asp:PlaceHolder ID="phOrigenCliente360" runat="server" Visible='<%# Convert.ToInt32(Eval("Cliente360Id")) > 0 %>'>
                        <div style="margin-top: 8px;">
                            <a href='<%# ResolveUrl("~/GestionTributaria/Xperticia360.aspx?idCliente=" + Eval("Cliente360Id")) %>' onclick="event.stopPropagation();" style="font-size:12px;font-weight:700;color:#1237e8;text-decoration:none;">
                                Ver conversación en Cliente 360 (#<%# Eval("Atencion360Id") %>)
                            </a>
                        </div>
                    </asp:PlaceHolder>
                </div>

            </div>
        </ItemTemplate>
    </asp:Repeater>
</div>
            </div>
        </div>

      <script>
          function showQuickInput() {
              var div = document.getElementById("quickInput");
              div.style.display = div.style.display === "none" ? "block" : "none";
          }

          // Evita que el clic en los controles de Telerik active el despliegue
          function stopTelerikProp(sender, args) {
              var ev = args.get_domEvent();
              if (ev) {
                  ev.stopPropagation();
              }
          }

          // Maneja el despliegue del acordeón
          function toggleTaskDetails(headerElement) {
              // Buscamos el div de detalles que está justo después del header
              var details = headerElement.nextElementSibling;

              if (details.style.display === "block") {
                  details.style.display = "none";
                  headerElement.classList.remove("is-open");
              } else {
                  details.style.display = "block";
                  headerElement.classList.add("is-open");
              }
          }

          document.addEventListener("DOMContentLoaded", function () {
              var calEl = document.getElementById("fcCalendar");
              var hdn = document.getElementById("<%= hdnCalendarEventsJson.ClientID %>");
              if (!calEl || typeof FullCalendar === "undefined") return;

              var raw = [];
              try { raw = hdn && hdn.value ? JSON.parse(hdn.value) : []; } catch (e) { raw = []; }
              var now = new Date();
              var events = raw.map(function (ev) {
                  var isDone = (ev.estado || "").toLowerCase() === "completada";
                  var endDt = ev.end ? new Date(ev.end) : null;
                  var isOverdue = !isDone && endDt && endDt < now;
                  return {
                      id: String(ev.id),
                      title: ev.title || "(Sin asunto)",
                      start: ev.start,
                      end: ev.end,
                      backgroundColor: isDone ? "#16a34a" : (isOverdue ? "#d97706" : "#1d4ed8"),
                      borderColor: isDone ? "#15803d" : (isOverdue ? "#b45309" : "#1e40af"),
                      textColor: "#ffffff",
                      extendedProps: ev
                  };
              });

              var calendar = new FullCalendar.Calendar(calEl, {
                  locale: "es",
                  initialView: "timeGridWeek",
                  height: 700,
                  nowIndicator: true,
                  selectable: true,
                  slotLabelFormat: { hour: "2-digit", minute: "2-digit", hour12: false },
                  eventTimeFormat: { hour: "2-digit", minute: "2-digit", hour12: false },
                  headerToolbar: {
                      left: "prev,next today",
                      center: "title",
                      right: "dayGridMonth,timeGridWeek,timeGridDay,listWeek"
                  },
                  buttonText: {
                      today: "Hoy",
                      month: "Mes",
                      week: "Semana",
                      day: "Día",
                      list: "Agenda"
                  },
                  events: events,
                  dateClick: function (info) {
                      var qi = document.getElementById("quickInput");
                      if (qi) qi.style.display = "block";
                      try {
                          var dStart = $find("<%= dtpNewInicio.ClientID %>");
                          var dEnd = $find("<%= dtpNewFin.ClientID %>");
                          if (dStart && info.date) {
                              dStart.set_selectedDate(info.date);
                              if (dEnd) dEnd.set_selectedDate(new Date(info.date.getTime() + 30 * 60000));
                          }
                      } catch (e) { }
                  },
                  eventClick: function (info) {
                      var id = info.event.id;
                      var btn = document.querySelector(".todo-card [title='" + id + "']");
                      var card = btn ? btn.closest(".todo-card") : null;
                      if (card) {
                          card.scrollIntoView({ behavior: "smooth", block: "center" });
                          var hdr = card.querySelector(".todo-header-row");
                          var det = card.querySelector(".task-details");
                          if (hdr && det && det.style.display !== "block") {
                              toggleTaskDetails(hdr);
                          }
                          card.style.boxShadow = "0 0 0 3px rgba(29, 78, 216, 0.35)";
                          setTimeout(function () { card.style.boxShadow = ""; }, 1800);
                      }
                  }
              });
              calendar.render();
          });
      </script>
    </form>
</body>
</html>
