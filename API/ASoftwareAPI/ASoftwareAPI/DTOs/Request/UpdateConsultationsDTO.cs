using ASoftwareVersaoFisioterapiaAPI.DTOs.BaseDTOs;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class UpdateConsultationsDTO : ConsultaValoresBaseDTO
    {
        public DateTime DataConsulta { get; set; }
        public int DuracaoMinutos { get; set; }
    }
}
