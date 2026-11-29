using ConsultaMaisAPI.Services.Cpf;
using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.BaseDTOs
{
    /// <summary>
    /// Base dos requests que recebem o CPF do usuário (login, cadastro, recuperação e troca de senha).
    /// O CPF é obrigatório, validado e salvo sem máscara.
    /// </summary>
    public abstract class CpfRequestBaseDTO
    {
        private string _cpf = string.Empty;

        [Required, StringLength(11), Cpf, ValidarSqlInjection]
        public string Cpf { get => _cpf; set => _cpf = CpfAttribute.RemoverMascara(value); }
    }
}
