using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.Services.Cpf
{
    /// <summary>
    /// Valida o CPF recebido nos DTOs de request: depois de remover a máscara ("." e "-"),
    /// exige exatamente 11 dígitos. Roda automaticamente antes do controller (resposta 400).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class CpfAttribute : ValidationAttribute
    {
        public CpfAttribute() : base("CPF inválido") { }

        public override bool IsValid(object? value)
        {
            if (value is not string cpf)
                return false;

            var cpfSemMascara = RemoverMascara(cpf);
            return cpfSemMascara.Length == 11 && cpfSemMascara.All(char.IsAsciiDigit);
        }

        /// <summary>
        /// Deixa o CPF só com os dígitos (ex.: "123.456.789-00" vira "12345678900"),
        /// para que o mesmo CPF seja sempre salvo e buscado no banco no mesmo formato.
        /// </summary>
        public static string RemoverMascara(string? cpf) =>
            (cpf ?? string.Empty).Trim().Replace(".", string.Empty).Replace("-", string.Empty);
    }
}
