<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Archivo.aspx.cs" Inherits="AspxMvc.GestionTributaria.Archivo" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<!DOCTYPE html>
<html>
<head runat="server">
    <title>Gestión de Tareas</title>
    <link href="https://fonts.googleapis.com/css2?family=Jost:wght@300;400;500&display=swap" rel="stylesheet">
    <style>
        body { font-family: 'Jost', sans-serif; background-color: #f0f2f5; }
        .container { padding: 20px; }

        /* --- FIX DE ALINEACIÓN: Esto hace que las líneas de media hora cuadren --- */
        .RadScheduler .rsContentTable td, 
        .RadScheduler .rsHoursHeader table td {
            height: 27px !important; /* Altura fija para que coincida con el texto de la izquierda */
            vertical-align: middle;
        }

        /* --- DISEÑO DEL POPUP MODERNO --- */
        .my-advanced-form {
            background: #ffffff !important;
            padding: 20px !important;
            border-radius: 8px !important;
            box-shadow: 0 10px 30px rgba(0,0,0,0.3) !important;
            width: 480px !important;
            border: 1px solid #ddd !important;
        }

        .my-advanced-form h3 { color: #007bff; margin: 0 0 15px 0; border-bottom: 1px solid #eee; padding-bottom: 8px; }
        .field-group { margin-bottom: 12px; }
        .field-label { font-size: 12px; font-weight: 500; color: #666; display: block; margin-bottom: 4px; }
        
        .time-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; margin-bottom: 15px; }

        .btn-container { margin-top: 15px; text-align: right; border-top: 1px solid #eee; padding-top: 15px; }
        .btn-action {
            padding: 8px 18px !important;
            font-size: 14px !important;
            border-radius: 4px !important;
            border: none !important;
            cursor: pointer !important;
            font-weight: 500 !important;
            color: white !important;
        }
        .btn-save { background-color: #e8f2ff !important; margin-right: 5px !important;  color: #1e527a;}
        .btn-cancel { background-color: #6c757d !important; }

        /* Sacar el popup del flujo para que no ensanche las celdas */
        .rsAdvancedEditForm, .rsAdvancedInsertForm {
            position: fixed !important;
            z-index: 100001 !important;
            background: none !important;
            border: none !important;
        }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <telerik:RadScriptManager ID="RadScriptManager1" runat="server" />

        <div class="container">
            <telerik:RadScheduler ID="RadScheduler1" runat="server"
                OnAppointmentInsert="RadScheduler1_AppointmentInsert"
                OnAppointmentUpdate="RadScheduler1_AppointmentUpdate"
                OnAppointmentDelete="RadScheduler1_AppointmentDelete"
                OnAppointmentCommand="RadScheduler1_AppointmentCommand"
                OnFormCreated="RadScheduler1_FormCreated"
                DataKeyField="tar_secuencial" DataSubjectField="tar_asunto"
                DataStartField="tar_inicio" DataEndField="tar_fin"
                Culture="es-EC" Height="700px" RenderMode="Lightweight" Skin="Silk"
                MinutesPerRow="30" 
                StartInAdvancedForm="true"
                OnClientFormCreated="OnClientFormCreated">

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
                        <div class="btn-container">
                            <asp:Button ID="InsertButton" runat="server" Text="Guardar Tarea" CommandName="Insert" CssClass="btn-action btn-save" />
                            <asp:Button ID="CancelButton" runat="server" Text="Cancelar" CommandName="Cancel" CausesValidation="false" CssClass="btn-action btn-cancel" />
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
                            <telerik:RadComboBox ID="ddlEstado" runat="server" Width="100%" />
                        </div>
                        <div class="btn-container">
                            <asp:Button ID="UpdateButton" runat="server" Text="Actualizar Tarea" CommandName="Update" CssClass="btn-action btn-save" />
                            <asp:Button ID="CancelButton" runat="server" Text="Cancelar" CommandName="Cancel" CausesValidation="false" CssClass="btn-action btn-cancel" />
                        </div>
                    </div>
                </AdvancedEditTemplate>
            </telerik:RadScheduler>
        </div>
    </form>

    <script type="text/javascript">
        function OnClientFormCreated(sender, args) {
            var container = args.get_container();
            if (container) {
                container.style.position = "fixed";
                container.style.top = "50%";
                container.style.left = "50%";
                container.style.transform = "translate(-50%, -50%)";
                container.style.zIndex = "100001";
                container.style.background = "none";
                container.style.border = "none";
            }
        }
    </script>
</body>
</html>