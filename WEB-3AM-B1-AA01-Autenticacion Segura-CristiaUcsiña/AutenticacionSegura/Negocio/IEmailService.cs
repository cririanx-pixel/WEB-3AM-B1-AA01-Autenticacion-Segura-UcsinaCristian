namespace AutenticacionSegura.Negocio
{
    // La capa de negocio solo pide "enviar un correo"; la implementación real
    // (SMTP) está en la carpeta Infraestructura.
    public interface IEmailService
    {
        Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml);
    }
}
