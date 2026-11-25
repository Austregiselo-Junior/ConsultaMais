using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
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

        public async Task<int> InsertPatient(InsertPatientDTO paciente, int idUsuario)
        {
            var parameters = new DynamicParameters(new
            {
                p_nome = paciente.Nome,
                p_telefone = paciente.Telefone,
                p_cpf = paciente.Cpf,
                p_cep = paciente.Cep,
                p_statusPagamento = paciente.StatusPagamento,
                p_fkidUsuario = idUsuario
            });
            parameters.Add("p_idPaciente", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertPatient", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idPaciente");
        }

        public async Task DeletePatient(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeletePatient",
                new { p_idPaciente = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> SetPatientPaymentStatus(int id, int idUsuario, bool regular)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<string>("SetPatientPaymentStatus",
                new { p_idPaciente = id, p_idUsuario = idUsuario, p_regular = regular },
                commandType: CommandType.StoredProcedure) ?? string.Empty;
        }

        public async Task UpdatePatient(int id, int idUsuario, PacienteUpdateDTO paciente)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("UpdatePatient", new
            {
                p_idPaciente = id,
                p_idUsuario = idUsuario,
                p_nome = paciente.Nome,
                p_telefone = paciente.Telefone,
                p_cep = paciente.Cep,
                p_statusPagamento = paciente.StatusPagamento
            }, commandType: CommandType.StoredProcedure);
        }
    }
}
