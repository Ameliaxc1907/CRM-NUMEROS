<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="IngresoSistema.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.ingreso" ResponseEncoding="utf-8" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml" lang="es" class="login-page">
<head>
    <meta charset="utf-8" />
    <title>Ingreso | N&uacute;meros One ERP</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link href="../Content/corporate-ui.css?v=20260428-sidebar15" rel="stylesheet" />
    <link href="../Content/theme-polish.css?v=20261015-soft-blue-buttons" rel="stylesheet" />
    <link href="../Content/tailwind.generated.css?v=20260601" rel="stylesheet" />
    <style>
        .login-header,
        .login-ambient,
        .login-feature-grid,
        .app-title-login,
        .login-card-copy,
        .login-help {
            display: none !important;
        }

        html.login-page,
        html.login-page body {
            min-height: 100%;
            height: 100%;
            margin: 0;
            padding: 0;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
            background: #031a46;
            color: #1e293b;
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
            margin: 0 !important;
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

        /* =========================================================
           PANEL IZQUIERDO - IDENTIDAD Y RIQUEZA CORPORATIVA
           ========================================================= */
        html.login-page .login-visual {
            position: relative;
            overflow: hidden;
            isolation: isolate;
            padding: 72px 58px 60px !important;
            background:
                radial-gradient(ellipse at 38% -4%, rgba(28, 137, 255, 0.36) 0%, rgba(9, 66, 149, 0.24) 32%, transparent 58%),
                radial-gradient(circle at 93% 38%, rgba(55, 137, 236, 0.26) 0%, rgba(8, 56, 130, 0.22) 34%, transparent 57%),
                linear-gradient(180deg, #063f87 0%, #062f6c 47%, #031947 100%) !important;
            color: #ffffff;
            box-sizing: border-box !important;
        }

        /* Textura tecnológica de micropuntos */
        html.login-page .login-visual::before {
            content: "";
            position: absolute;
            inset: 0;
            z-index: 0;
            pointer-events: none;
            background: radial-gradient(circle at 4px 4px, rgba(255, 255, 255, 0.105) 0 1.2px, transparent 1.8px) 0 0 / 44px 44px;
            opacity: 0.34;
        }

        /* Marca de agua grande con letra N y emblema circular */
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
            user-select: none;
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

        /* Ondas luminosas y líneas curvas en la parte inferior */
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
            background: radial-gradient(circle at 2px 2px, rgba(36, 169, 255, 0.78) 0 1.25px, transparent 1.7px) 0 0 / 12px 12px;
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

        /* Contenido del panel izquierdo */
        html.login-page .login-visual-content {
            position: relative;
            z-index: 3;
            max-width: 580px !important;
            padding-top: 4px !important;
        }

        html.login-page .login-mark {
            position: relative;
            width: 420px;
            max-width: 100%;
            height: auto;
            margin: 0 0 46px !important;
            padding: 0 !important;
            overflow: visible !important;
            background: transparent !important;
            border: 0 !important;
            box-shadow: none !important;
        }

        html.login-page .login-mark-logo {
            display: block;
            width: 375px !important;
            max-width: 100% !important;
            height: auto !important;
            margin: 0 !important;
            object-fit: contain !important;
            filter: brightness(1.18) saturate(1.04) drop-shadow(0 20px 42px rgba(0, 12, 36, 0.38));
        }

        .login-visual-kicker {
            display: block;
            margin: 0 0 22px !important;
            color: #1ea0ff !important;
            font-size: 17px !important;
            line-height: 1.25 !important;
            font-weight: 600 !important;
            letter-spacing: 0.02em !important;
            text-transform: uppercase !important;
        }

        .login-visual-title {
            max-width: 590px !important;
            margin: 0 0 28px !important;
            color: #ffffff !important;
            font-size: clamp(52px, 4.2vw, 74px) !important;
            line-height: 0.98 !important;
            font-weight: 800 !important;
            letter-spacing: -0.055em !important;
        }

        .login-visual-line {
            width: 74px;
            height: 6px;
            margin: 0 0 28px;
            border-radius: 999px;
            background: linear-gradient(90deg, #18adff 0%, #2793ff 100%);
            box-shadow: 0 0 18px rgba(30, 160, 255, 0.34);
        }

        .login-visual-copy {
            max-width: 460px;
            margin: 0 0 32px;
            color: rgba(241, 246, 255, 0.94) !important;
            font-size: 20px !important;
            line-height: 1.5 !important;
        }

        /* Indicador de estado editorial */
        .login-visual-status {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 6px 14px;
            border-radius: 999px;
            background: rgba(255, 255, 255, 0.08);
            border: 1px solid rgba(255, 255, 255, 0.16);
            backdrop-filter: blur(8px);
            -webkit-backdrop-filter: blur(8px);
            font-size: 12.5px;
            color: #bae6fd;
            font-weight: 500;
        }

        .visual-status-dot {
            width: 7px;
            height: 7px;
            border-radius: 50%;
            background: #22c55e;
            box-shadow: 0 0 8px #22c55e;
        }

        /* =========================================================
           PANEL DERECHO - FORMULARIO CON PRESENCIA Y ESCALA (480px)
           ========================================================= */
        html.login-page .login-card {
            position: relative;
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 44px 36px !important;
            background:
                radial-gradient(circle at 12% 18%, rgba(79, 140, 255, 0.08), transparent 22%),
                linear-gradient(180deg, #f7fbff 0%, #ffffff 100%) !important;
            box-sizing: border-box !important;
        }

        html.login-page .login-card-panel {
            position: relative;
            z-index: 2;
            width: min(480px, calc(100% - 40px)) !important;
            max-width: 480px !important;
            margin: 0 auto !important;
            padding: 40px 38px 34px !important;
            border: 1px solid rgba(217, 226, 241, 0.92) !important;
            border-radius: 22px !important;
            background: rgba(255, 255, 255, 0.98) !important;
            box-shadow:
                0 15px 35px -5px rgba(26, 57, 119, 0.09),
                0 30px 60px -15px rgba(26, 57, 119, 0.07) !important;
            box-sizing: border-box !important;
        }

        .login-card-head {
            margin-bottom: 22px !important;
            text-align: center;
        }

        .login-card-avatar {
            display: none !important;
        }

        .login-brand-logo {
            display: block;
            width: 185px !important;
            max-width: 100%;
            height: auto;
            margin: 0 auto 12px;
            object-fit: contain;
        }

        .login-heading {
            font-size: 22px;
            font-weight: 700;
            color: #0a2540;
            margin: 0 0 5px;
            letter-spacing: -0.02em;
        }

        .login-subheading {
            font-size: 13.5px;
            color: #64748b;
            margin: 0;
            line-height: 1.45;
        }

        /* Notificación de sesión expirada */
        .login-session-notice {
            display: flex;
            align-items: center;
            gap: 9px;
            padding: 10px 14px;
            margin-bottom: 18px;
            border-radius: 9px;
            background: #fffbeb;
            border: 1px solid #fef3c7;
            color: #92400e;
            font-size: 13px;
            line-height: 1.4;
        }

        .login-session-notice .notice-icon {
            width: 17px;
            height: 17px;
            flex-shrink: 0;
            color: #d97706;
        }

        /* Campos de formulario */
        .field-group {
            margin-bottom: 18px !important;
        }

        .field-label {
            display: block;
            font-size: 13.5px;
            font-weight: 600;
            color: #334155;
            margin-bottom: 7px;
            letter-spacing: 0.01em;
        }

        .form-input-box {
            position: relative;
            display: flex;
            align-items: center;
            width: 100%;
        }

        .login-field-icon {
            position: absolute !important;
            left: 15px !important;
            top: 50% !important;
            transform: translateY(-50%) !important;
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: 18px !important;
            height: 18px !important;
            color: #94a3b8 !important;
            pointer-events: none !important;
            z-index: 2 !important;
            transition: color 0.18s ease !important;
        }

        .field-svg {
            width: 18px;
            height: 18px;
        }

        .form-input-box:focus-within .login-field-icon {
            color: #0d59c6 !important;
        }

        /* Inputs estilizados (52px de altura) */
        html.login-page .form-modern-input,
        html.login-page .login-card .modern-input,
        html.login-page .login-card input[type="text"],
        html.login-page .login-card input[type="password"] {
            display: block !important;
            width: 100% !important;
            height: 52px !important;
            min-height: 52px !important;
            line-height: 52px !important;
            padding: 0 16px 0 45px !important;
            border: 1.5px solid #d8e1f1 !important;
            border-radius: 10px !important;
            background: #ffffff !important;
            color: #29406d !important;
            font-size: 15px !important;
            font-weight: 400 !important;
            box-shadow: inset 0 1px 2px rgba(17, 33, 68, 0.03) !important;
            transition: border-color 0.18s ease, box-shadow 0.18s ease !important;
            box-sizing: border-box !important;
            outline: none !important;
        }

        html.login-page .form-modern-input.input-with-toggle,
        html.login-page .login-card input[type="password"].input-with-toggle {
            padding-right: 48px !important;
        }

        html.login-page .form-modern-input:hover,
        html.login-page .login-card .modern-input:hover {
            border-color: #93b5e8 !important;
        }

        html.login-page .form-modern-input:focus,
        html.login-page .login-card .modern-input:focus {
            border-color: #2f6fff !important;
            box-shadow: 0 0 0 3.5px rgba(47, 111, 255, 0.14) !important;
            background: #ffffff !important;
        }

        html.login-page .form-modern-input::placeholder,
        html.login-page .login-card .modern-input::placeholder {
            color: #94a3b8 !important;
            font-size: 14.5px !important;
        }

        /* =========================================================
           DESACTIVAR EL REVELADO NATIVO DEL NAVEGADOR (EDGE / IE / CHROME)
           Para evitar que aparezcan dos iconos de ojo duplicados
           ========================================================= */
        html.login-page input[type="password"]::-ms-reveal,
        html.login-page input[type="password"]::-ms-clear {
            display: none !important;
            width: 0 !important;
            height: 0 !important;
            pointer-events: none !important;
        }

        html.login-page input[type="password"]::-webkit-credentials-auto-fill-button,
        html.login-page input[type="password"]::-webkit-contacts-auto-fill-button {
            visibility: hidden !important;
            pointer-events: none !important;
            position: absolute !important;
            right: 0 !important;
        }

        /* =========================================================
           BOTÓN OJO: MOSTRAR / OCULTAR CONTRASEÑA INTEGRADO
           ========================================================= */
        html.login-page #btnTogglePassword,
        html.login-page .password-toggle-action {
            position: absolute !important;
            right: 14px !important;
            top: 50% !important;
            transform: translateY(-50%) !important;
            width: 28px !important;
            height: 28px !important;
            min-width: 28px !important;
            max-width: 28px !important;
            min-height: 28px !important;
            max-height: 28px !important;
            padding: 0 !important;
            margin: 0 !important;
            border: none !important;
            outline: none !important;
            background: transparent !important;
            background-color: transparent !important;
            box-shadow: none !important;
            color: #94a3b8 !important;
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            cursor: pointer !important;
            z-index: 5 !important;
            user-select: none !important;
            border-radius: 5px !important;
            transition: color 0.15s ease !important;
        }

        html.login-page #btnTogglePassword:hover,
        html.login-page .password-toggle-action:hover {
            color: #0d59c6 !important;
            background: transparent !important;
            background-color: transparent !important;
            box-shadow: none !important;
            transform: translateY(-50%) !important;
        }

        html.login-page #btnTogglePassword:focus-visible,
        html.login-page .password-toggle-action:focus-visible {
            outline: none !important;
            color: #0d59c6 !important;
            box-shadow: 0 0 0 2px rgba(13, 89, 198, 0.25) !important;
            transform: translateY(-50%) !important;
        }

        .pwd-eye-icon {
            display: block;
            pointer-events: none;
            flex-shrink: 0;
        }

        /* =========================================================
           INDICADOR DE BLOQ MAYÚS ACTIVADO
           ========================================================= */
        .caps-lock-warning {
            display: flex;
            align-items: center;
            gap: 7px;
            margin-top: 6px;
            padding: 5px 10px;
            border-radius: 6px;
            background: #fffbeb;
            border: 1px solid #fef3c7;
            color: #b45309;
            font-size: 12px;
            font-weight: 500;
            line-height: 1.3;
            animation: capsFadeIn 0.16s ease-out;
        }

        .caps-warning-icon {
            width: 14px;
            height: 14px;
            color: #d97706;
            flex-shrink: 0;
        }

        @keyframes capsFadeIn {
            from {
                opacity: 0;
                transform: translateY(-2px);
            }
            to {
                opacity: 1;
                transform: translateY(0);
            }
        }

        /* Fila de recordar datos */
        .login-meta-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            margin: 2px 0 20px;
        }

        .login-remember-row {
            display: inline-flex !important;
            align-items: center !important;
            gap: 10px !important;
            cursor: pointer !important;
            user-select: none !important;
            margin: 0 !important;
        }

        .login-checkbox {
            position: absolute !important;
            opacity: 0 !important;
            width: 0 !important;
            height: 0 !important;
            pointer-events: none !important;
        }

        .login-checkbox-mark {
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: 18px !important;
            height: 18px !important;
            border: 1.5px solid #cbd5e1 !important;
            border-radius: 5px !important;
            background: #ffffff !important;
            transition: all 0.16s ease !important;
            color: #ffffff !important;
            flex-shrink: 0 !important;
        }

        .login-checkbox-mark svg {
            width: 11px !important;
            height: 9px !important;
            opacity: 0 !important;
            transform: scale(0.6) !important;
            transition: all 0.16s ease !important;
        }

        .login-checkbox:checked + .login-checkbox-mark {
            background: #0d59c6 !important;
            border-color: #0d59c6 !important;
        }

        .login-checkbox:checked + .login-checkbox-mark svg {
            opacity: 1 !important;
            transform: scale(1) !important;
        }

        .login-checkbox:focus-visible + .login-checkbox-mark,
        .login-remember-row:focus-within .login-checkbox-mark {
            box-shadow: 0 0 0 3px rgba(13, 89, 198, 0.2) !important;
            border-color: #0d59c6 !important;
        }

        .login-remember-text {
            font-size: 14px !important;
            color: #6b7da5 !important;
            font-weight: 500 !important;
        }

        /* Botón de ingreso al sistema (52px de altura) */
        html.login-page .btn-login-submit,
        html.login-page input.btn-login,
        html.login-page .tw-login-submit {
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: 100% !important;
            height: 52px !important;
            min-height: 52px !important;
            margin: 4px 0 0 !important;
            padding: 0 20px !important;
            border: none !important;
            border-radius: 11px !important;
            background: linear-gradient(135deg, #0b4db7 0%, #06317b 100%) !important;
            color: #ffffff !important;
            font-family: inherit !important;
            font-size: 15.5px !important;
            font-weight: 600 !important;
            letter-spacing: 0.2px !important;
            cursor: pointer !important;
            box-shadow: 0 4px 16px rgba(11, 77, 183, 0.32) !important;
            transition: all 0.18s cubic-bezier(0.4, 0, 0.2, 1) !important;
            outline: none !important;
            box-sizing: border-box !important;
        }

        html.login-page .btn-login-submit:hover,
        html.login-page input.btn-login:hover,
        html.login-page .tw-login-submit:hover {
            background: linear-gradient(135deg, #125ad1 0%, #083c96 100%) !important;
            box-shadow: 0 6px 22px rgba(11, 77, 183, 0.42) !important;
            transform: translateY(-1px) !important;
            color: #ffffff !important;
        }

        html.login-page .btn-login-submit:active,
        html.login-page input.btn-login:active,
        html.login-page .tw-login-submit:active {
            transform: translateY(0) !important;
            box-shadow: 0 2px 8px rgba(11, 77, 183, 0.25) !important;
        }

        html.login-page .btn-login-submit:focus-visible,
        html.login-page input.btn-login:focus-visible,
        html.login-page .tw-login-submit:focus-visible {
            box-shadow: 0 0 0 3.5px rgba(13, 89, 198, 0.35) !important;
        }

        /* Nota de seguridad al pie de la tarjeta */
        .login-security-badge {
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 7px;
            margin-top: 20px;
            padding-top: 16px;
            border-top: 1px solid #f1f5f9;
            color: #64748b;
            font-size: 12px;
            text-align: center;
            line-height: 1.4;
        }

        .security-badge-icon {
            width: 14px;
            height: 14px;
            color: #94a3b8;
            flex-shrink: 0;
        }

        /* =========================================================
           RESPONSIVE - ADAPTACIÓN SEGÚN RESOLUCIÓN
           ========================================================= */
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
                margin-bottom: 30px !important;
            }

            html.login-page .login-mark-logo {
                width: 290px !important;
                margin: 0 !important;
            }

            .login-visual-kicker {
                font-size: 15px !important;
            }

            .login-visual-title {
                font-size: 44px !important;
            }

            .login-visual-copy {
                font-size: 17px !important;
            }

            html.login-page .login-card {
                padding: 24px 18px 40px !important;
            }

            html.login-page .login-card-panel {
                width: 100% !important;
                max-width: 460px !important;
                padding: 34px 24px 28px !important;
            }

            html.login-page .form-modern-input,
            html.login-page .login-card .modern-input,
            html.login-page .login-card input[type="text"],
            html.login-page .login-card input[type="password"] {
                font-size: 16px !important;
            }
        }
    </style>
</head>
<body class="login-body">
    <div class="login-shell">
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
            <!-- PANEL IZQUIERDO: Identidad recuperada (emblema N, ondas luminosas, rica profundidad) -->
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
                    <div class="login-visual-status">
                        <span class="visual-status-dot"></span>
                        <span>Plataforma Operativa &bull; N&uacute;meros One ERP</span>
                    </div>
                </div>
            </section>

            <!-- PANEL DERECHO: Tarjeta de acceso con presencia imponente (480px, inputs 52px) -->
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
                        <img src="../imagenes/LogoOneee.jpeg" alt="N&uacute;meros One" class="login-brand-logo" />
                        <h2 class="login-heading">Iniciar Sesi&oacute;n</h2>
                        <p class="login-subheading">Ingresa tus credenciales para acceder a la plataforma</p>
                    </div>

                    <div id="sessionNotice" class="login-session-notice" style="display:none;" role="status">
                        <svg class="notice-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <circle cx="12" cy="12" r="10"></circle>
                            <line x1="12" y1="8" x2="12" y2="12"></line>
                            <line x1="12" y1="16" x2="12.01" y2="16"></line>
                        </svg>
                        <span>Tu sesi&oacute;n expir&oacute; por inactividad. Ingresa nuevamente.</span>
                    </div>

                    <div class="field-group login-field tw-login-field">
                        <label class="field-label" for="<%= userName.ClientID %>">Usuario</label>
                        <div class="form-input-box">
                            <span class="login-field-icon" aria-hidden="true">
                                <svg class="field-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"></path>
                                    <circle cx="12" cy="7" r="4"></circle>
                                </svg>
                            </span>
                            <asp:TextBox ID="userName" runat="server" CssClass="modern-input login-input-with-icon form-modern-input" placeholder="Nombre de usuario" autocomplete="username"></asp:TextBox>
                        </div>
                    </div>

                    <div class="field-group login-field tw-login-field">
                        <label class="field-label" for="<%= password.ClientID %>">Contrase&ntilde;a</label>
                        <div class="form-input-box">
                            <span class="login-field-icon" aria-hidden="true">
                                <svg class="field-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect>
                                    <path d="M7 11V7a5 5 0 0 1 10 0v4"></path>
                                </svg>
                            </span>
                            <asp:TextBox ID="password" runat="server" CssClass="modern-input login-input-with-icon form-modern-input input-with-toggle" TextMode="Password" placeholder="Contrase&ntilde;a" autocomplete="current-password"></asp:TextBox>
                            <span role="button" id="btnTogglePassword" class="password-toggle-action" aria-label="Mostrar contrase&ntilde;a" title="Mostrar contrase&ntilde;a" tabindex="0" onclick="togglePasswordVisibility();" onkeydown="handleToggleKeydown(event);">
                                <svg class="pwd-eye-icon pwd-icon-show" width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                                    <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path>
                                    <circle cx="12" cy="12" r="3"></circle>
                                </svg>
                                <svg class="pwd-eye-icon pwd-icon-hide" width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="display:none;">
                                    <path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"></path>
                                    <line x1="1" y1="1" x2="23" y2="23"></line>
                                </svg>
                            </span>
                        </div>
                        <!-- Indicador discreto de Bloq Mayús -->
                        <div id="capsLockNotice" class="caps-lock-warning" style="display:none;" role="alert" aria-live="polite">
                            <svg class="caps-warning-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                                <path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path>
                                <line x1="12" y1="9" x2="12" y2="13"></line>
                                <line x1="12" y1="17" x2="12.01" y2="17"></line>
                            </svg>
                            <span>Bloq May&uacute;s est&aacute; activado</span>
                        </div>
                    </div>

                    <div class="login-meta-row">
                        <label class="login-remember-row" for="chkRecordar">
                            <input type="checkbox" id="chkRecordar" class="login-checkbox" />
                            <span class="login-checkbox-mark" aria-hidden="true">
                                <svg viewBox="0 0 12 10" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                                    <polyline points="1.5 5 4.5 8 10.5 2"></polyline>
                                </svg>
                            </span>
                            <span class="login-remember-text">Recordar mis datos</span>
                        </label>
                    </div>

                    <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Ingresar al sistema" CssClass="btn-login tw-login-submit btn-login-submit" />

                    <div class="login-security-badge">
                        <svg class="security-badge-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <rect x="3" y="11" width="18" height="11" rx="2" ry="2"></rect>
                            <path d="M7 11V7a5 5 0 0 1 10 0v4"></path>
                        </svg>
                        <span>Uso exclusivo para colaboradores autorizados de N&uacute;meros Asesores S.A.S.</span>
                    </div>
                </div>
            </form>
        </main>
    </div>

    <script type="text/javascript">
        // Alternar visibilidad de contraseña
        function togglePasswordVisibility() {
            var pwd = document.getElementById('<%= password.ClientID %>');
            var btn = document.getElementById('btnTogglePassword');
            if (!pwd || !btn) return;

            var wasPassword = pwd.getAttribute('type') === 'password' || pwd.type === 'password';
            var start = pwd.selectionStart;
            var end = pwd.selectionEnd;

            var newType = wasPassword ? 'text' : 'password';
            pwd.setAttribute('type', newType);
            pwd.type = newType;

            var showIcon = btn.querySelector('.pwd-icon-show');
            var hideIcon = btn.querySelector('.pwd-icon-hide');

            if (wasPassword) {
                btn.setAttribute('aria-label', 'Ocultar contraseña');
                btn.setAttribute('title', 'Ocultar contraseña');
                btn.classList.add('is-visible');
                if (showIcon) showIcon.style.display = 'none';
                if (hideIcon) hideIcon.style.display = 'block';
            } else {
                btn.setAttribute('aria-label', 'Mostrar contraseña');
                btn.setAttribute('title', 'Mostrar contraseña');
                btn.classList.remove('is-visible');
                if (showIcon) showIcon.style.display = 'block';
                if (hideIcon) hideIcon.style.display = 'none';
            }

            if (typeof start === 'number' && typeof end === 'number') {
                pwd.focus();
                pwd.setSelectionRange(start, end);
            }
        }

        // Accesibilidad por teclado en el botón ojo
        function handleToggleKeydown(e) {
            if (e.key === ' ' || e.key === 'Enter' || e.keyCode === 32 || e.keyCode === 13) {
                e.preventDefault();
                togglePasswordVisibility();
            }
        }

        // Detección de Bloq Mayús (Caps Lock)
        function initCapsLockDetector() {
            var pwd = document.getElementById('<%= password.ClientID %>');
            var notice = document.getElementById('capsLockNotice');
            if (!pwd || !notice) return;

            function updateCapsLock(isCapsOn) {
                if (typeof isCapsOn === 'boolean') {
                    notice.style.display = isCapsOn ? 'flex' : 'none';
                }
            }

            function handleEvent(e) {
                if (e && typeof e.getModifierState === 'function') {
                    updateCapsLock(e.getModifierState('CapsLock'));
                }
            }

            pwd.addEventListener('keydown', handleEvent);
            pwd.addEventListener('keyup', handleEvent);
            pwd.addEventListener('click', handleEvent);
            pwd.addEventListener('focus', function (e) {
                if (e && typeof e.getModifierState === 'function') {
                    updateCapsLock(e.getModifierState('CapsLock'));
                }
            });
            pwd.addEventListener('blur', function () {
                notice.style.display = 'none';
            });
        }

        // Manejo de sesión expirada y persistencia de recordar datos
        (function () {
            // Inicializar detector de Bloq Mayús
            initCapsLockDetector();

            // Detección de sesión vencida
            try {
                var search = window.location.search || '';
                if (search.indexOf('motivo=sesion-vencida') !== -1) {
                    var notice = document.getElementById('sessionNotice');
                    if (notice) notice.style.display = 'flex';
                }
            } catch (e) { }

            // Cargar usuario guardado
            try {
                var flag = localStorage.getItem('crm_one_remember_flag');
                var savedUser = localStorage.getItem('crm_one_remember_user');
                var chk = document.getElementById('chkRecordar');
                var usr = document.getElementById('<%= userName.ClientID %>');
                if (flag === '1' && savedUser && usr && !usr.value) {
                    usr.value = savedUser;
                    if (chk) chk.checked = true;
                }
            } catch (e) { }

            // Restauración a type="password" al submit para compatibilidad WebForms y almacenamiento de usuario
            var form = document.getElementById('<%= form1.ClientID %>') || document.forms[0];
            if (form) {
                form.addEventListener('submit', function () {
                    var pwd = document.getElementById('<%= password.ClientID %>');
                    if (pwd && pwd.type === 'text') {
                        pwd.type = 'password';
                    }

                    var chk = document.getElementById('chkRecordar');
                    var usr = document.getElementById('<%= userName.ClientID %>');
                    if (chk && usr) {
                        try {
                            if (chk.checked && usr.value.trim().length > 0) {
                                localStorage.setItem('crm_one_remember_user', usr.value.trim());
                                localStorage.setItem('crm_one_remember_flag', '1');
                            } else {
                                localStorage.removeItem('crm_one_remember_user');
                                localStorage.removeItem('crm_one_remember_flag');
                            }
                        } catch (e) { }
                    }
                });
            }
        })();
    </script>
</body>
</html>