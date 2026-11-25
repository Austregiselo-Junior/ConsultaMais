using ASoftwareVersaoFisioterapiaAPI.Services.Cpf;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    public class GetUserByIdDTO
    {
        private string _cpf = string.Empty;
        [Cpf]
        public string Cpf { get => _cpf; set => _cpf = CpfAttribute.RemoverMascara(value); }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
