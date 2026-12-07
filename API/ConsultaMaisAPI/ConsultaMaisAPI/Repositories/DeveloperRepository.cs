using ConsultaMaisAPI.Data;
using ConsultaMaisAPI.DTOs.Authorization;
using ConsultaMaisAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ConsultaMaisAPI.Repositories
{
    public class DeveloperRepository : IDeveloperRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public DeveloperRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<int> InsertAsync(string login, string senhaHash)
        {
            var parameters = new DynamicParameters(new { p_login = login, p_senha = senhaHash });
            parameters.Add("p_idDeveloper", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertDeveloper", parameters, commandType: CommandType.StoredProcedure);
            return parameters.Get<int>("p_idDeveloper");
        }

        public async Task<CredencialDeveloperDTO?> GetCredencialAsync(string login)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<CredencialDeveloperDTO>("GetDeveloperLogin",
                new { p_login = login }, commandType: CommandType.StoredProcedure);
        }

        public async Task RegistrarFalhaLoginAsync(string login)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("RegisterDeveloperLoginFailure",
                new { p_login = login }, commandType: CommandType.StoredProcedure);
        }

        public async Task AbrirSessaoAsync(int idDeveloper, string jti, int minutos)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeveloperLogin",
                new { p_idDeveloper = idDeveloper, p_jti = jti, p_minutos = minutos },
                commandType: CommandType.StoredProcedure);
        }

        public async Task LogoutAsync(string jti)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeveloperLogout", new { p_jti = jti }, commandType: CommandType.StoredProcedure);
        }
    }
}
