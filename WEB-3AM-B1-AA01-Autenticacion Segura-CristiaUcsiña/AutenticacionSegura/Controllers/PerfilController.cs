using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutenticacionSegura.Controllers
{
    // Todas las acciones exigen usuario autenticado; cada usuario solo ve y cambia SUS datos.
    [Authorize]
    public class PerfilController : Controller
    {
        private readonly UsuarioServicio _usuarios;

        public PerfilController(UsuarioServicio usuarios)
        {
            _usuarios = usuarios;
        }

        private string IdActual => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var perfil = await _usuarios.ObtenerPerfilAsync(IdActual);
            if (perfil == null)
                return RedirectToAction("Login", "Cuenta");

            return View(perfil);
        }

        [HttpGet]
        public IActionResult CambiarPassword()
        {
            return View(new CambiarPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarPassword(CambiarPasswordViewModel modelo)
        {
            if (!ModelState.IsValid)
                return View(modelo);

            var resultado = await _usuarios.CambiarPasswordAsync(IdActual, modelo);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                    ModelState.AddModelError(string.Empty, error);
                return View(modelo);
            }

            TempData["Mensaje"] = "Contraseña actualizada correctamente.";
            return RedirectToAction(nameof(Index));
        }
    }
}
