using System.ComponentModel.DataAnnotations;

namespace AutenticacionSegura.Models
{
    public class OlvidePasswordViewModel
    {
        [Required(ErrorMessage = "Ingrese su correo.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [Display(Name = "Correo electrónico")]
        public string Correo { get; set; } = string.Empty;
    }
}
