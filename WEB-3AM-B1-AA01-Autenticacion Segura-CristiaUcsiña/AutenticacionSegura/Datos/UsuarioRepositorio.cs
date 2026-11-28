using AutenticacionSegura.Models;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Datos
{
    // Consultas a la base de datos que Identity no ofrece directamente.
    public class UsuarioRepositorio
    {
        private readonly AppDbContext _db;

        public UsuarioRepositorio(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<UsuarioListado>> ListarAsync()
        {
            var usuarios = await _db.Users
                .OrderBy(u => u.NombreCompleto)
                .ToListAsync();

            var roles = await (
                from ur in _db.UserRoles
                join r in _db.Roles on ur.RoleId equals r.Id
                select new { ur.UserId, Rol = r.Name }
            ).ToListAsync();

            var rolPorUsuario = roles
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Rol)));

            return usuarios.Select(u => new UsuarioListado
            {
                Id = u.Id,
                Nombre = u.NombreCompleto,
                Correo = u.Email ?? string.Empty,
                Rol = rolPorUsuario.TryGetValue(u.Id, out var rol) ? rol : string.Empty,
                Activo = u.Activo
            }).ToList();
        }

        public async Task<int> ContarAdministradoresActivosAsync()
        {
            return await (
                from u in _db.Users
                join ur in _db.UserRoles on u.Id equals ur.UserId
                join r in _db.Roles on ur.RoleId equals r.Id
                where r.Name == RolesApp.Administrador && u.Activo
                select u.Id
            ).CountAsync();
        }
    }
}
