using AutenticacionSegura.Models;
using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutenticacionSegura.Controllers
{
    // Solo el rol Administrador. Un Cliente recibe "Acceso denegado" desde el servidor.
    [Authorize(Roles = RolesApp.Administrador)]
    public class AdminController : Controller
    {
        private readonly UsuarioServicio _usuarios;

        public AdminController(UsuarioServicio usuarios)
        {
            _usuarios = usuarios;
        }

        private string IdActual => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet]
        public async Task<IActionResult> Usuarios()
        {
            var lista = await _usuarios.ListarAsync();
            return View(lista);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarRol(string id, string rol)
        {
            var resultado = await _usuarios.CambiarRolAsync(IdActual, id, rol);
            if (resultado.Exito)
                TempData["Mensaje"] = "Rol actualizado correctamente.";
            else
                TempData["Error"] = resultado.Mensaje;

            return RedirectToAction(nameof(Usuarios));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(string id, bool activo)
        {
            var resultado = await _usuarios.CambiarEstadoAsync(IdActual, id, activo);
            if (resultado.Exito)
                TempData["Mensaje"] = activo ? "Cuenta habilitada correctamente." : "Cuenta deshabilitada correctamente.";
            else
                TempData["Error"] = resultado.Mensaje;

            return RedirectToAction(nameof(Usuarios));
        }
    }
}
