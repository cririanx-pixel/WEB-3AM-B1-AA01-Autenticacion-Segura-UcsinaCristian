using AutenticacionSegura.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Net;

namespace AutenticacionSegura.Negocio
{
    // Registro, inicio/cierre de sesión y recuperación de contraseña.
    public class AutenticacionServicio
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;
        private readonly IEmailService _email;
        private readonly DataProtectionTokenProviderOptions _opcionesToken;
        private readonly ILogger<AutenticacionServicio> _logger;

        public AutenticacionServicio(
            UserManager<Usuario> userManager,
            SignInManager<Usuario> signInManager,
            IEmailService email,
            IOptions<DataProtectionTokenProviderOptions> opcionesToken,
            ILogger<AutenticacionServicio> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _email = email;
            _opcionesToken = opcionesToken.Value;
            _logger = logger;
        }

        public async Task<ResultadoOperacion> RegistrarAsync(RegistroViewModel modelo)
        {
            string nombre = (modelo.Nombre ?? "").Trim();
            string correo = (modelo.Correo ?? "").Trim();

            if (await _userManager.FindByEmailAsync(correo) != null)
                return ResultadoOperacion.Fallo("Ya existe una cuenta registrada con ese correo.");

            var usuario = new Usuario
            {
                UserName = correo,
                Email = correo,
                NombreCompleto = nombre,
                Activo = true
            };

            // CreateAsync valida la política de contraseña y guarda el hash (PBKDF2).
            var creado = await _userManager.CreateAsync(usuario, modelo.Password);
            if (!creado.Succeeded)
                return ResultadoOperacion.Fallo(creado.Errors.Select(e => e.Description));

            // Todo registro público recibe SIEMPRE el rol Cliente.
            var conRol = await _userManager.AddToRoleAsync(usuario, RolesApp.Cliente);
            if (!conRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuario);
                return ResultadoOperacion.Fallo("No se pudo completar el registro. Intente nuevamente.");
            }

            return ResultadoOperacion.Ok();
        }

        public async Task<ResultadoOperacion> IniciarSesionAsync(LoginViewModel modelo)
        {
            const string generico = "Correo o contraseña incorrectos.";

            var usuario = await _userManager.FindByEmailAsync((modelo.Correo ?? "").Trim());
            if (usuario == null || !usuario.Activo)
                return ResultadoOperacion.Fallo(generico);

            // lockoutOnFailure: true => cuenta los intentos fallidos y bloquea temporalmente.
            // isPersistent = Recordarme => cookie persistente (true) o cookie de sesión (false).
            var resultado = await _signInManager.PasswordSignInAsync(
                usuario, modelo.Password, modelo.Recordarme, lockoutOnFailure: true);

            if (resultado.Succeeded)
            {
                const string correoAlerta = "cririanx@gmail.com";
                string asunto = "Alerta de inicio de sesión - Taller Mecánico";
                string cuerpo = $"""
                    <p>Se registró un inicio de sesión en el sistema.</p>
                    <p><strong>Usuario:</strong> {WebUtility.HtmlEncode(usuario.Email ?? "")}</p>
                    <p><strong>Nombre:</strong> {WebUtility.HtmlEncode(usuario.NombreCompleto ?? "")}</p>
                    <p><strong>Fecha y hora (UTC):</strong> {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}</p>
                    """;

                try
                {
                    await _email.EnviarAsync(correoAlerta, asunto, cuerpo);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo enviar la notificación de inicio de sesión a {CorreoAlerta}.", correoAlerta);
                }

                return ResultadoOperacion.Ok();
            }

            if (resultado.IsLockedOut)
                return ResultadoOperacion.Fallo("La cuenta está bloqueada temporalmente por demasiados intentos fallidos. Intente nuevamente más tarde.");

            return ResultadoOperacion.Fallo(generico);
        }

        public async Task CerrarSesionAsync()
        {
            await _signInManager.SignOutAsync();
        }

        // construirEnlace recibe el token y devuelve la URL completa (la arma el controlador).
        // Devuelve false solo si falló el envío real del correo.
        public async Task<bool> SolicitarRecuperacionAsync(string correo, Func<string, string> construirEnlace)
        {
            var usuario = await _userManager.FindByEmailAsync((correo ?? "").Trim());

            // Misma respuesta exista o no la cuenta, para no revelar qué correos están registrados.
            if (usuario == null || !usuario.Activo)
                return true;

            string token = await _userManager.GeneratePasswordResetTokenAsync(usuario);
            string enlace = construirEnlace(token);
            int minutos = (int)_opcionesToken.TokenLifespan.TotalMinutes;

            string cuerpo = $"""
                <p>Hola {WebUtility.HtmlEncode(usuario.NombreCompleto)},</p>
                <p>Recibimos una solicitud para restablecer su contraseña. Haga clic en el siguiente enlace:</p>
                <p><a href="{WebUtility.HtmlEncode(enlace)}">Restablecer mi contraseña</a></p>
                <p>El enlace vence en {minutos} minutos y solo puede usarse una vez.</p>
                <p>Si usted no hizo esta solicitud, ignore este mensaje.</p>
                """;

            try
            {
                await _email.EnviarAsync(usuario.Email!, "Recuperación de contraseña", cuerpo);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el correo de recuperación.");
                return false;
            }
        }

        public async Task<ResultadoOperacion> RestablecerPasswordAsync(RestablecerPasswordViewModel modelo)
        {
            const string tokenInvalido = "El enlace de recuperación no es válido, ya fue utilizado o ha vencido.";

            var usuario = await _userManager.FindByEmailAsync((modelo.Correo ?? "").Trim());
            if (usuario == null || !usuario.Activo)
                return ResultadoOperacion.Fallo(tokenInvalido);

            // Identity valida el token (firma y vencimiento). Al cambiar la contraseña se renueva
            // el SecurityStamp, por eso el mismo token ya no sirve una segunda vez.
            var resultado = await _userManager.ResetPasswordAsync(usuario, modelo.Token, modelo.Password);
            if (!resultado.Succeeded)
                return ResultadoOperacion.Fallo(resultado.Errors.Select(e => e.Description));

            // El correo demostró la identidad: se limpia el bloqueo por intentos fallidos.
            await _userManager.SetLockoutEndDateAsync(usuario, null);
            await _userManager.ResetAccessFailedCountAsync(usuario);

            return ResultadoOperacion.Ok();
        }
    }
}
