namespace ConsultaMaisAPI.DTOs.Response
{
    /// <summary>Resultado da procedure ConfirmConsultation (confirmação pelo link do lembrete).</summary>
    public class ConfirmacaoConsultaDTO
    {
        public int IdConsulta { get; set; }
        /// <summary>Profissional dono da consulta: recebe o aviso em tempo real (SignalR). Não vai para a página pública.</summary>
        public int IdUsuario { get; set; }
        /// <summary>Só o primeiro nome do paciente.</summary>
        public string Paciente { get; set; } = string.Empty;
        public DateTime DataConsulta { get; set; }
        public string NomeProfissional { get; set; } = string.Empty;
        /// <summary>true = o link já tinha sido usado antes (nada mudou agora).</summary>
        public bool JaConfirmada { get; set; }
    }
}
