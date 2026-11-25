namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class CreateConsultationsDTO : UpdateConsultationsDTO
    {
        public int FkIdPaciente { get; set; }
    }
}
