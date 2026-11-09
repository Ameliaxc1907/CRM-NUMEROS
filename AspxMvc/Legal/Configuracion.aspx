<%@ Page Title="CONFIGURACIÓN LEGAL - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .legal-page-container {
            width: 100%;
            margin: 0;
            padding: 18px 22px 26px;
            box-sizing: border-box;
        }
        .x-dashboard-hero {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            padding: 18px 20px;
            margin-bottom: 14px;
            border-radius: 16px;
            border: 1px solid #dbeafe;
            border-top: 4px solid #1d4ed8;
            background: radial-gradient(circle at top right, rgba(29, 78, 216, .13), transparent 30%), linear-gradient(135deg, #ffffff 0%, #f8fbff 62%, #eef6ff 100%);
            box-shadow: 0 12px 30px rgba(15, 23, 42, .07);
        }
        .x-dashboard-hero h1 {
            margin: 0;
            color: #0b3352;
            font-size: clamp(1.35rem, 2vw, 1.8rem);
            font-weight: 950;
            letter-spacing: -.035em;
        }
        .x-dashboard-hero p {
            margin: 6px 0 0;
            color: #64748b;
            font-size: .88rem;
        }
        .x-hero-pill {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 36px;
            padding: 0 14px;
            border-radius: 999px;
            border: 1px solid #bfdbfe;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: .78rem;
            font-weight: 900;
            text-transform: uppercase;
        }
        .x-placeholder-card {
            background: #ffffff;
            border: 1px solid #dbe3ee;
            border-radius: 16px;
            padding: 48px 24px;
            text-align: center;
            box-shadow: 0 10px 24px rgba(15, 23, 42, .055);
            margin-top: 14px;
        }
        .x-placeholder-icon {
            font-size: 3rem;
            margin-bottom: 14px;
            display: block;
        }
        .x-placeholder-title {
            font-size: 1.25rem;
            font-weight: 900;
            color: #0f172a;
            margin-bottom: 8px;
        }
        .x-placeholder-desc {
            font-size: 0.88rem;
            color: #64748b;
            max-width: 540px;
            margin: 0 auto 20px;
            line-height: 1.55;
        }
        .x-placeholder-badge {
            display: inline-block;
            background: #eff6ff;
            color: #1d4ed8;
            border: 1px solid #bfdbfe;
            border-radius: 8px;
            padding: 7px 16px;
            font-size: 0.8rem;
            font-weight: 700;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="legal-page-container">
        <div class="x-dashboard-hero">
            <div>
                <h1>CONFIGURACIÓN LEGAL</h1>
                <p>Parámetros, feriados y plantillas de trámites</p>
            </div>
            <span class="x-hero-pill">Configuración</span>
        </div>
        <div class="x-placeholder-card">
            <span class="x-placeholder-icon">⚙️</span>
            <div class="x-placeholder-title">Configuración del Módulo Legal</div>
            <div class="x-placeholder-desc">Mantenimiento de materias legales, tipos de asunto, plantillas de pasos de trámites y directorio de profesionales extranjeros.</div>
            <span class="x-placeholder-badge">Sección inicializada · Lista para desarrollo de lógica</span>
        </div>
    </div>
</asp:Content>