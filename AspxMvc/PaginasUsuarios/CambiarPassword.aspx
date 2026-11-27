<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="CambiarPassword.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.CambiarPassword" %>
<!DOCTYPE html>
<html lang="es">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>Cambio de contraseña requerido · CRM</title>
    <link href="~/Content/cambio-password.css?v=20261007b" rel="stylesheet" runat="server" />
    <script>
        if (window.top !== window.self) window.top.location.replace(window.location.href);
    </script>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <main class="password-overlay">
        <section class="password-card" role="dialog" aria-modal="true" aria-labelledby="password-title" aria-describedby="password-guidance">
            <header class="password-header">
                <span class="password-icon" aria-hidden="true"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"><rect x="5" y="10" width="14" height="11" rx="3" /><path d="M8 10V7a4 4 0 018 0v3M12 14v3" /></svg></span>
                <p class="password-eyebrow">SEGURIDAD DE TU CUENTA</p>
                <h1 id="password-title">Cambio de contraseña requerido</h1>
                <p id="password-guidance">Por seguridad, debes cambiar tu contraseña.</p>
            </header>
            <form id="PasswordForm" runat="server">
                <div class="password-body">
                    <p class="password-description">La contraseña asignada por el administrador es temporal. Crea una contraseña personal para continuar.</p>
                    <asp:Label ID="MensajeError" runat="server" CssClass="password-error" Visible="false" role="alert" />
                    <div class="password-field">
                        <asp:Label runat="server" AssociatedControlID="PasswordActual" Text="Contraseña actual" />
                        <div class="password-input">
                            <asp:TextBox ID="PasswordActual" runat="server" TextMode="Password" EnableViewState="false" MaxLength="80" autocomplete="current-password" required="required" />
                            <button type="button" class="password-eye" aria-label="Mostrar contraseña actual" aria-pressed="false">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /><path class="password-eye-slash" d="m3 3 18 18" /></svg>
                            </button>
                        </div>
                    </div>
                    <div class="password-field">
                        <asp:Label runat="server" AssociatedControlID="PasswordNueva" Text="Nueva contraseña" />
                        <div class="password-input">
                            <asp:TextBox ID="PasswordNueva" runat="server" TextMode="Password" EnableViewState="false" MaxLength="27" autocomplete="new-password" required="required" aria-describedby="password-help" />
                            <button type="button" class="password-eye" aria-label="Mostrar nueva contraseña" aria-pressed="false">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /><path class="password-eye-slash" d="m3 3 18 18" /></svg>
                            </button>
                        </div>
                        <small id="password-help">Usa al menos 8 caracteres y una contraseña diferente de la temporal.</small>
                    </div>
                    <div class="password-field">
                        <asp:Label runat="server" AssociatedControlID="PasswordConfirmacion" Text="Confirmar nueva contraseña" />
                        <div class="password-input">
                            <asp:TextBox ID="PasswordConfirmacion" runat="server" TextMode="Password" EnableViewState="false" MaxLength="27" autocomplete="new-password" required="required" aria-describedby="password-mismatch" />
                            <button type="button" class="password-eye" aria-label="Mostrar confirmación de contraseña" aria-pressed="false">
                                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /><path class="password-eye-slash" d="m3 3 18 18" /></svg>
                            </button>
                        </div>
                        <span id="password-mismatch" class="password-mismatch" hidden aria-live="polite">Las contraseñas nuevas no coinciden.</span>
                    </div>
                </div>
                <footer class="password-footer">
                    <a class="password-logout" href="<%= ResolveUrl("~/Cuenta/Salir") %>">Cerrar sesión</a>
                    <asp:Button ID="Guardar" runat="server" Text="Cambiar contraseña" OnClick="Guardar_Click" CssClass="password-submit" />
                </footer>
            </form>
        </section>
    </main>
    <script>
        (function () {
            var form = document.getElementById('<%= PasswordForm.ClientID %>');
            var nueva = document.getElementById('<%= PasswordNueva.ClientID %>');
            var confirmacion = document.getElementById('<%= PasswordConfirmacion.ClientID %>');
            var mensaje = document.getElementById('password-mismatch');
            form.querySelectorAll('.password-eye').forEach(function (button) {
                var input = button.parentElement.querySelector('input');
                var etiqueta = button.getAttribute('aria-label');
                button.addEventListener('click', function () {
                    var visible = input.type === 'password';
                    input.type = visible ? 'text' : 'password';
                    button.setAttribute('aria-pressed', visible ? 'true' : 'false');
                    button.setAttribute('aria-label', visible ? etiqueta.replace('Mostrar', 'Ocultar') : etiqueta);
                });
            });
            function validar() {
                var diferentes = confirmacion.value.length > 0 && nueva.value !== confirmacion.value;
                confirmacion.setCustomValidity(diferentes ? 'Las contraseñas nuevas no coinciden.' : '');
                confirmacion.setAttribute('aria-invalid', diferentes ? 'true' : 'false');
                mensaje.hidden = !diferentes;
                return !diferentes;
            }
            nueva.addEventListener('input', validar);
            confirmacion.addEventListener('input', validar);
            form.addEventListener('submit', function (event) {
                if (!validar()) {
                    event.preventDefault();
                    confirmacion.reportValidity();
                }
            });
        })();
    </script>
</body>
</html>
