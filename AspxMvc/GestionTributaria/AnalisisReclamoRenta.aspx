<%@ Page Title="Análisis de Reclamo de Renta" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisReclamoRenta.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisReclamoRenta" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .renta-analisis {
            max-width: 640px;
            margin: clamp(24px, 6vh, 64px) auto;
            padding: clamp(20px, 4vw, 36px);
            border: 1px solid var(--crm-border, #d9e5f0);
            border-radius: 14px;
            background: var(--crm-bg-card, #fff);
            color: var(--crm-text-primary, #102033);
        }
        .renta-analisis h1 { margin: 0 0 12px; font-size: clamp(21px, 4vw, 28px); color: inherit; }
        .renta-analisis p { margin: 0 0 20px; line-height: 1.55; color: var(--crm-text-secondary, #52677d); }
        .renta-analisis .renta-analisis-error { display: block; margin: 0 0 16px; }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="renta-analisis" aria-labelledby="renta-analisis-titulo">
        <h1 id="renta-analisis-titulo">Análisis de Reclamo de Renta</h1>
        <asp:Label ID="lblError" runat="server" CssClass="renta-analisis-error" Visible="false" role="alert" />
        <asp:Panel ID="pnlContinuar" runat="server">
            <p>Esta etapa de análisis está por definirse. Pulsa Continuar para cerrarla y pasar al registro del trámite SRI.</p>
            <asp:Button ID="btnContinuar" runat="server" Text="Continuar" OnClick="Continuar_Click" CausesValidation="false" />
        </asp:Panel>
    </section>
</asp:Content>
