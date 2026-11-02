using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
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

        public async Task<IEnumerable<Usuario>> GetAllAsync()
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<Usuario>("GetAllUsuario", commandType: CommandType.StoredProcedure);
        }

        public async Task<Usuario?> GetByIdAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<Usuario>("GetByIdUsuario",
                new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> InsertAsync(UsuarioCreateRequest usuario)
        {
            var parameters = new DynamicParameters(new
            {
                p_cpf = usuario.Cpf,
                p_senha = usuario.Senha,
                p_nome = usuario.Nome,
                p_telefone = usuario.Telefone,
                p_email = usuario.Email
            });
            parameters.Add("p_idUsuario", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertUsuario", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idUsuario");
        }

        public async Task UpdateAsync(int id, UsuarioUpdateRequest usuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("AtualizarUsuario", new
            {
                p_idUsuario = id,
                p_telefone = usuario.Telefone,
                p_email = usuario.Email
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteUsuario", new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> GetQtdPacientesAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>("GetQtdPacientesPorUsuario",
                new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ProximaConsultaItem>> GetProximasConsultasAsync(int id)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<ProximaConsultaItem>("GetProximasConsultas",
                new { p_idUsuario = id }, commandType: CommandType.StoredProcedure);
        }
    }
}
