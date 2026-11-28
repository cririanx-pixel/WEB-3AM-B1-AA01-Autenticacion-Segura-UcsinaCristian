using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers
{
    public class CuentaController : Controller
    {
        private readonly AutenticacionServicio _auth;

        public CuentaController(AutenticacionServicio auth)
        {
            _auth = auth;
        }

        // ---------- Registro ----------

        [HttpGet]
        public IActionResult Registro()
        {
            return View(new RegistroViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(RegistroViewModel modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var resultado = await _auth.RegistrarAsync(modelo);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                    ModelState.AddModelError(string.Empty, error);
                return View(modelo);
            }

            TempData["Mensaje"] = "Cuenta creada correctamente. Ya puede iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        // ---------- Login / Logout ----------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel modelo, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(modelo);

            var resultado = await _auth.IniciarSesionAsync(modelo);
            if (!resultado.Exito)
            {
                ModelState.AddModelError(string.Empty, resultado.Mensaje);
                return View(modelo);
            }

            // Solo se redirige a rutas locales (evita redirecciones abiertas)
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction("AreaPersonal", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _auth.CerrarSesionAsync();
            return RedirectToAction("Index", "Home");
        }

        // ---------- Recuperación de contraseña ----------

        [HttpGet]
        public IActionResult OlvidePassword()
        {
            return View(new OlvidePasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OlvidePassword(OlvidePasswordViewModel modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            bool enviado = await _auth.SolicitarRecuperacionAsync(modelo.Correo, token =>
                Url.Action("RestablecerPassword", "Cuenta",
                    new { correo = modelo.Correo, token }, Request.Scheme)!);

            if (!enviado)
            {
                ModelState.AddModelError(string.Empty, "No fue posible enviar el correo en este momento. Intente más tarde.");
                return View(modelo);
            }

            return RedirectToAction(nameof(OlvidePasswordConfirmacion));
        }

        [HttpGet]
        public IActionResult OlvidePasswordConfirmacion()
        {
            return View();
        }

        [HttpGet]
        public IActionResult RestablecerPassword(string? correo, string? token)
        {
            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "El enlace de recuperación no es válido.";
                return RedirectToAction(nameof(Login));
            }

            return View(new RestablecerPasswordViewModel { Correo = correo, Token = token });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestablecerPassword(RestablecerPasswordViewModel modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var resultado = await _auth.RestablecerPasswordAsync(modelo);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                    ModelState.AddModelError(string.Empty, error);
                return View(modelo);
            }

            return RedirectToAction(nameof(RestablecerPasswordConfirmacion));
        }

        [HttpGet]
        public IActionResult RestablecerPasswordConfirmacion()
        {
            return View();
        }

        // ---------- Acceso denegado ----------

        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }
    }
}
