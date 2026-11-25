using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using System.Net;
using System.Net.Mail;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Email
{
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
    }

    public class EmailService : IEmailService
    {
        private readonly SmtpSettings _settings;

        public EmailService(IConfiguration configuration)
        {
            _settings = configuration.GetSection("Smtp").Get<SmtpSettings>() ?? new SmtpSettings();
        }

        public async Task EnviarAsync(string destinatario, string assunto, string corpo)
        {
            if (string.IsNullOrWhiteSpace(_settings.Host) || string.IsNullOrWhiteSpace(_settings.User)
                || string.IsNullOrWhiteSpace(_settings.Password))
                throw new InvalidOperationException("Configuração SMTP ausente em appsettings.json (seção 'Smtp').");

            var remetente = string.IsNullOrWhiteSpace(_settings.From) ? _settings.User : _settings.From;

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                Credentials = new NetworkCredential(_settings.User, _settings.Password.Replace(" ", ""))
            };

            using var mensagem = new MailMessage
            {
                From = new MailAddress(remetente, _settings.FromName),
                Subject = assunto,
                Body = corpo
            };
            mensagem.To.Add(destinatario);

            await client.SendMailAsync(mensagem);
        }
    }
}
