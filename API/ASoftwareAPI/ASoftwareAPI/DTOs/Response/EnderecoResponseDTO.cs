namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>
    /// Retorno de GET /Cep/{cep}: só os campos do endereço que o sistema guarda.
    /// O número não vem do ViaCEP; o usuário digita no formulário.
    /// </summary>
    public class EnderecoResponseDTO
    {
        public string? Logradouro { get; set; }
        public string? Bairro { get; set; }
    }
}
