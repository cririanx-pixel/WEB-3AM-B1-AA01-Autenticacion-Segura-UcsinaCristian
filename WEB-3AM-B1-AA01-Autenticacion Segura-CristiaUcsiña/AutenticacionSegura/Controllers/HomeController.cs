using AutenticacionSegura.Negocio;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutenticacionSegura.Controllers
{
    public class HomeController : Controller
    {
        private readonly UsuarioServicio _usuarios;

        public HomeController(UsuarioServicio usuarios)
        {
            _usuarios = usuarios;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> AreaPersonal()
        {
            string id = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var perfil = await _usuarios.ObtenerPerfilAsync(id);
            if (perfil == null)
                return RedirectToAction("Login", "Cuenta");

            return View(perfil);
        }
    }
}
