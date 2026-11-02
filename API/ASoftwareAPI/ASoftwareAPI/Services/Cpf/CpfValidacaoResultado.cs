namespace ASoftwareVersaoFisioterapiaAPI.Services.Cpf
{
    /// <summary>
    /// Resultado da validação: quando válido, Cpf contém apenas os 11 dígitos; caso contrário, Mensagem explica o erro.
    /// </summary>
    public record CpfValidacaoResultado(bool Valido, string Cpf, string? Mensagem) //TDOD: Validar se realmente é necessário aénas uma classe para isso
    {
        public static CpfValidacaoResultado Sucesso(string cpf) => new(true, cpf, null);

        public static CpfValidacaoResultado Falha(string mensagem) => new(false, string.Empty, mensagem);
    }
}
