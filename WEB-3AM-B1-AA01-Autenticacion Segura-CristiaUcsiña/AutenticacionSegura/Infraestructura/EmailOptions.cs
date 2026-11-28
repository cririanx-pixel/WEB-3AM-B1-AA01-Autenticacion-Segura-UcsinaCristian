namespace AutenticacionSegura.Infraestructura
{
    // Se llena con la sección "Correo". Host y Puerto vienen de appsettings.json;
    // Usuario y Password vienen de User Secrets o variables de entorno.
    public class EmailOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Puerto { get; set; } = 587;
        public string Usuario { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Remitente { get; set; } = string.Empty;       // opcional: si está vacío se usa Usuario
        public string NombreRemitente { get; set; } = "Taller Mecánico";
    }
}
