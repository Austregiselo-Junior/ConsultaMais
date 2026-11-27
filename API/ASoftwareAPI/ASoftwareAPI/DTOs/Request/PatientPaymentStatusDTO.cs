using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// true = paciente "Adimplente"; false = paciente "Inadimplente".
    /// Nullable + Required para que a ausência do campo gere 400 em vez de virar false.
    /// </summary>
    public class PatientPaymentStatusDTO
    {
        [Required]
        public bool? Adimplente { get; set; }
    }
}
