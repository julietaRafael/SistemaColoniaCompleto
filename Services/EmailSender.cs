using System.Net;
using System.Net.Mail;

namespace Colonia.LoginApi.Services
{
    public sealed class EmailSender
    {
        private readonly IConfiguration _cfg;
        public EmailSender(IConfiguration cfg) => _cfg = cfg;

        public void Send(string to, string subject, string html)
        {
            var s = _cfg.GetSection("Smtp");
            var host = s["Host"];
            var port = int.Parse(s["Port"] ?? "587");
            var user = s["User"];
            var pass = (s["Pass"] ?? "").Replace(" ", "");
            var from = s["From"] ?? user;
            var useStartTls = bool.Parse(s["UseStartTls"] ?? "true");

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                throw new InvalidOperationException("SMTP no configurado (Host/User/Pass)");
            if (host!.Contains("@"))
                throw new InvalidOperationException("Smtp:Host debe ser el servidor (p.ej. smtp.gmail.com)");

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = useStartTls,
                UseDefaultCredentials = false,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                Credentials = new NetworkCredential(user, pass),
                Timeout = 15000
            };
            using var message = new MailMessage(from!, to, subject, html) { IsBodyHtml = true };
            client.Send(message);
        }
    }
}
