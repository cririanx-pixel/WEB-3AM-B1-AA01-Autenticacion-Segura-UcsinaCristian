namespace AutenticacionSegura.Models
{
    // Fila de la tabla de usuarios de la pantalla del administrador.
    public class UsuarioListado
    {
        public string Id { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Rol { get; set; } = string.Empty;
        public bool Activo { get; set; }
    }
}
