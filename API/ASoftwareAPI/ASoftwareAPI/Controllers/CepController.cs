using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    /// <summary>
    /// Consulta de endereço pelo CEP. O front chama esta rota e a API consulta o ViaCEP,
    /// devolvendo só o logradouro e o bairro.
    /// </summary>
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class CepController : ControllerBase
    {
        private readonly IViaCepService _viaCepService;

        public CepController(IViaCepService viaCepService)
        {
            _viaCepService = viaCepService;
        }

        [HttpGet("{cep}")]
        public async Task<ActionResult<EnderecoResponseDTO>> GetAddress(string cep, CancellationToken cancellationToken)
        {
            // Aceita "01001-000" ou "01001000": fica só com os dígitos
            var digitos = new string(cep.Where(char.IsDigit).ToArray());
            if (digitos.Length != 8)
                return BadRequest(new { message = "CEP deve ter 8 dígitos." });

            try
            {
                var endereco = await _viaCepService.BuscarAsync(digitos, cancellationToken);
                if (endereco is null)
                    return NotFound(new { message = "CEP não encontrado." });

                return Ok(endereco);
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                // ViaCEP fora do ar, sem internet ou timeout (TaskCanceledException do HttpClient)
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "Serviço de CEP indisponível. Tente novamente." });
            }
        }
    }
}
