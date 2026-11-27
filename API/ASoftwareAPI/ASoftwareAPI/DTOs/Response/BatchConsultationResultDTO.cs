namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>Resultado de um item do cadastro em lote (POST /Consulta/Lote).</summary>
    public class BatchConsultationResultDTO
    {
        /// <summary>Posição do item na lista enviada (começa em 0).</summary>
        public int Indice { get; set; }
        public bool Sucesso { get; set; }
        public int? IdPaciente { get; set; }
        public int? IdConsulta { get; set; }
        public string Mensagem { get; set; } = string.Empty;
    }
}
