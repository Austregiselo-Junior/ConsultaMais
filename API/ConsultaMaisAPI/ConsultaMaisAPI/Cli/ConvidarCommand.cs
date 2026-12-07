using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using MySqlConnector;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace ConsultaMaisAPI.Cli
{
    /// <summary>
    /// Convida uma pessoa para criar conta: gera um token aleatório, guarda o SHA2 dele no banco
    /// (validade de Convite:ExpiraEmHoras, uso único) e envia por e-mail o link da tela de cadastro.
    /// Só quem tem acesso ao terminal/servidor consegue convidar.
    ///   Local:    dotnet run -- convidar fulano@email.com
    ///   Servidor: docker compose exec api dotnet ConsultaMaisAPI.dll convidar fulano@email.com
    /// </summary>
    public static class ConvidarCommand
    {
        public const string Nome = "convidar";

        public static async Task<int> ExecutarAsync(IServiceProvider services, string[] args)
        {
            using var scope = services.CreateScope();
            var usuarioRepository = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

            var email = args.Length > 1 ? args[1].Trim() : LerEmail();
            if (!new EmailAddressAttribute().IsValid(email) || string.IsNullOrWhiteSpace(email))
            {
                Console.Error.WriteLine("E-mail inválido.");
                return 1;
            }

            var horas = HorasValidade(configuration);
            var (token, link) = NovoConvite(configuration);

            try
            {
                await usuarioRepository.CreateInviteAsync(email, token, horas);
            }
            catch (MySqlException ex)
            {
                // Ex.: já existe usuário com este e-mail
                Console.Error.WriteLine($"Erro do banco: {ex.Message}");
                return 1;
            }

            try
            {
                await emailService.EnviarAsync(email, "Consulta+ - Convite para criar sua conta", Mensagem(link, horas));
                Console.WriteLine($"Convite enviado para {email} (válido por {horas} h).");
            }
            catch (Exception ex)
            {
                // O convite já está salvo: se o e-mail falhar, dá para mandar o link por outro meio
                Console.Error.WriteLine($"Convite criado, mas o e-mail falhou: {ex.Message}");
                Console.WriteLine($"Envie este link manualmente (válido por {horas} h):\n{link}");
            }

            return 0;
        }

        /// <summary>Validade do convite em horas (Convite:ExpiraEmHoras).</summary>
        public static int HorasValidade(IConfiguration configuration) =>
            configuration.GetValue("Convite:ExpiraEmHoras", 48);

        /// <summary>
        /// Gera o token e o link da tela de cadastro. Usado também pela rota POST /Usuario/convite (só em Development).
        /// 32 bytes aleatórios = 64 caracteres hexadecimais: impossível de adivinhar e seguro para usar numa URL.
        /// </summary>
        public static (string Token, string Link) NovoConvite(IConfiguration configuration)
        {
            var urlCadastro = configuration["Convite:UrlCadastro"] ?? "http://localhost:4200/cadastro";
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            return (token, $"{urlCadastro}?convite={token}");
        }

        private static string LerEmail()
        {
            Console.Write("E-mail da pessoa convidada: ");
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }

        private static string Mensagem(string link, int horas) =>
            $"""
            Olá!

            Você foi convidado(a) para criar sua conta no Consulta+.

            Para se cadastrar, acesse o link abaixo:
            {link}

            O link é válido por {horas} horas e pode ser usado apenas uma vez.
            Se você não esperava este convite, ignore este e-mail.

            Equipe Consulta+
            """;
    }
}
