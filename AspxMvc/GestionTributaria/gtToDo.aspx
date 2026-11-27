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
    <style>
        .dashboard-wrapper {
            display: grid;
            grid-template-columns: 1fr 550px;
            gap: 20px;
            padding: 20px;
            background-color: #f4f7f6;
        }

        .todo-panel {
            background: #ffffff;
            border-radius: 8px;
            border: 1px solid #e0e0e0;
            display: flex;
            flex-direction: column;
            height: 750px;
        }

        .calendar-section {
            background: #ffffff;
            border-radius: 8px;
            border: 1px solid #ddd;
            padding: 10px;
            box-shadow: 0 4px 10px rgba(0,0,0,0.05);
        }

        .todo-header {
            padding: 15px;
            background: #007bff;
            color: white;
            border-radius: 8px 8px 0 0;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        .todo-list-container {
            flex-grow: 1;
            overflow-y: auto;
            padding: 10px;
        }

        .todo-card {
            background: #fff;
            border: 1px solid #eee;
            border-left: 4px solid #28a745;
            padding: 10px;
            margin-bottom: 10px;
            border-radius: 4px;
            transition: transform 0.2s;
        }

            .todo-card.completed {
                opacity: 0.6;
                border-left-color: #6c757d;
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

            <div class="todo-panel">
                <div class="todo-header">
                    <h4 style="margin: 0;">To-Do Hoy</h4>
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
                        
                        <telerik:RadButton ID="btnUpdateTodo" runat="server" Text="💾" 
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
      </script>
    </form>
</body>
</html>
