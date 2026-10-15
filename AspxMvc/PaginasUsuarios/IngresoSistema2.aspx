<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="IngresoSistema2.aspx.cs" Inherits="AspxMvc.PaginasUsuarios2.ingreso" ResponseEncoding="utf-8" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml" lang="es" class="login-page">
<head>
    <meta charset="utf-8" />
    <title>Ingreso | Números Asesores</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link href="../Content/corporate-ui.css?v=20260428-sidebar15" rel="stylesheet" />
    <link href="../Content/theme-polish.css?v=20261015-soft-blue-buttons" rel="stylesheet" />
    <link href="../Content/tailwind.generated.css?v=20260601" rel="stylesheet" />
    <style>
        .login-header,
        .login-ambient,
        .login-feature-grid {
            display: none !important;
        }

        html.login-page,
        html.login-page body {
            min-height: 100%;
            margin: 0;
        }

        html.login-page .login-body {
            overflow-x: hidden;
            background: linear-gradient(90deg, #031a46 0 52.8%, #f5f9ff 52.8% 100%) !important;
        }

        html.login-page .login-shell,
        html.login-page .login-main,
        html.login-page .login-visual,
        html.login-page .login-card {
            min-height: 100vh !important;
        }

        html.login-page .login-main {
            width: 100% !important;
            max-width: none !important;
            padding: 0 !important;
            display: grid !important;
            grid-template-columns: 52.8% 47.2% !important;
            align-items: stretch !important;
        }

        html.login-page .login-visual,
        html.login-page .login-card {
            border: 0 !important;
            border-radius: 0 !important;
            box-shadow: none !important;
        }

        html.login-page .login-visual {
            position: relative;
            overflow: hidden;
            isolation: isolate;
            padding: 74px 58px 62px !important;
            background:
                radial-gradient(ellipse at 38% -4%, rgba(28, 137, 255, 0.34) 0%, rgba(9, 66, 149, 0.22) 32%, transparent 58%),
                radial-gradient(circle at 93% 38%, rgba(55, 137, 236, 0.24) 0%, rgba(8, 56, 130, 0.20) 34%, transparent 57%),
                linear-gradient(180deg, #063f87 0%, #062f6c 47%, #031947 100%) !important;
        }

        html.login-page .login-visual::before {
            content: "";
            position: absolute;
            inset: 0;
            z-index: 0;
            pointer-events: none;
            background:
                radial-gradient(circle at 4px 4px, rgba(255, 255, 255, 0.105) 0 1.2px, transparent 1.8px) 0 0 / 44px 44px;
            opacity: 0.34;
        }

        html.login-page .login-visual-content {
            position: relative;
            z-index: 3;
            max-width: 570px !important;
            padding-top: 4px !important;
        }

        .login-visual-emblem {
            position: absolute;
            top: 98px;
            right: -62px;
            z-index: 1;
            width: 540px;
            height: 620px;
            font-family: Georgia, "Times New Roman", serif;
            font-size: 37rem;
            line-height: 0.82;
            font-weight: 700;
            color: rgba(255, 255, 255, 0.060);
            letter-spacing: -0.12em;
            pointer-events: none;
            transform: skewX(-4deg);
        }

        .login-visual-emblem::before {
            content: "";
            position: absolute;
            width: 625px;
            height: 625px;
            left: -146px;
            top: -26px;
            border: 24px solid rgba(255, 255, 255, 0.055);
            border-left-color: rgba(255, 255, 255, 0.030);
            border-bottom-color: rgba(255, 255, 255, 0.035);
            border-radius: 50%;
        }

        .login-visual-wave {
            position: absolute;
            left: -18%;
            right: -10%;
            bottom: -4%;
            z-index: 2;
            height: 260px;
            pointer-events: none;
            opacity: 0.92;
            background:
                radial-gradient(155% 135% at 0% 100%, transparent 60.2%, rgba(29, 158, 255, 0.42) 60.5%, transparent 60.85%),
                radial-gradient(150% 130% at 14% 100%, transparent 65.8%, rgba(34, 148, 255, 0.34) 66.1%, transparent 66.45%),
                radial-gradient(145% 126% at 29% 100%, transparent 70.4%, rgba(40, 139, 255, 0.28) 70.7%, transparent 71.05%),
                radial-gradient(140% 122% at 45% 100%, transparent 74.8%, rgba(53, 162, 255, 0.22) 75.1%, transparent 75.38%),
                radial-gradient(136% 118% at 63% 100%, transparent 78.7%, rgba(53, 162, 255, 0.17) 79%, transparent 79.28%);
        }

        .login-visual-wave::after {
            content: "";
            position: absolute;
            inset: 22px 0 -8px;
            background:
                radial-gradient(circle at 2px 2px, rgba(36, 169, 255, 0.78) 0 1.25px, transparent 1.7px) 0 0 / 12px 12px;
            mask:
                radial-gradient(155% 135% at 0% 100%, transparent 60%, #000 60.42%, transparent 60.86%),
                radial-gradient(150% 130% at 14% 100%, transparent 65.6%, #000 66.02%, transparent 66.48%),
                radial-gradient(145% 126% at 29% 100%, transparent 70.2%, #000 70.65%, transparent 71.08%),
                radial-gradient(140% 122% at 45% 100%, transparent 74.6%, #000 75.06%, transparent 75.42%);
            -webkit-mask:
                radial-gradient(155% 135% at 0% 100%, transparent 60%, #000 60.42%, transparent 60.86%),
                radial-gradient(150% 130% at 14% 100%, transparent 65.6%, #000 66.02%, transparent 66.48%),
                radial-gradient(145% 126% at 29% 100%, transparent 70.2%, #000 70.65%, transparent 71.08%),
                radial-gradient(140% 122% at 45% 100%, transparent 74.6%, #000 75.06%, transparent 75.42%);
        }

        html.login-page .login-mark {
            position: relative;
            width: 430px;
            height: 170px;
            margin: 0 0 58px !important;
            padding: 0 !important;
            overflow: visible !important;
            background: transparent !important;
            border: 0 !important;
            box-shadow: none !important;
        }

        html.login-page .login-mark-logo {
            display: block;
            width: 395px !important;
            max-width: none !important;
            height: auto !important;
            margin: 0 !important;
            object-fit: contain !important;
            filter: brightness(1.18) saturate(1.04) drop-shadow(0 22px 46px rgba(0, 12, 36, 0.34));
        }

        .login-visual-kicker {
            display: block;
            margin: 0 0 26px !important;
            color: #1ea0ff !important;
            font-size: 18px !important;
            line-height: 1.25 !important;
            font-weight: 500 !important;
            letter-spacing: 0 !important;
            text-transform: none !important;
        }

        .login-visual-title {
            max-width: 590px !important;
            margin: 0 0 34px !important;
            color: #ffffff !important;
            font-size: clamp(58px, 4.35vw, 76px) !important;
            line-height: 0.98 !important;
            font-weight: 800 !important;
            letter-spacing: -0.055em !important;
        }

        .login-visual-line {
            width: 74px;
            height: 6px;
            margin: 0 0 32px;
            border-radius: 999px;
            background: linear-gradient(90deg, #18adff 0%, #2793ff 100%);
            box-shadow: 0 0 18px rgba(30, 160, 255, 0.28);
        }

        .login-visual-copy {
            max-width: 430px;
            margin: 0;
            color: rgba(241, 246, 255, 0.94) !important;
            font-size: 21px !important;
            line-height: 1.48 !important;
        }

        .login-card {
            position: relative;
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 48px 32px !important;
            background:
                radial-gradient(circle at 12% 18%, rgba(79, 140, 255, 0.08), transparent 20%),
                linear-gradient(180deg, #f7fbff 0%, #ffffff 100%) !important;
        }

        .login-card-head {
            margin-bottom: 28px !important;
            text-align: center;
        }

        .login-card-avatar {
            width: 72px !important;
            height: 72px !important;
            margin: 0 auto 18px !important;
            background: linear-gradient(180deg, #f4f7ff 0%, #ebf1ff 100%) !important;
            box-shadow: inset 0 1px 0 rgba(255, 255, 255, 0.85) !important;
        }

        .login-card-avatar img {
            width: 26px !important;
            height: 26px !important;
            object-fit: contain;
            opacity: 0.72;
        }

        .login-brand-logo {
            display: block;
            width: 182px;
            max-width: 100%;
            margin: 0 auto;
        }

        .app-title-login,
        .login-card-copy {
            display: none !important;
        }

        .login-card-panel {
            position: relative;
            z-index: 2;
            width: min(420px, calc(100% - 56px)) !important;
            margin: 0 auto;
            padding: 40px 36px 34px !important;
            border: 1px solid rgba(217, 226, 241, 0.9);
            border-radius: 22px;
            background: rgba(255, 255, 255, 0.96);
            box-shadow: 0 20px 50px rgba(26, 57, 119, 0.13);
        }

        .field-group {
            margin-bottom: 18px;
        }

        .login-field {
            padding: 0;
            border: 0;
            background: transparent;
            box-shadow: none;
        }

        .login-field-icon {
            left: 14px;
            top: 42px;
        }

        .login-field-icon img {
            width: 16px;
            height: 16px;
            opacity: 0.72;
        }

        .login-card .login-input-with-icon {
            width: 100% !important;
            height: 48px;
            padding: 12px 14px 12px 42px !important;
            border: 1px solid #d8e1f1 !important;
            border-radius: 10px !important;
            background: #fff !important;
            box-shadow: inset 0 1px 2px rgba(17, 33, 68, 0.03);
            color: #29406d;
            font-size: 14px;
        }

        .login-card .login-input-with-icon:focus,
        .login-card .login-input-with-icon:hover {
            border-color: #2f6fff !important;
            box-shadow: 0 0 0 3px rgba(47, 111, 255, 0.12) !important;
        }

        .login-remember {
            display: flex;
            align-items: center;
            gap: 8px;
            margin: 2px 0 18px;
            color: #6b7da5;
            font-size: 13px;
        }

        .login-help {
            margin-top: 18px !important;
        }

        @media (max-width: 980px) {
            html.login-page .login-body {
                background: linear-gradient(180deg, #06265c 0 46%, #f5f9ff 46% 100%) !important;
            }

            html.login-page .login-main {
                grid-template-columns: 1fr !important;
            }

            html.login-page .login-visual,
            html.login-page .login-card {
                min-height: auto !important;
            }

            html.login-page .login-visual {
                padding: 44px 28px 40px !important;
            }

            html.login-page .login-visual-content {
                max-width: 100% !important;
            }

            .login-visual-emblem {
                top: 116px;
                right: -70px;
                width: 310px;
                height: 360px;
                font-size: 19rem;
            }

            .login-visual-emblem::before {
                width: 330px;
                height: 330px;
                left: -78px;
                top: -6px;
                border-width: 15px;
            }

            .login-visual-wave {
                left: -34%;
                right: -22%;
                bottom: -8%;
                height: 170px;
            }

            html.login-page .login-mark {
                width: 320px;
                height: 126px;
                margin-bottom: 32px !important;
            }

            html.login-page .login-mark-logo {
                width: 292px !important;
                margin: 0 !important;
            }

            .login-visual-kicker {
                font-size: 16px !important;
            }

            .login-visual-title {
                font-size: 48px !important;
            }

            .login-visual-copy {
                font-size: 18px !important;
            }

            .login-card {
                padding: 16px 18px 34px !important;
            }

            .login-card-panel {
                width: 100% !important;
                padding: 34px 22px 28px !important;
            }
        }
    </style>
</head>
<body class="login-body">
    <div class="login-shell">
        <div class="login-ambient" aria-hidden="true">
            <span class="login-ambient-beam beam-one"></span>
            <span class="login-ambient-beam beam-two"></span>
            <span class="login-ambient-beam beam-three"></span>
        </div>
        <header class="login-header">
            <div class="login-header-inner">
                <a class="app-brand" href="../Index.aspx">
                    <img src="../imagenes/LogoOneee.jpeg" alt="N&uacute;meros Asesores" class="app-logo" />
                    <span class="app-title-block">
                        <span class="app-title">Sistema de Gesti&oacute;n Empresarial</span>
                        <span class="app-subtitle">N&uacute;meros Asesores</span>
                    </span>
                </a>
            </div>
        </header>

        <main class="login-main">
            <section class="login-visual" aria-label="N&uacute;meros Asesores">
                <span class="login-visual-emblem" aria-hidden="true">N</span>
                <span class="login-visual-wave" aria-hidden="true"></span>
                <div class="login-visual-content">
                    <div class="login-mark">
                        <img src="../imagenes/LogoOneee-transparent-cropped.png" alt="N&uacute;meros Asesores" class="login-mark-logo" />
                    </div>
                    <span class="login-visual-kicker">Sistema de Gesti&oacute;n Empresarial</span>
                    <h1 class="login-visual-title">ERP inteligente<br />de gesti&oacute;n<br />empresarial</h1>
                    <div class="login-visual-line" aria-hidden="true"></div>
                    <p class="login-visual-copy">Informaci&oacute;n, control y resultados para una gesti&oacute;n m&aacute;s eficiente.</p>
                </div>
            </section>

            <form id="form1" runat="server" class="login-card tw-login-card">
                <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
                    <Scripts>
                        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                        <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
                    </Scripts>
                </telerik:RadScriptManager>
                <telerik:RadSkinManager ID="RadSkinManager1" runat="server" Skin="Silk"></telerik:RadSkinManager>
                <telerik:RadFormDecorator ID="RadFormDecorator1" runat="server" Skin="Silk" RenderMode="Lightweight" DecoratedControls="All" ControlsToSkip="Scrollbars" EnableRoundedCorners="true"></telerik:RadFormDecorator>
                <div class="login-card-panel">
                    <div class="login-card-head">
                        <span class="login-card-avatar" aria-hidden="true"><img src="../imagenes/login-user.svg" alt="" /></span>
                        <img src="../imagenes/LogoOneee.jpeg" alt="N&uacute;meros One" class="login-brand-logo" />
                    </div>

                    <div class="field-group login-field tw-login-field">
                        <label class="field-label" for="userName">Usuario</label>
                        <span class="login-field-icon" aria-hidden="true"><img src="../imagenes/login-user.svg" alt="" /></span>
                        <asp:TextBox ID="userName" runat="server" Width="100%" CssClass="modern-input login-input-with-icon" placeholder="Usuario"></asp:TextBox>
                    </div>

                    <div class="field-group login-field tw-login-field">
                        <label class="field-label" for="password">Contrase&ntilde;a</label>
                        <span class="login-field-icon" aria-hidden="true"><img src="../imagenes/login-lock.svg" alt="" /></span>
                        <asp:TextBox ID="password" runat="server" Width="100%" TextMode="Password" CssClass="modern-input login-input-with-icon" placeholder="Contrase&ntilde;a"></asp:TextBox>
                    </div>

                    <label class="login-remember">
                        <input type="checkbox" />
                        <span>Recordar mis datos</span>
                    </label>

                    <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Ingresar al sistema" CssClass="btn-login tw-login-submit" />

                    <p class="login-help">Uso exclusivo para colaboradores de N&uacute;meros Asesores S.A.S.</p>
                </div>
            </form>
        </main>
    </div>

    <script>
        (function () {
            var form = document.getElementById('form1');
            if (!form) {
                return;
            }

            var inputs = form.querySelectorAll('.login-input-with-icon');
            for (var i = 0; i < inputs.length; i++) {
                var input = inputs[i];
                var syncState = function () {
                    if (this.value) {
                        this.classList.add('ui-has-value');
                    } else {
                        this.classList.remove('ui-has-value');
                    }
                };

                syncState.call(input);
                input.addEventListener('input', syncState);
                input.addEventListener('focus', function () {
                    this.closest('.login-field').classList.add('is-active');
                });
                input.addEventListener('blur', function () {
                    this.closest('.login-field').classList.remove('is-active');
                    syncState.call(this);
                });
            }

            form.addEventListener('submit', function () {
                var button = document.getElementById('<%= Button1.ClientID %>');
                if (button) {
                    button.classList.add('is-loading');
                    button.value = 'Verificando...';
                }
            });
        })();
    </script>
</body>
</html>


