using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using MySqlConnector;

namespace ConsultaMaisAPI.Cli
{
    /// <summary>
    /// Cria a conta de desenvolvedor (tabela developer) pelo terminal. Com ela, o desenvolvedor faz
    /// POST /Developer/login e usa o token em POST /Usuario/convite para gerar convites.
    ///   Local:    dotnet run -- criar-developer
    ///   Servidor: docker compose exec -it api dotnet ConsultaMaisAPI.dll criar-developer
    /// </summary>
    public static class CriarDeveloperCommand
    {
        public const string Nome = "criar-developer";
        private const int TamanhoMinimoSenha = 8;

        public static async Task<int> ExecutarAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var developerRepository = scope.ServiceProvider.GetRequiredService<IDeveloperRepository>();
            var senhaService = scope.ServiceProvider.GetRequiredService<ISenhaService>();

            Console.WriteLine("=== Consulta+: criar desenvolvedor ===");
            Console.Write("Login: ");
            var login = Console.ReadLine()?.Trim() ?? string.Empty;
            if (login.Length is < 3 or > 50)
            {
                Console.Error.WriteLine("O login deve ter de 3 a 50 caracteres.");
                return 1;
            }

            var senha = CriarUsuarioCommand.LerSenha("Senha");
            if (senha.Length is < TamanhoMinimoSenha or > 64)
            {
                Console.Error.WriteLine($"A senha deve ter de {TamanhoMinimoSenha} a 64 caracteres.");
                return 1;
            }
            if (senha != CriarUsuarioCommand.LerSenha("Confirme a senha"))
            {
                Console.Error.WriteLine("As senhas não conferem.");
                return 1;
            }

            try
            {
                var id = await developerRepository.InsertAsync(login, senhaService.GerarHash(senha));
                Console.WriteLine($"Desenvolvedor criado com sucesso (id {id}).");
                return 0;
            }
            catch (MySqlException ex)
            {
                // Ex.: login já existe
                Console.Error.WriteLine($"Erro do banco: {ex.Message}");
                return 1;
            }
        }
    }
}
