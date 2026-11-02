namespace ASoftwareVersaoFisioterapiaAPI.Services.Cpf
{
    /// <summary>
    /// Valida o CPF recebido do front: remove a máscara ("." e "-") e exige exatamente 11 dígitos.
    /// </summary>
    public interface ICpfService
    {
        CpfValidacaoResultado Validate(string? cpf);
    }
}
