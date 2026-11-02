using ASoftwareVersaoFisioterapiaAPI.Data;
using ASoftwareVersaoFisioterapiaAPI.Model;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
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

        public async Task<IEnumerable<Consulta>> GetAllAsync(int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<Consulta>("GetAllConsultas",
                new { p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> InsertAsync(ConsultaCreateRequest consulta, int idUsuario)
        {
            // Data passada, dono do paciente e conflito de horário são validados na procedure
            var parameters = new DynamicParameters(new
            {
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_statusPagamento = consulta.StatusPagamento,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorPago = consulta.ValorPago,
                p_vencimento = consulta.Vencimento.Date,
                p_fkidUsuario = idUsuario,
                p_fkidPaciente = consulta.FkIdPaciente
            });
            parameters.Add("p_idConsulta", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertConsulta", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<int>("p_idConsulta");
        }

        public async Task UpdateAsync(int id, int idUsuario, ConsultaUpdateRequest consulta)
        {
            // Consulta inexistente (ou de outro usuário), data passada e conflito de horário são validados na procedure
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("AtualizarConsultaPorID", new
            {
                p_idConsulta = id,
                p_idUsuario = idUsuario,
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_statusPagamento = consulta.StatusPagamento,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorPago = consulta.ValorPago,
                p_vencimento = consulta.Vencimento.Date
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteConsulta",
                new { p_idConsulta = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }
    }
}
