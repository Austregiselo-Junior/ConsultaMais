using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    // O usuário dono do paciente vem do token JWT, não do corpo da requisição
    public class PacienteCreateRequest
    {
        [Required, StringLength(100)]
        public string Nome { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [Required, StringLength(15)]
        public string Cpf { get; set; } = string.Empty;
    }

    public class PacienteUpdateRequest
    {
        [Required, StringLength(100)]
        public string Nome { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Telefone { get; set; } = string.Empty;
    }
}
