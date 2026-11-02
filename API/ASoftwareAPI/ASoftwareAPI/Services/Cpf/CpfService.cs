namespace ASoftwareVersaoFisioterapiaAPI.Services.Cpf
{
    public class CpfService : ICpfService
    {
        private const int QuantidadeDigitos = 11;

        public CpfValidacaoResultado Validate(string? cpf)
        {
            if (string.IsNullOrWhiteSpace(cpf))
                return CpfValidacaoResultado.Falha("O CPF é obrigatório.");

            var cpfSemMascara = cpf.Trim().Replace(".", string.Empty).Replace("-", string.Empty);

            if (cpfSemMascara.Length != QuantidadeDigitos || !cpfSemMascara.All(char.IsAsciiDigit))
                return CpfValidacaoResultado.Falha("O CPF deve conter 11 dígitos.");

            return CpfValidacaoResultado.Sucesso(cpfSemMascara);
        }
    }
}
