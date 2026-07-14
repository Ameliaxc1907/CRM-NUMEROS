<%@ Page Title="Gestion de cartera" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GestionCartera.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.GestionCartera" %>
<%@ Register Src="~/Controls/AccionesCobranza.ascx" TagPrefix="uc" TagName="AccionesCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-page {
            padding: 18px;
        }

        .cob-page h1 {
            margin: 0 0 16px;
            color: #163447;
            font-size: 25px;
            font-weight: 900;
        }

        .cob-note,
        .cob-message {
            padding: 10px 12px;
            border-radius: 8px;
            margin-bottom: 14px;
            font-size: 13px;
        }

        .cob-note {
            background: #fff8db;
            color: #6b5a09;
            border: 1px solid #ecd46b;
        }

        .cob-message {
            background: #eaf8ef;
            color: #1d5d35;
            border: 1px solid #95d0a8;
        }

        .cob-filters {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 16px;
            padding: 16px;
            border: 1px solid #d6e2ea;
            border-radius: 10px;
            background: #ffffff;
        }

        .cob-filter-full {
            grid-column: span 2;
        }

        .cob-label {
            display: block;
            margin-bottom: 4px;
            color: #4e6473;
            font-size: 12px;
            font-weight: 700;
            text-transform: uppercase;
        }

        .cob-input {
            width: 100%;
            min-height: 34px;
            border: 1px solid #cfdce5;
            border-radius: 6px;
            padding: 7px 9px;
            box-sizing: border-box;
        }

        .cob-help {
            margin-top: 4px;
            color: #607180;
            font-size: 11px;
        }

        .cob-check-line {
            display: flex;
            align-items: center;
            gap: 12px;
            padding-top: 20px;
            flex-wrap: wrap;
        }

        .cob-button {
            min-height: 36px;
            padding: 8px 14px;
            border: 0;
            border-radius: 8px;
            background: #176087;
            color: #ffffff;
            font-weight: 700;
            cursor: pointer;
        }

        .cob-button.alt {
            background: #35566a;
        }

        .cob-layout {
            display: grid;
            grid-template-columns: minmax(0, 2fr) minmax(280px, 0.7fr);
            gap: 16px;
        }

        .cob-card {
            border: 1px solid #d6e2ea;
            border-radius: 10px;
            background: #ffffff;
            box-shadow: 0 8px 20px rgba(15, 23, 42, 0.05);
        }

        .cob-card-header {
            padding: 14px 16px;
            border-bottom: 1px solid #e3edf3;
            color: #163447;
            font-size: 15px;
            font-weight: 800;
        }

        .cob-card-body {
            padding: 16px;
        }

        .cob-grid {
            width: 100%;
            border-collapse: collapse;
        }

        .cob-grid th,
        .cob-grid td {
            padding: 8px 7px;
            border-bottom: 1px solid #e8eff4;
            font-size: 12px;
            vertical-align: top;
        }

        .cob-grid th {
            background: #f5f9fc;
            color: #365062;
            text-align: left;
            font-size: 11px;
            text-transform: uppercase;
        }
        .cob-grid-cartera {
            min-width: 1120px;
            table-layout: auto;
        }
        .cob-grid-wrap {
            overflow-x: auto;
            padding-bottom: 2px;
        }
        .cob-grid-col-action {
            width: 112px;
            min-width: 112px;
            text-align: center;
            white-space: nowrap;
        }
        .cob-grid-col-action .cob-grid-action {
            min-width: 96px;
            min-height: 34px;
            padding: 6px 10px;
            border: 1px solid #9fc1d6;
            border-radius: 8px;
            background: #eff6fb;
            color: #0b5b88;
            font-weight: 700;
            cursor: pointer;
        }
        .cob-grid-col-sugerida {
            width: 120px;
        }
        .cob-grid-col-motivo {
            width: 140px;
        }

        .cob-level {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 999px;
            font-size: 11px;
            font-weight: 800;
        }

        .cob-level.CRITICO { background: #ffe4e6; color: #b91c1c; }
        .cob-level.ALTO { background: #fff1d6; color: #b45309; }
        .cob-level.MEDIO { background: #e0f2fe; color: #0369a1; }
        .cob-level.BAJO { background: #ebf7ee; color: #166534; }
        .cob-mora {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 999px;
            font-size: 11px;
            font-weight: 800;
        }
        .cob-mora.mora-vigente { background: #ebf7ee; color: #166534; }
        .cob-mora.mora-leve { background: #eef6ff; color: #1d4ed8; }
        .cob-mora.mora-media { background: #fff7db; color: #a16207; }
        .cob-mora.mora-alta { background: #ffe9d9; color: #c2410c; }
        .cob-mora.mora-critica { background: #ffe4e6; color: #b91c1c; }
        .cob-mora.mora-suspendido { background: #ede9fe; color: #6d28d9; }
        .cob-mora.mora-disputa { background: #e0f2fe; color: #0369a1; }
        .cob-mora.mora-incobrable { background: #e5e7eb; color: #374151; }

        .cob-detail-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px 14px;
            margin-bottom: 14px;
        }

        .cob-detail-item strong {
            display: block;
            margin-bottom: 3px;
            color: #607180;
            font-size: 11px;
            text-transform: uppercase;
        }

        .cob-detail-item span {
            color: #102a43;
            font-size: 13px;
            font-weight: 700;
        }

        .cob-links {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
            margin-bottom: 14px;
        }

        .cob-links a {
            display: inline-block;
            padding: 7px 10px;
            border-radius: 8px;
            background: #eff6fb;
            color: #0b5b88;
            text-decoration: none;
            font-weight: 700;
            font-size: 12px;
        }

        .cob-links .cob-link-disabled {
            background: #edf2f5;
            color: #8495a2;
            cursor: not-allowed;
            opacity: 0.72;
            pointer-events: none;
        }

        .cob-pager {
            padding: 14px 6px 4px;
            text-align: center;
        }

        .cob-pager a,
        .cob-pager span {
            display: inline-block;
            min-width: 30px;
            margin: 0 2px;
            padding: 6px 9px;
            border: 1px solid #c9d9e4;
            border-radius: 6px;
            color: #0b5b88;
            font-size: 12px;
            font-weight: 700;
            text-decoration: none;
        }

        .cob-pager span {
            background: #176087;
            border-color: #176087;
            color: #ffffff;
        }

        @media (max-width: 1100px) {
            .cob-filters {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }

            .cob-layout {
                grid-template-columns: 1fr;
            }
        }

        @media (max-width: 760px) {
            .cob-filters {
                grid-template-columns: 1fr;
            }

            .cob-filter-full {
                grid-column: span 1;
            }

            .cob-detail-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-page">
        <h1>Gestion de cartera</h1>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-filters">
            <div class="cob-filter-full">
                <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" placeholder="Escriba el nombre del cliente"></asp:TextBox>
                <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                <div class="cob-help">Sugerencias mientras escribe. Ejemplo: ale</div>
            </div>
            <div>
                <label class="cob-label" for="<%= txtIdentificacion.ClientID %>">RUC / cedula</label>
                <asp:TextBox ID="txtIdentificacion" runat="server" CssClass="cob-input"></asp:TextBox>
            </div>
            <div>
                <label class="cob-label" for="<%= ddlEstado.ClientID %>">Estado</label>
                <asp:DropDownList ID="ddlEstado" runat="server" CssClass="cob-input">
                    <asp:ListItem Value="">Todos</asp:ListItem>
                    <asp:ListItem>PENDIENTE</asp:ListItem>
                    <asp:ListItem>EN_GESTION</asp:ListItem>
                    <asp:ListItem>PROMESA_ACTIVA</asp:ListItem>
                    <asp:ListItem>PROMESA_INCUMPLIDA</asp:ListItem>
                    <asp:ListItem>ACUERDO_ACTIVO</asp:ListItem>
                    <asp:ListItem>ACUERDO_INCUMPLIDO</asp:ListItem>
                    <asp:ListItem>SUSPENDIDO</asp:ListItem>
                    <asp:ListItem>CANCELADO</asp:ListItem>
                    <asp:ListItem>COBRADO_PARCIAL</asp:ListItem>
                    <asp:ListItem>COBRADO_TOTAL</asp:ListItem>
                    <asp:ListItem>DISPUTA</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div>
                <label class="cob-label" for="<%= ddlAntiguedad.ClientID %>">Antiguedad</label>
                <asp:DropDownList ID="ddlAntiguedad" runat="server" CssClass="cob-input">
                    <asp:ListItem Value="">Todas</asp:ListItem>
                    <asp:ListItem>VIGENTE</asp:ListItem>
                    <asp:ListItem>1-30</asp:ListItem>
                    <asp:ListItem>31-60</asp:ListItem>
                    <asp:ListItem>61-90</asp:ListItem>
                    <asp:ListItem>90+</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div>
                <label class="cob-label" for="<%= ddlMorosidad.ClientID %>">Morosidad</label>
                <asp:DropDownList ID="ddlMorosidad" runat="server" CssClass="cob-input">
                    <asp:ListItem Value="">Todas</asp:ListItem>
                    <asp:ListItem>VIGENTE</asp:ListItem>
                    <asp:ListItem>MORA LEVE</asp:ListItem>
                    <asp:ListItem>MORA MEDIA</asp:ListItem>
                    <asp:ListItem>MORA ALTA</asp:ListItem>
                    <asp:ListItem>MORA CRITICA</asp:ListItem>
                    <asp:ListItem>EN DISPUTA</asp:ListItem>
                    <asp:ListItem>SUSPENDIDO</asp:ListItem>
                    <asp:ListItem>INCOBRABLE</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="cob-filter-full">
                <label class="cob-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-input"></asp:DropDownList>
            </div>
            <div>
                <label class="cob-label" for="<%= ddlTipoCliente.ClientID %>">Tipo de cliente</label>
                <asp:DropDownList ID="ddlTipoCliente" runat="server" CssClass="cob-input">
                    <asp:ListItem Value="">Todos</asp:ListItem>
                    <asp:ListItem Value="NATURAL">Natural</asp:ListItem>
                    <asp:ListItem Value="JURIDICA">Juridica</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div>
                <label class="cob-label" for="<%= txtFechaDesde.ClientID %>">Vencimiento desde</label>
                <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
            </div>
            <div>
                <label class="cob-label" for="<%= txtFechaHasta.ClientID %>">Vencimiento hasta</label>
                <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
            </div>
            <div class="cob-check-line cob-filter-full">
                <asp:CheckBox ID="chkConPromesa" runat="server" Text="Con promesa activa" />
                <asp:CheckBox ID="chkConAcuerdo" runat="server" Text="Con acuerdo activo" />
                <asp:CheckBox ID="chkSinGestion" runat="server" Text="Sin gestion reciente" />
                <asp:Button ID="btnFiltrar" runat="server" Text="Aplicar filtros" CssClass="cob-button" OnClick="btnFiltrar_Click" />
                <asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="cob-button alt" OnClick="btnLimpiarFiltros_Click" />
            </div>
        </div>

        <div class="cob-layout">
            <div class="cob-card">
                <div class="cob-card-header">Bandeja priorizada de cartera</div>
                <div class="cob-card-body">
                    <div class="cob-grid-wrap">
                        <asp:GridView ID="gvCartera" runat="server" AutoGenerateColumns="False" DataKeyNames="IdDocumentoCartera" CssClass="cob-grid cob-grid-cartera" AllowPaging="true" PageSize="20" EmptyDataText="No se encontraron documentos con los filtros seleccionados." OnRowCommand="gvCartera_RowCommand" OnPageIndexChanging="gvCartera_PageIndexChanging">
                            <PagerSettings Mode="NumericFirstLast" FirstPageText="Primera" LastPageText="Ultima" PageButtonCount="5" />
                            <PagerStyle CssClass="cob-pager" HorizontalAlign="Center" />
                            <Columns>
                                <asp:TemplateField HeaderText="Prioridad">
                                    <ItemTemplate>
                                        <span class='cob-level <%# Eval("NivelPrioridad") %>'><%# Eval("NivelPrioridad") %></span><br />
                                        <small><%# Eval("PuntajePrioridad", "{0:N0}") %></small>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                                <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                                <asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="DiasMora" HeaderText="Mora (d)" />
                                <asp:TemplateField HeaderText="Morosidad">
                                    <ItemTemplate>
                                        <span class='cob-mora <%# CssMorosidad(Eval("EstadoMorosidad")) %>'><%# Eval("EstadoMorosidad") %></span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="EstadoCobranza" HeaderText="Estado" />
                                <asp:BoundField DataField="ResponsableCobranza" HeaderText="Responsable" />
                                <asp:BoundField DataField="AccionSugerida" HeaderText="Accion sugerida" ItemStyle-CssClass="cob-grid-col-sugerida" HeaderStyle-CssClass="cob-grid-col-sugerida" />
                                <asp:BoundField DataField="MotivoPrioridad" HeaderText="Motivo prioridad" ItemStyle-CssClass="cob-grid-col-motivo" HeaderStyle-CssClass="cob-grid-col-motivo" />
                                <asp:TemplateField HeaderText="Detalle" ItemStyle-CssClass="cob-grid-col-action" HeaderStyle-CssClass="cob-grid-col-action">
                                    <ItemTemplate>
                                        <asp:Button ID="btnVerDetalle" runat="server" Text="Ver detalle" CommandName="SeleccionarDocumento" CommandArgument='<%# Eval("IdDocumentoCartera") %>' CssClass="cob-grid-action" UseSubmitBehavior="false" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
            </div>

            <div class="cob-card">
                <div class="cob-card-header">Panel lateral de detalle</div>
                <div class="cob-card-body">
                    <asp:HiddenField ID="hfDocumentoSeleccionado" runat="server" />
                    <asp:HiddenField ID="hfClienteSeleccionado" runat="server" />
                    <div class="cob-detail-grid">
                        <div class="cob-detail-item"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Identificacion</strong><span><asp:Label ID="lblIdentificacion" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Documento</strong><span><asp:Label ID="lblDocumento" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Saldo</strong><span><asp:Label ID="lblSaldo" runat="server" Text="0.00"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Vencimiento</strong><span><asp:Label ID="lblVencimiento" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Dias mora</strong><span><asp:Label ID="lblDiasMora" runat="server" Text="0"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Morosidad</strong><span><asp:Label ID="lblMorosidad" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Accion sugerida</strong><span><asp:Label ID="lblAccionSugerida" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Promesa activa</strong><span><asp:Label ID="lblPromesa" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Acuerdo activo</strong><span><asp:Label ID="lblAcuerdo" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Responsable</strong><span><asp:Label ID="lblResponsableDetalle" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Escalamiento</strong><span><asp:Label ID="lblEscalamiento" runat="server" Text="-"></asp:Label></span></div>
                        <div class="cob-detail-item"><strong>Ultima gestion</strong><span><asp:Label ID="lblUltimaGestion" runat="server" Text="-"></asp:Label></span></div>
                    </div>

                    <div class="cob-links">
                        <asp:HyperLink ID="hlTelefono" runat="server" Text="Llamar" NavigateUrl="#" Target="_blank"></asp:HyperLink>
                        <asp:HyperLink ID="hlWhatsapp" runat="server" Text="WhatsApp" NavigateUrl="#" Target="_blank"></asp:HyperLink>
                        <asp:HyperLink ID="hlCorreo" runat="server" Text="Correo" NavigateUrl="#" Target="_blank"></asp:HyperLink>
                        <asp:HyperLink ID="hlEstadoCuenta" runat="server" Text="Estado de cuenta" NavigateUrl="#" Target="_blank"></asp:HyperLink>
                        <asp:HyperLink ID="hlRegistrarPago" runat="server" Text="Registrar pago" NavigateUrl="#" Target="_self"></asp:HyperLink>
                    </div>

                    <uc:AccionesCobranza ID="accionesCobranza" runat="server" />
                    <div style="margin-top: 12px;">
                        <asp:Button ID="btnGuardarAccion" runat="server" Text="Guardar gestion" CssClass="cob-button" OnClick="btnGuardarAccion_Click" />
                    </div>

                    <div style="margin-top: 18px;">
                        <h3 style="margin: 0 0 8px; color: #163447; font-size: 14px; font-weight: 800;">Servicios / documentos del cliente</h3>
                        <asp:GridView ID="gvDocumentosCliente" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
                    </div>

                    <div style="margin-top: 18px;">
                        <h3 style="margin: 0 0 8px; color: #163447; font-size: 14px; font-weight: 800;">Historial de gestiones</h3>
                        <asp:GridView ID="gvHistorial" runat="server" AutoGenerateColumns="True" CssClass="cob-grid"></asp:GridView>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
