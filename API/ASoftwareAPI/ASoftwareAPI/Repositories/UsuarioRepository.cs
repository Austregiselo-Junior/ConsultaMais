using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public UsuarioRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<GetUserByIdDTO?> GetUserById(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<GetUserByIdDTO>("GetUserById",
                new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> InsertUserAsync(InsertUserDTO usuario, string senhaHash)
        {
            var parameters = new DynamicParameters(new
            {
                p_cpf = usuario.Cpf,
                p_senha = senhaHash,
                p_nome = usuario.Nome,
                p_telefone = usuario.Telefone,
                p_email = usuario.Email
            });
            parameters.Add("p_idUsuario", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertUser", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idUsuario");
        }

        public async Task CreateInviteAsync(string email, string token, int horas)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("CreateInvite",
                new { p_email = email, p_token = token, p_horas = horas }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> GetInviteEmailAsync(string token)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<string>("GetInviteEmail",
                new { p_token = token }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> RegisterByInviteAsync(RegisterByInviteDTO usuario, string senhaHash)
        {
            // A procedure confere o convite, cria o usuário (InsertUser) e marca o convite como usado na mesma transação
            var parameters = new DynamicParameters(new
            {
                p_token = usuario.Convite,
                p_cpf = usuario.Cpf,
                p_senha = senhaHash,
                p_nome = usuario.Nome,
                p_telefone = usuario.Telefone
            });
            parameters.Add("p_idUsuario", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("RegisterUserByInvite", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idUsuario");
        }

        public async Task UpdateUserAsync(int id, UpdateUserDTO usuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("UpdateUser", new
            {
                p_idUsuario = id,
                p_telefone = usuario.Telefone,
                p_email = usuario.Email
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteUserAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteUser", new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> GetPatientCountByUser(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>("GetPatientCountByUser",
                new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }
    }
}
