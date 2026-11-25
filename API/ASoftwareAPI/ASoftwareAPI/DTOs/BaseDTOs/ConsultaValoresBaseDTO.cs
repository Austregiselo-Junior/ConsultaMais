namespace ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs
{
    /// <summary>
    /// Dados financeiros de uma consulta, comuns ao request de criação/atualização
    /// e ao response de detalhes da consulta.
    /// </summary>
    public abstract class ConsultaValoresBaseDTO
    {
        public bool Categoria { get; set; }
        public decimal ValorConsulta { get; set; }
        public decimal ValorDesconto { get; set; }
        public decimal ValorPago { get; set; }
        public byte DiaVencimento { get; set; }
    }
}
