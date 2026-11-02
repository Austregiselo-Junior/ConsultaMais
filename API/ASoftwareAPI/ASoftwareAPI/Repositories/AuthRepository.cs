using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories
{
    public class AuthRepository : IAuthRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public AuthRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<UsuarioLogado> LoginAsync(LoginRequest login, string jti, int minutos)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<UsuarioLogado>("Login", new
            {
                p_cpf = login.Cpf,
                p_senha = login.Senha,
                p_jti = jti,
                p_minutos = minutos
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> SessaoAtivaAsync(string jti)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>("ValidarSessao",
                new { p_jti = jti }, commandType: CommandType.StoredProcedure) > 0;
        }

        public async Task LogoutAsync(string jti)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("RegistrarLogout", new { p_jti = jti }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> RecuperarSenhaAsync(RecuperarSenhaRequest request, string codigo, int minutos)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<string>("RecuperarSenha", new
            {
                p_cpf = request.Cpf,
                p_email = request.Email,
                p_codigo = codigo,
                p_minutos = minutos
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task AtualizarSenhaAsync(AtualizarSenhaRequest request)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("AtualizarSenha", new
            {
                p_cpf = request.Cpf,
                p_codigo = request.Codigo,
                p_novaSenha = request.NovaSenha,
                p_confirmacao = request.Confirmacao
            }, commandType: CommandType.StoredProcedure);
        }
    }
}
