using AutenticacionSegura.Datos;
using AutenticacionSegura.Models;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Negocio
{
    // Perfil propio y administración de usuarios (solo Administrador).
    public class UsuarioServicio
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;
        private readonly UsuarioRepositorio _repositorio;

        public UsuarioServicio(
            UserManager<Usuario> userManager,
            SignInManager<Usuario> signInManager,
            UsuarioRepositorio repositorio)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _repositorio = repositorio;
        }

        // ---------- Perfil propio ----------

        public async Task<PerfilViewModel?> ObtenerPerfilAsync(string idUsuario)
        {
            var usuario = await _userManager.FindByIdAsync(idUsuario);
            if (usuario == null)
                return null;

            var roles = await _userManager.GetRolesAsync(usuario);
            return new PerfilViewModel
            {
                Nombre = usuario.NombreCompleto,
                Correo = usuario.Email ?? string.Empty,
                Rol = roles.FirstOrDefault() ?? string.Empty
            };
        }

        public async Task<ResultadoOperacion> CambiarPasswordAsync(string idUsuario, CambiarPasswordViewModel modelo)
        {
            var usuario = await _userManager.FindByIdAsync(idUsuario);
            if (usuario == null)
                return ResultadoOperacion.Fallo("Usuario no encontrado.");

            // Exige la contraseña actual; si es incorrecta NO se modifica nada.
            var resultado = await _userManager.ChangePasswordAsync(usuario, modelo.PasswordActual, modelo.PasswordNueva);
            if (!resultado.Succeeded)
                return ResultadoOperacion.Fallo(resultado.Errors.Select(e => e.Description));

            // Renueva la cookie para que la sesión actual siga válida.
            await _signInManager.RefreshSignInAsync(usuario);
            return ResultadoOperacion.Ok();
        }

        // ---------- Administración ----------

        public Task<List<UsuarioListado>> ListarAsync() => _repositorio.ListarAsync();

        public async Task<ResultadoOperacion> CambiarRolAsync(string idActor, string idUsuario, string rolNuevo)
        {
            if (!await ActorEsAdministradorAsync(idActor))
                return ResultadoOperacion.Fallo("No tiene permisos para realizar esta operación.");

            if (!RolesApp.Todos.Contains(rolNuevo))
                return ResultadoOperacion.Fallo("El rol indicado no es válido.");

            var usuario = await _userManager.FindByIdAsync(idUsuario);
            if (usuario == null)
                return ResultadoOperacion.Fallo("Usuario no encontrado.");

            var rolesActuales = await _userManager.GetRolesAsync(usuario);
            if (rolesActuales.Count == 1 && rolesActuales[0] == rolNuevo)
                return ResultadoOperacion.Ok();

            bool eraAdministrador = rolesActuales.Contains(RolesApp.Administrador);
            if (eraAdministrador && rolNuevo != RolesApp.Administrador && usuario.Activo
                && await _repositorio.ContarAdministradoresActivosAsync() <= 1)
            {
                return ResultadoOperacion.Fallo("No se puede quitar el rol al último administrador activo.");
            }

            if (rolesActuales.Count > 0)
                await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
            await _userManager.AddToRoleAsync(usuario, rolNuevo);

            // Fuerza a que el usuario afectado vuelva a iniciar sesión con sus nuevos permisos.
            await _userManager.UpdateSecurityStampAsync(usuario);
            return ResultadoOperacion.Ok();
        }

        public async Task<ResultadoOperacion> CambiarEstadoAsync(string idActor, string idUsuario, bool activo)
        {
            if (!await ActorEsAdministradorAsync(idActor))
                return ResultadoOperacion.Fallo("No tiene permisos para realizar esta operación.");

            var usuario = await _userManager.FindByIdAsync(idUsuario);
            if (usuario == null)
                return ResultadoOperacion.Fallo("Usuario no encontrado.");

            if (!activo && usuario.Activo
                && await _userManager.IsInRoleAsync(usuario, RolesApp.Administrador)
                && await _repositorio.ContarAdministradoresActivosAsync() <= 1)
            {
                return ResultadoOperacion.Fallo("No se puede deshabilitar al último administrador activo.");
            }

            usuario.Activo = activo;
            var resultado = await _userManager.UpdateAsync(usuario);
            if (!resultado.Succeeded)
                return ResultadoOperacion.Fallo(resultado.Errors.Select(e => e.Description));

            // Al deshabilitar, se invalida la sesión que el usuario tenga abierta.
            if (!activo)
                await _userManager.UpdateSecurityStampAsync(usuario);

            return ResultadoOperacion.Ok();
        }

        // Control de acceso en la capa de negocio (además de [Authorize] en el controlador).
        private async Task<bool> ActorEsAdministradorAsync(string idActor)
        {
            var actor = await _userManager.FindByIdAsync(idActor);
            return actor != null && actor.Activo
                && await _userManager.IsInRoleAsync(actor, RolesApp.Administrador);
        }
    }
}
