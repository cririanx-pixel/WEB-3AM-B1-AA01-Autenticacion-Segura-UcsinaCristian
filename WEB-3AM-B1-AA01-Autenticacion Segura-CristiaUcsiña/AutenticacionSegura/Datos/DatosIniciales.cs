using AutenticacionSegura.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Datos
{
    // Seeding: aplica migraciones, crea los roles y el administrador inicial.
    // El correo y la contraseña del administrador vienen de User Secrets (no del código).
    public static class DatosIniciales
    {
        public static async Task InicializarAsync(IServiceProvider servicios)
        {
            var db = servicios.GetRequiredService<AppDbContext>();
            var roleManager = servicios.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = servicios.GetRequiredService<UserManager<Usuario>>();
            var config = servicios.GetRequiredService<IConfiguration>();
            var logger = servicios.GetRequiredService<ILoggerFactory>().CreateLogger("DatosIniciales");

            await db.Database.MigrateAsync();

            foreach (var rol in RolesApp.Todos)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                    await roleManager.CreateAsync(new IdentityRole(rol));
            }

            string? correo = config["AdminInicial:Correo"];
            string? password = config["AdminInicial:Password"];
            string nombre = config["AdminInicial:Nombre"] ?? "Administrador";

            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No se configuró AdminInicial:Correo / AdminInicial:Password en User Secrets. No se creó el administrador inicial.");
                return;
            }

            if (await userManager.FindByEmailAsync(correo) != null)
                return;

            var admin = new Usuario
            {
                UserName = correo,
                Email = correo,
                NombreCompleto = nombre,
                Activo = true
            };

            var creado = await userManager.CreateAsync(admin, password);
            if (!creado.Succeeded)
            {
                logger.LogWarning("No se pudo crear el administrador inicial: {Errores}",
                    string.Join(" | ", creado.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, RolesApp.Administrador);
        }
    }
}
