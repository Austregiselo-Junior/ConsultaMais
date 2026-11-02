using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories
{
    public class PacienteRepository : IPacienteRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public PacienteRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<Paciente>> GetAllAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<Paciente>("GetAllPacientes",
                new { p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<Paciente?> GetByIdAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<Paciente>("GetByIdPaciente",
                new { p_idPaciente = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> InsertAsync(PacienteCreateRequest paciente, int idUsuario)
        {
            var parameters = new DynamicParameters(new
            {
                p_nome = paciente.Nome,
                p_telefone = paciente.Telefone,
                p_cpf = paciente.Cpf,
                p_fkidUsuario = idUsuario
            });
            parameters.Add("p_idPaciente", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertPaciente", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idPaciente");
        }

        public async Task UpdateAsync(int id, int idUsuario, PacienteUpdateRequest paciente)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("AtualizarPaciente", new
            {
                p_idPaciente = id,
                p_idUsuario = idUsuario,
                p_nome = paciente.Nome,
                p_telefone = paciente.Telefone
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeletePaciente",
                new { p_idPaciente = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> GetQtdConsultasAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<int>("GetConsultasPorPacientes",
                new { p_idPaciente = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<TabelaSimplesItem>> GetTabelaSimplesAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<TabelaSimplesItem>("GetTableSimples",
                new { p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }
    }
}
