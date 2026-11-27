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

        public async Task DeletePatient(int id, int idUsuario)
        {
            using var connection = _connectionFactory.CreateConnection();
            await connection.ExecuteAsync("DeletePatient",
                new { p_idPaciente = id, p_idUsuario = idUsuario }, commandType: CommandType.StoredProcedure);
        }

        public async Task<string> SetPatientPaymentStatus(int id, int idUsuario, bool adimplente)
        {
            using var connection = _connectionFactory.CreateConnection();
            return await connection.ExecuteScalarAsync<string>("SetPatientPaymentStatus",
                new { p_idPaciente = id, p_idUsuario = idUsuario, p_adimplente = adimplente },
                commandType: CommandType.StoredProcedure) ?? string.Empty;
        }
    }
}
