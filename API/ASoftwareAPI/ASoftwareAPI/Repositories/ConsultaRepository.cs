using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories
{
    public class ConsultaRepository : IConsultaRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public ConsultaRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IEnumerable<GetAllConsultationTableDetailsDTO>> GetAllConsultationDetail(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<GetAllConsultationTableDetailsDTO>("GetAllConsultationDetail",
                new { p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<GetAllConsultationsTableDTO>> GetAllConsultationsTable(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<GetAllConsultationsTableDTO>("GetAllConsultationsTable",
                new { p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> InsertConsultation(CreateConsultationsDTO consulta, int idUsuario)
        {
            var parameters = new DynamicParameters(new
            {
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorDesconto = consulta.ValorDesconto,
                p_valorPago = consulta.ValorPago,
                p_diaVencimento = consulta.DiaVencimento,
                p_fkidUsuario = idUsuario,
                p_fkidPaciente = consulta.FkIdPaciente
            });
            parameters.Add("p_idConsulta", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertConsultation", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idConsulta");
        }

        public async Task UpdateAsync(int id, int idUsuario, UpdateConsultationsDTO consulta)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("UpdateConsultationById", new
            {
                p_idConsulta = id,
                p_idUsuario = idUsuario,
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorDesconto = consulta.ValorDesconto,
                p_valorPago = consulta.ValorPago,
                p_diaVencimento = consulta.DiaVencimento
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteConsultation",
                new { p_idConsulta = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<decimal> GetConsultationValue(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<decimal>("GetConsultationValue",
                new { p_idConsulta = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }
    }
}
