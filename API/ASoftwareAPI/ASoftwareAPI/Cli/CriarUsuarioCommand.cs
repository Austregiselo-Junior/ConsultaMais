using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using MySqlConnector;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ASoftwareVersaoFisioterapiaAPI.Cli
{
    /// <summary>
    /// Cria uma conta de usuário pelo terminal. O sistema é fechado da clínica: não há cadastro público,
    /// só o desenvolvedor (com acesso ao servidor) cria contas. Como não existe endpoint, não há o que atacar pela internet.
    ///   Local:    dotnet run -- convidar fulano@email.com   → envia o link de convite para a pessoa criar a conta
    ///   dotnet run -- criar-usuario               → cria a conta direto, sem convite
    ///   Servidor: docker compose exec -it api dotnet ASoftwareVersaoFisioterapiaAPI.dll criar-usuario
    /// </summary>
    public static class CriarUsuarioCommand
    {
        public const string Nome = "criar-usuario";

        public static async Task<int> ExecutarAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var usuarioRepository = scope.ServiceProvider.GetRequiredService<IUsuarioRepository>();
            var senhaService = scope.ServiceProvider.GetRequiredService<ISenhaService>();

            Console.WriteLine("=== ASoftware: criar usuário ===");
            var usuario = new InsertUserDTO
            {
                Cpf = Ler("CPF"),
                Nome = Ler("Nome"),
                Telefone = Ler("Telefone"),
                Email = Ler("E-mail")
            };

            var senha = LerSenha("Senha");
            if (senha != LerSenha("Confirme a senha"))
            {
                Console.Error.WriteLine("As senhas não conferem.");
                return 1;
            }
            usuario.Senha = senha;

            // Mesmas validações do DTO (CPF válido, e-mail, campos obrigatórios) que a API aplicaria
            var erros = new List<ValidationResult>();
            if (!Validator.TryValidateObject(usuario, new ValidationContext(usuario), erros, validateAllProperties: true))
            {
                foreach (var erro in erros)
                    Console.Error.WriteLine($"- {erro.ErrorMessage}");
                return 1;
            }

            try
            {
                var id = await usuarioRepository.InsertUserAsync(usuario, senhaService.GerarHash(usuario.Senha));
                Console.WriteLine($"Usuário criado com sucesso (id {id}).");
                return 0;
            }
            catch (MySqlException ex)
            {
                // Ex.: CPF ou e-mail já cadastrados (unique)
                Console.Error.WriteLine($"Erro do banco: {ex.Message}");
                return 1;
            }
        }

        private static string Ler(string campo)
        {
            Console.Write($"{campo}: ");
            return Console.ReadLine()?.Trim() ?? string.Empty;
        }

        /// <summary>Lê a senha sem mostrar o que é digitado na tela.</summary>
        private static string LerSenha(string campo)
        {
            Console.Write($"{campo}: ");
            if (Console.IsInputRedirected)
                return Console.ReadLine() ?? string.Empty;

            var senha = new StringBuilder();
            while (true)
            {
                var tecla = Console.ReadKey(intercept: true);
                if (tecla.Key == ConsoleKey.Enter)
                    break;
                if (tecla.Key == ConsoleKey.Backspace)
                {
                    if (senha.Length > 0) senha.Length--;
                    continue;
                }
                if (!char.IsControl(tecla.KeyChar))
                    senha.Append(tecla.KeyChar);
            }
            Console.WriteLine();
            return senha.ToString();
        }
    }
}
