using ASoftwareVersaoFisioterapiaAPI.DTOs.Request;
using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;

namespace ASoftwareVersaoFisioterapiaAPI.Repositories.Interfaces
{
    public interface IConsultaRepository
    {
        Task<IEnumerable<GetAllConsultationTableDetailsDTO>> GetAllConsultationDetail(int idUsuario);
        Task<IEnumerable<GetAllConsultationsTableDTO>> GetAllConsultationsTable(int idUsuario);
        /// <summary>Cria o paciente e a consulta juntos; devolve os dois ids gerados.</summary>
        Task<(int IdPaciente, int IdConsulta)> InsertConsultation(CreateConsultationsDTO consulta, int idUsuario);
        Task UpdateAsync(int id, int idUsuario, UpdateConsultationsDTO consulta);
        Task DeleteAsync(int id, int idUsuario);
        Task<decimal> GetConsultationValue(int id, int idUsuario);
        /// <summary>Data, valor final e custo das consultas do usuário no período (nulo = sem limite).</summary>
        Task<IEnumerable<ConsultationFinancialDataDTO>> GetConsultationsByPeriod(int idUsuario, DateOnly? inicio, DateOnly? fim);
        /// <summary>Consultas do dia (de todos os usuários) que ainda não receberam o lembrete de WhatsApp.</summary>
        Task<IEnumerable<ConsultaLembreteDTO>> GetConsultationsForReminder(DateOnly dia);
        Task MarkReminderSent(int idConsulta);
    }
}
