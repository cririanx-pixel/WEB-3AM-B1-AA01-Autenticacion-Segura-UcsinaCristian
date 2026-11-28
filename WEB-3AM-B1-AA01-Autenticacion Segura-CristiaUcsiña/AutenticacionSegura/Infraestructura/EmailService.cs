using AutenticacionSegura.Negocio;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace AutenticacionSegura.Infraestructura
{
    // Envío REAL de correo por SMTP (no es una simulación).
    public class EmailService : IEmailService
    {
        private readonly EmailOptions _opciones;

        public EmailService(IOptions<EmailOptions> opciones)
        {
            _opciones = opciones.Value;
        }

        public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
        {
            if (string.IsNullOrWhiteSpace(_opciones.Host)
                || string.IsNullOrWhiteSpace(_opciones.Usuario)
                || string.IsNullOrWhiteSpace(_opciones.Password))
            {
                throw new InvalidOperationException(
                    "Falta configurar el correo (Correo:Host, Correo:Usuario, Correo:Password). Use User Secrets.");
            }

            string remitente = string.IsNullOrWhiteSpace(_opciones.Remitente) ? _opciones.Usuario : _opciones.Remitente;

            using var mensaje = new MailMessage
            {
                From = new MailAddress(remitente, _opciones.NombreRemitente),
                Subject = asunto,
                Body = cuerpoHtml,
                IsBodyHtml = true
            };
            mensaje.To.Add(destinatario);

            using var cliente = new SmtpClient(_opciones.Host, _opciones.Puerto)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(_opciones.Usuario, _opciones.Password)
            };

            await cliente.SendMailAsync(mensaje);
        }
    }
}
