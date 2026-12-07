using ConsultaMaisAPI.DTOs.Request;
using ConsultaMaisAPI.DTOs.Response;

namespace ConsultaMaisAPI.Repositories.Interfaces
{
    public interface IConsultaRepository
    {
        Task<IEnumerable<GetAllConsultationTableDetailsDTO>> GetAllConsultationDetail(int idUsuario);
        Task<IEnumerable<GetAllConsultationsTableDTO>> GetAllConsultationsTable(int idUsuario);
        /// <summary>Cria o paciente e a consulta juntos; devolve os dois ids gerados.</summary>
        Task<(int IdPaciente, int IdConsulta)> InsertConsultation(CreateConsultationsDTO consulta, int idUsuario);
        Task UpdateAsync(int id, int idUsuario, UpdateConsultationsDTO consulta);
        Task DeleteAsync(int id, int idUsuario);
        /// <summary>Apaga as consultas de TODOS os usuários; devolve quantas foram apagadas.</summary>
        Task<int> DeleteAllAsync();
        Task<decimal> GetConsultationValue(int id, int idUsuario);
        /// <summary>Data, valor final e custo das consultas do usuário no período (nulo = sem limite).</summary>
        Task<IEnumerable<ConsultationFinancialDataDTO>> GetConsultationsByPeriod(int idUsuario, DateOnly? inicio, DateOnly? fim);
        /// <summary>Consultas do dia (de todos os usuários) que ainda não receberam o lembrete de WhatsApp.</summary>
        Task<IEnumerable<ConsultaLembreteDTO>> GetConsultationsForReminder(DateOnly dia);
        Task MarkReminderSent(int idConsulta);
        /// <summary>Grava (como SHA2) o token do link de confirmação enviado no lembrete.</summary>
        Task SetConfirmationToken(int idConsulta, string token);
        /// <summary>Confirma a consulta do token (sem login); lança 404 se o link for inválido ou a consulta já passou.</summary>
        Task<ConfirmacaoConsultaDTO> ConfirmConsultation(string token);
    }
}
