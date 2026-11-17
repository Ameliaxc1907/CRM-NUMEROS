<%@ Page Title="Solicitudes de Baja de Servicios" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="BajaServiciosSolicitudes.aspx.cs" Inherits="AspxMvc.GestionTributaria.BajaServiciosSolicitudes" %>
<%@ Register assembly="Telerik.Web.UI" namespace="Telerik.Web.UI" tagprefix="telerik" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/5.15.4/css/all.min.css" />
    <style type="text/css">
        .baja-shell { max-width: 1400px; margin: 0 auto; padding: 18px 20px 30px; }
        .baja-header { background: linear-gradient(135deg, #f8fbff, #eef5fc); border: 1px solid #d6e4f2; border-radius: 12px; padding: 18px 22px; margin-bottom: 16px; }
        .baja-header-kicker { font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .06em; color: #1d5fd1; }
        .baja-header h2 { margin: 4px 0 4px; font-size: 22px; font-weight: 800; color: #183653; }
        .baja-header p { margin: 0; font-size: 13px; color: #526a84; }
        .baja-tabs-bar { display: flex; gap: 8px; flex-wrap: wrap; margin: 0 0 16px; border-bottom: 2px solid #d6e4f2; padding-bottom: 10px; }
        .baja-tab-btn { display: inline-flex; align-items: center; gap: 7px; padding: 8px 16px; border-radius: 8px; border: 1px solid #c8d7e7; background: #fff; color: #244763; font-size: 13px; font-weight: 700; text-decoration: none; cursor: pointer; }
        .baja-tab-btn:hover { background: #f3f7fb; color: #1d5fd1; text-decoration: none; }
        .baja-tab-btn.is-active { background: #1d5fd1; border-color: #1d5fd1; color: #fff; }
        .baja-tab-badge { display: inline-flex; align-items: center; justify-content: center; min-width: 20px; height: 20px; padding: 0 6px; border-radius: 999px; font-size: 11px; font-weight: 700; background: rgba(29,95,209,.12); color: #1d5fd1; }
        .baja-tab-btn.is-active .baja-tab-badge { background: rgba(255,255,255,.22); color: #fff; }
        .baja-card { background: #fff; border: 1px solid #d6e4f2; border-radius: 12px; padding: 16px 18px; box-shadow: 0 4px 16px rgba(24,54,83,.05); }
        .baja-toolbar { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 12px; flex-wrap: wrap; }
        .baja-input { height: 36px; padding: 0 10px; border: 1px solid #bfd2e5; border-radius: 7px; color: #183653; background: #fff; font-size: 13px; }
        .baja-btn { display: inline-flex; align-items: center; gap: 6px; padding: 7px 13px; border-radius: 7px; font-size: 12px; font-weight: 700; text-decoration: none; border: 1px solid transparent; cursor: pointer; }
        .baja-btn-primary { background: #1d5fd1; color: #fff; border-color: #1d5fd1; }
        .baja-btn-primary:hover { background: #174da9; color: #fff; text-decoration: none; }
        .baja-btn-danger { background: #dc2626; color: #fff; border-color: #dc2626; }
        .baja-btn-danger:hover { background: #b91c1c; color: #fff; text-decoration: none; }
        .baja-btn-secondary { background: #fff; color: #334155; border-color: #cbd5e1; }
        .baja-btn-secondary:hover { background: #f1f5f9; color: #0f172a; text-decoration: none; }
        .baja-status-pill { display: inline-block; padding: 3px 8px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .baja-status-pend { background: #fef3c7; color: #92400e; }
        .baja-status-resp { background: #ffedd5; color: #9a3412; }
        .baja-status-aprob { background: #dbeafe; color: #1e40af; }
        .baja-status-ejec { background: #dcfce7; color: #166534; }
        .baja-status-rech { background: #fee2e2; color: #991b1b; }
        .baja-modal-backdrop { position: fixed; inset: 0; background: rgba(15, 23, 42, 0.55); z-index: 9999; display: flex; align-items: center; justify-content: center; padding: 16px; }
        .baja-modal-card { width: 100%; max-width: 500px; background: #fff; border-radius: 12px; box-shadow: 0 20px 45px rgba(15, 23, 42, 0.25); overflow: hidden; border: 1px solid #d6e4f2; }
        .baja-modal-head { padding: 14px 18px; background: #f8fbff; border-bottom: 1px solid #d6e4f2; }
        .baja-modal-head h4 { margin: 0; font-size: 16px; font-weight: 700; color: #183653; }
        .baja-modal-body { padding: 18px; font-size: 13px; color: #334155; }
        .baja-modal-foot { display: flex; justify-content: flex-end; gap: 8px; padding: 12px 18px; background: #f8fbff; border-top: 1px solid #d6e4f2; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="baja-shell">
            <div class="baja-header">
                <span class="baja-header-kicker">Autorización y Trazabilidad</span>
                <h2>Solicitudes de Baja de Servicios</h2>
                <p>Consulte el estado de sus solicitudes o gestione las aprobaciones asignadas a su coordinación.</p>
            </div>

            <div class="baja-tabs-bar" role="tablist">
                <asp:LinkButton ID="btnTabAsignadas" runat="server" CssClass="baja-tab-btn" OnClick="btnTabAsignadas_Click" Visible="False" CausesValidation="false">
                    <i class="fas fa-user-shield" aria-hidden="true"></i> Solicitudes Asignadas
                    <asp:Label ID="lblBadgePendientes" runat="server" CssClass="baja-tab-badge" Text="0" />
                </asp:LinkButton>
                <asp:LinkButton ID="btnTabMisSolicitudes" runat="server" CssClass="baja-tab-btn is-active" OnClick="btnTabMisSolicitudes_Click" CausesValidation="false">
                    <i class="fas fa-clipboard-list" aria-hidden="true"></i> Mis Solicitudes de Baja
                </asp:LinkButton>
            </div>

            <asp:Panel ID="pnlAsignadas" runat="server" Visible="False" CssClass="baja-card">
                <div class="baja-toolbar">
                    <div style="display:flex; align-items:center; gap:8px;">
                        <label for="ddlFiltroEstado" style="font-weight:700; font-size:12px; color:#183653; margin:0;">Estado:</label>
                        <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="baja-input" AutoPostBack="True" OnSelectedIndexChanged="ddlFiltroEstado_SelectedIndexChanged">
                            <asp:ListItem Value="PENDIENTES" Selected="True">Pendientes / Por ejecutar</asp:ListItem>
                            <asp:ListItem Value="PENDIENTE_APROBACION">Pendiente de aprobación</asp:ListItem>
                            <asp:ListItem Value="PENDIENTE_RESPONSABLE">Pendiente de responsable</asp:ListItem>
                            <asp:ListItem Value="APROBADA">Aprobada (pendiente ejecución)</asp:ListItem>
                            <asp:ListItem Value="EJECUTADA">Ejecutada</asp:ListItem>
                            <asp:ListItem Value="RECHAZADA">Rechazada</asp:ListItem>
                            <asp:ListItem Value="TODAS">Todas</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <asp:LinkButton ID="btnActualizarAsignadas" runat="server" CssClass="baja-btn baja-btn-secondary" OnClick="btnActualizarAsignadas_Click" CausesValidation="false">
                        <i class="fas fa-sync-alt" aria-hidden="true"></i> Actualizar
                    </asp:LinkButton>
                </div>

                <telerik:RadGrid ID="RadGridAsignadas" runat="server" RenderMode="Lightweight" AllowSorting="True" AutoGenerateColumns="False"
                    OnNeedDataSource="RadGridAsignadas_NeedDataSource" OnItemCommand="RadGridAsignadas_ItemCommand">
                    <MasterTableView DataKeyNames="IdSolicitud" NoMasterRecordsText="No hay solicitudes asignadas para mostrar.">
                        <Columns>
                            <telerik:GridBoundColumn DataField="IdSolicitud" HeaderText="N° SOL." UniqueName="IdSolicitud"><HeaderStyle Width="70px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ClienteNombre" HeaderText="CLIENTE" UniqueName="ClienteNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ClienteIdentificacion" HeaderText="IDENTIFICACIÓN" UniqueName="ClienteIdentificacion"><HeaderStyle Width="115px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ServicioNombre" HeaderText="SERVICIO" UniqueName="ServicioNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Proceso" HeaderText="VENTA / PROCESO" UniqueName="Proceso"><HeaderStyle Width="115px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="AreaCodigo" HeaderText="ÁREA" UniqueName="AreaCodigo"><HeaderStyle Width="105px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="SolicitanteNombre" HeaderText="SOLICITANTE" UniqueName="SolicitanteNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="FechaSolicitud" HeaderText="FECHA" UniqueName="FechaSolicitud" DataFormatString="{0:dd/MM/yyyy HH:mm}"><HeaderStyle Width="130px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MotivoSolicitud" HeaderText="MOTIVO" UniqueName="MotivoSolicitud"></telerik:GridBoundColumn>
                            <telerik:GridTemplateColumn HeaderText="ESTADO" UniqueName="EstadoSol">
                                <HeaderStyle Width="145px" />
                                <ItemTemplate>
                                    <span class='<%# ObtenerClaseEstadoSolicitud(Eval("Estado")) %>'><%# Eval("Estado") %></span>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridTemplateColumn HeaderText="ACCIONES" UniqueName="AccionesSol">
                                <HeaderStyle Width="185px" />
                                <ItemTemplate>
                                    <div style="display:flex; gap:6px; flex-wrap:wrap;">
                                        <asp:LinkButton ID="btnAprobar" runat="server" CommandName="AbrirAprobar" CommandArgument='<%# Eval("IdSolicitud") %>'
                                            CssClass="baja-btn baja-btn-primary" style="padding:4px 9px;"
                                            Visible='<%# PuedeAprobarORechazarFila(Eval("Estado"), Eval("UsuarioSolicitanteId")) %>' CausesValidation="false">Aprobar</asp:LinkButton>
                                        <asp:LinkButton ID="btnRechazar" runat="server" CommandName="AbrirRechazar" CommandArgument='<%# Eval("IdSolicitud") %>'
                                            CssClass="baja-btn baja-btn-danger" style="padding:4px 9px;"
                                            Visible='<%# PuedeAprobarORechazarFila(Eval("Estado"), Eval("UsuarioSolicitanteId")) %>' CausesValidation="false">Rechazar</asp:LinkButton>
                                        <asp:LinkButton ID="btnReintentar" runat="server" CommandName="ReintentarEjecucion" CommandArgument='<%# Eval("IdSolicitud") %>'
                                            CssClass="baja-btn baja-btn-primary" style="padding:4px 9px;"
                                            Visible='<%# string.Equals(Convert.ToString(Eval("Estado")), "APROBADA", StringComparison.OrdinalIgnoreCase) %>' CausesValidation="false">Reintentar baja</asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                        </Columns>
                    </MasterTableView>
                </telerik:RadGrid>
            </asp:Panel>

            <asp:Panel ID="pnlMisSolicitudes" runat="server" Visible="True" CssClass="baja-card">
                <telerik:RadGrid ID="RadGridMisSolicitudes" runat="server" RenderMode="Lightweight" AllowSorting="True" AutoGenerateColumns="False"
                    OnNeedDataSource="RadGridMisSolicitudes_NeedDataSource">
                    <MasterTableView DataKeyNames="IdSolicitud" NoMasterRecordsText="No ha generado solicitudes de desactivación.">
                        <Columns>
                            <telerik:GridBoundColumn DataField="IdSolicitud" HeaderText="N° SOL." UniqueName="IdSolicitud"><HeaderStyle Width="70px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ClienteNombre" HeaderText="CLIENTE" UniqueName="ClienteNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ServicioNombre" HeaderText="SERVICIO" UniqueName="ServicioNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Proceso" HeaderText="PROCESO" UniqueName="Proceso"><HeaderStyle Width="110px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="AreaCodigo" HeaderText="ÁREA" UniqueName="AreaCodigo"><HeaderStyle Width="105px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="FechaSolicitud" HeaderText="FECHA" UniqueName="FechaSolicitud" DataFormatString="{0:dd/MM/yyyy HH:mm}"><HeaderStyle Width="130px" /></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MotivoSolicitud" HeaderText="MOTIVO SOLICITUD" UniqueName="MotivoSolicitud"></telerik:GridBoundColumn>
                            <telerik:GridTemplateColumn HeaderText="ESTADO" UniqueName="EstadoMiSol">
                                <HeaderStyle Width="145px" />
                                <ItemTemplate>
                                    <span class='<%# ObtenerClaseEstadoSolicitud(Eval("Estado")) %>'><%# Eval("Estado") %></span>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridBoundColumn DataField="ResolutorNombre" HeaderText="RESUELTO POR" UniqueName="ResolutorNombre"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MotivoResolucion" HeaderText="OBSERVACIÓN / MOTIVO RESOLUCIÓN" UniqueName="MotivoResolucion"></telerik:GridBoundColumn>
                        </Columns>
                    </MasterTableView>
                </telerik:RadGrid>
            </asp:Panel>

            <asp:Panel ID="pnlModalResolucion" runat="server" Visible="False" CssClass="baja-modal-backdrop">
                <div class="baja-modal-card" role="dialog" aria-modal="true" aria-labelledby="lblTituloModalRes">
                    <div class="baja-modal-head">
                        <h4 id="lblTituloModalRes"><asp:Label ID="lblTituloResolucion" runat="server" Text="Confirmar resolución" /></h4>
                    </div>
                    <div class="baja-modal-body">
                        <asp:HiddenField ID="hfResolucionSolicitudId" runat="server" Value="" />
                        <asp:HiddenField ID="hfResolucionAccion" runat="server" Value="" />
                        <p style="margin:0 0 10px;"><asp:Label ID="lblMensajeResolucion" runat="server" /></p>
                        <label for="txtMotivoResolucion" style="display:block; font-weight:700; font-size:12px; color:#183653; margin-bottom:4px;">
                            <asp:Label ID="lblEtiquetaMotivo" runat="server" Text="Motivo / Comentario" />
                        </label>
                        <asp:TextBox ID="txtMotivoResolucion" runat="server" TextMode="MultiLine" Rows="3" MaxLength="500" CssClass="baja-input" style="width:100%; height:auto; padding:8px 10px; box-sizing:border-box;" />
                    </div>
                    <div class="baja-modal-foot">
                        <asp:LinkButton ID="btnCancelarResolucion" runat="server" CssClass="baja-btn baja-btn-secondary" OnClick="btnCancelarResolucion_Click" CausesValidation="false">Cancelar</asp:LinkButton>
                        <asp:LinkButton ID="btnConfirmarResolucion" runat="server" CssClass="baja-btn baja-btn-primary" OnClick="btnConfirmarResolucion_Click" OnClientClick="if(this.dataset.submitted==='1'){return false;}this.dataset.submitted='1';this.style.opacity='0.6';this.style.pointerEvents='none';" CausesValidation="false">Confirmar</asp:LinkButton>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </telerik:RadAjaxPanel>
</asp:Content>
