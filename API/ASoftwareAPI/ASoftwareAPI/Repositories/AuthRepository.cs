using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Authorization;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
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

        public async Task<CredencialLoginDTO?> GetCredencialAsync(string cpf)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<CredencialLoginDTO>("GetLoginByCpf",
                new { p_cpf = cpf }, commandType: CommandType.StoredProcedure);
        }

        public async Task RegistrarFalhaLoginAsync(string cpf)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("RegisterLoginFailure", new { p_cpf = cpf }, commandType: CommandType.StoredProcedure);
        }

        public async Task AbrirSessaoAsync(int idUsuario, string jti, int minutos)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("Login", new
            {
                p_idUsuario = idUsuario,
                p_jti = jti,
                p_minutos = minutos
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> SessaoAtivaAsync(string jti)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>("ValidateSession",
                new { p_jti = jti }, commandType: CommandType.StoredProcedure) > 0;
        }

        public async Task LogoutAsync(string jti)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("Logout", new { p_jti = jti }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> RecuperarSenhaAsync(RecuperarSenhaRequestDTO request, string codigo, int minutos)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<string>("RecoverPassword", new
            {
                p_cpf = request.Cpf,
                p_email = request.Email,
                p_codigo = codigo,
                p_minutos = minutos
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> ConferirCodigoAsync(string cpf, string codigo)
        {
            var parameters = new DynamicParameters(new { p_cpf = cpf, p_codigo = codigo });
            parameters.Add("p_idUsuario", dbType: DbType.Int32, direction: ParameterDirection.Output);
            parameters.Add("p_senhaAtual", dbType: DbType.String, size: 255, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("CheckRecoveryCode", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<string>("p_senhaAtual");
        }

        public async Task AtualizarSenhaAsync(string cpf, string codigo, string novaSenhaHash)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("UpdatePassword", new
            {
                p_cpf = cpf,
                p_codigo = codigo,
                p_novaSenha = novaSenhaHash
            }, commandType: CommandType.StoredProcedure);
        }
    }
}
