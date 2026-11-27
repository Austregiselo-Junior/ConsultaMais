namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Response
{
    /// <summary>
    /// Parte da resposta de https://viacep.com.br/ws/{cep}/json/ que a API usa.
    /// Os outros campos do JSON (localidade, uf, ibge...) são ignorados na desserialização.
    /// Uso interno do ViaCepService: o front recebe o EnderecoResponseDTO.
    /// </summary>
    public class ViaCepResponseDTO
    {
        public string? Logradouro { get; set; }
        public string? Bairro { get; set; }

        /// <summary>
        /// Só vem quando o CEP não existe ("erro": "true"; versões antigas mandavam o booleano true).
        /// Fica como object para aceitar os dois formatos: não nulo = CEP não encontrado.
        /// </summary>
        public object? Erro { get; set; }
    }
}
