using ConsultaMaisAPI.Data;
using ConsultaMaisAPI.DTOs.Request;
using ConsultaMaisAPI.DTOs.Response;
using ConsultaMaisAPI.Repositories.Interfaces;
using Dapper;
using System.Data;

namespace ConsultaMaisAPI.Repositories
{
    public class ConsultaRepository : IConsultaRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public ConsultaRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        /// <summary>Campos opcionais em branco são gravados como null no banco.</summary>
        private static string? NullSeVazio(string? valor) =>
            string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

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

        public async Task<(int IdPaciente, int IdConsulta)> InsertConsultation(CreateConsultationsDTO consulta, int idUsuario)
        {
            // A procedure cria o paciente (InsertPatient) e a consulta na mesma transação
            var parameters = new DynamicParameters(new
            {
                p_nome = consulta.Nome,
                p_telefone = consulta.Telefone,
                p_cpf = consulta.Cpf,
                p_cep = NullSeVazio(consulta.Cep),
                p_logradouro = NullSeVazio(consulta.Logradouro),
                p_numero = NullSeVazio(consulta.Numero),
                p_bairro = NullSeVazio(consulta.Bairro),
                p_statusPagamento = consulta.StatusPagamento,
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorDesconto = consulta.ValorDesconto,
                p_custoConsulta = consulta.CustoConsulta,
                p_diaVencimento = consulta.DiaVencimento,
                p_fkidUsuario = idUsuario
            });
            parameters.Add("p_idPaciente", dbType: DbType.Int32, direction: ParameterDirection.Output);
            parameters.Add("p_idConsulta", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("InsertConsultation", parameters, commandType: CommandType.StoredProcedure);

            return (parameters.Get<int>("p_idPaciente"), parameters.Get<int>("p_idConsulta"));
        }

        public async Task UpdateAsync(int id, int idUsuario, UpdateConsultationsDTO consulta)
        {
            // A procedure atualiza o paciente (UpdatePatient) e a consulta na mesma transação
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("UpdateConsultationById", new
            {
                p_idConsulta = id,
                p_idUsuario = idUsuario,
                p_nome = consulta.Nome,
                p_telefone = consulta.Telefone,
                p_cep = NullSeVazio(consulta.Cep),
                p_logradouro = NullSeVazio(consulta.Logradouro),
                p_numero = NullSeVazio(consulta.Numero),
                p_bairro = NullSeVazio(consulta.Bairro),
                p_statusPagamento = consulta.StatusPagamento,
                p_dataConsulta = consulta.DataConsulta,
                p_duracaoMinutos = consulta.DuracaoMinutos,
                p_categoria = consulta.Categoria,
                p_valorConsulta = consulta.ValorConsulta,
                p_valorDesconto = consulta.ValorDesconto,
                p_custoConsulta = consulta.CustoConsulta,
                p_diaVencimento = consulta.DiaVencimento
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task DeleteAsync(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteConsultation",
                new { p_idConsulta = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<int> DeleteAllAsync()
        {
            var parameters = new DynamicParameters();
            parameters.Add("p_total", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeleteAllConsultations", parameters, commandType: CommandType.StoredProcedure);
            return parameters.Get<int>("p_total");
        }

        public async Task<decimal> GetConsultationValue(int id, int idUsuario)
        {
            var parameters = new DynamicParameters(new { p_idConsulta = id, p_idUsuario = idUsuario });
            parameters.Add("p_valorFinalConsulta", dbType: DbType.Decimal, direction: ParameterDirection.Output,
                precision: 10, scale: 2);

            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("GetConsultationFinalValue", parameters, commandType: CommandType.StoredProcedure);

            return parameters.Get<decimal>("p_valorFinalConsulta");
        }

        public async Task<IEnumerable<ConsultationFinancialDataDTO>> GetConsultationsByPeriod(int idUsuario, DateOnly? inicio, DateOnly? fim)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<ConsultationFinancialDataDTO>("GetConsultationsByPeriod", new
            {
                p_idUsuario = idUsuario,
                p_inicio = inicio?.ToDateTime(TimeOnly.MinValue),
                p_fim = fim?.ToDateTime(TimeOnly.MinValue)
            }, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<ConsultaLembreteDTO>> GetConsultationsForReminder(DateOnly dia)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QueryAsync<ConsultaLembreteDTO>("GetConsultationsForReminder",
                new { p_dia = dia.ToDateTime(TimeOnly.MinValue) }, commandType: CommandType.StoredProcedure);
        }

        public async Task MarkReminderSent(int idConsulta)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("MarkReminderSent",
                new { p_idConsulta = idConsulta }, commandType: CommandType.StoredProcedure);
        }

        public async Task SetConfirmationToken(int idConsulta, string token)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("SetConfirmationToken",
                new { p_idConsulta = idConsulta, p_token = token }, commandType: CommandType.StoredProcedure);
        }

        public async Task<ConfirmacaoConsultaDTO> ConfirmConsultation(string token)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.QuerySingleAsync<ConfirmacaoConsultaDTO>("ConfirmConsultation",
                new { p_token = token }, commandType: CommandType.StoredProcedure);
        }
    }
}
