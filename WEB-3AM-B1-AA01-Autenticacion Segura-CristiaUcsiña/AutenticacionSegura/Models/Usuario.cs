using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AutenticacionSegura.Models
{
    // Usuario de ASP.NET Core Identity con dos campos adicionales.
    public class Usuario : IdentityUser
    {
        [MaxLength(100)]
        public string NombreCompleto { get; set; } = string.Empty;

        // false = cuenta deshabilitada por un administrador
        public bool Activo { get; set; } = true;
    }
}
