<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="Index.aspx.cs" Inherits="AspxMvc.Index" ResponseEncoding="utf-8" %>
<!DOCTYPE html>

<html lang="es">
<head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>N&uacute;meros Asesores | M&oacute;dulos</title>
    <link href="Content/corporate-ui.css" rel="stylesheet" />
    <link href="Content/theme-polish.css?v=20261015-soft-blue-buttons" rel="stylesheet" />
    <link href="Content/tailwind.generated.css?v=20260601" rel="stylesheet" />
</head>
<body class="portal-body">
    <div class="portal-shell">
        <header class="portal-header">
            <div class="portal-header-inner">
                <a class="app-brand" href="Index.aspx">
                    <img src="imagenes/LogoOneee.jpeg" alt="N&uacute;meros Asesores" class="app-logo" />
                    <span class="app-title-block">
                        <span class="app-title">Sistema de Gesti&oacute;n Empresarial</span>
                        <span class="app-subtitle">N&uacute;meros Asesores</span>
                    </span>
                </a>
            </div>
        </header>

        <main class="portal-main tw-page-shell">
            <section class="portal-toolbar tw-hero-panel">
                <div>
                    <span class="portal-kicker">Centro de trabajo</span>
                    <h1 class="portal-title">Seleccione el m&oacute;dulo de gesti&oacute;n</h1>
                    <p class="portal-copy">Acceso r&aacute;pido a las &aacute;reas de an&aacute;lisis, contabilidad, servicio al cliente y administraci&oacute;n.</p>
                </div>
                <div class="portal-status tw-chip-row" aria-label="Resumen del sistema">
                    <span class="status-pill tw-chip">Procesos</span>
                    <span class="status-pill tw-chip">Reportes</span>
                    <span class="status-pill tw-chip">Configuraci&oacute;n</span>
                </div>
            </section>

            <section class="portal-grid tw-module-grid" aria-label="M&oacute;dulos disponibles">
                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">CO</span>
                        <span>
                            <span class="module-name tw-module-name">Comercial</span>
                            <span class="tw-chip tw-mt-2">Operaci&oacute;n</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Seguimiento de clientes, ventas, mensajes y aprobaciones.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">SC</span>
                        <span>
                            <span class="module-name tw-module-name">Servicio al Cliente</span>
                            <span class="tw-chip tw-mt-2">Atenci&oacute;n</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Atenci&oacute;n, coordinaci&oacute;n y comunicaci&oacute;n entre &aacute;reas.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">AN</span>
                        <span>
                            <span class="module-name tw-module-name">An&aacute;lisis</span>
                            <span class="tw-chip tw-mt-2">Control</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Control de procesos, especificaciones y tareas pendientes.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">CT</span>
                        <span>
                            <span class="module-name tw-module-name">Contable</span>
                            <span class="tw-chip tw-mt-2">Finanzas</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Facturaci&oacute;n, compras, retenciones y reportes tributarios.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">AD</span>
                        <span>
                            <span class="module-name tw-module-name">Administrativo</span>
                            <span class="tw-chip tw-mt-2">Interno</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Operaci&oacute;n interna, validaciones y control documental.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">LG</span>
                        <span>
                            <span class="module-name tw-module-name">Legal</span>
                            <span class="tw-chip tw-mt-2">Soporte</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Soporte de casos, documentaci&oacute;n y seguimiento formal.</span>
                    </span>
                </a>

                <a href="PrincipalConfiguracion.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">CF</span>
                        <span>
                            <span class="module-name tw-module-name">Configuraci&oacute;n</span>
                            <span class="tw-chip tw-mt-2">Sistema</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Usuarios, permisos, par&aacute;metros y seguridad.</span>
                    </span>
                </a>

                <a href="Principal.aspx" class="module-card tw-module-card">
                    <span class="tw-module-head">
                        <span class="module-icon tw-module-icon">NA</span>
                        <span>
                            <span class="module-name tw-module-name">N&uacute;meros</span>
                            <span class="tw-chip tw-mt-2">Firma</span>
                        </span>
                    </span>
                    <span>
                        <span class="module-desc tw-module-desc">Consultas internas y gesti&oacute;n propia de la firma.</span>
                    </span>
                </a>
            </section>
        </main>

        <footer class="portal-footer">
            &copy; <span id="year"></span> N&uacute;meros Asesores.
        </footer>
    </div>

    <script>
        document.getElementById('year').textContent = new Date().getFullYear();
    </script>
</body>
</html>

