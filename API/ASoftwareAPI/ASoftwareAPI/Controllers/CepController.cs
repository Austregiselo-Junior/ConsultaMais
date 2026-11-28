using ASoftwareVersaoFisioterapiaAPI.DTOs.Response;
using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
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
            string digitos;
            (bool flowControl, ActionResult<EnderecoResponseDTO> value) = CepValidation(cep, out digitos);

            if (!flowControl)
            {
                return value;
            }

            try
            {
                var endereco = await _viaCepService.BuscarAsync(digitos, cancellationToken);
                if (endereco is null)
                    return NotFound(new { message = "CEP não encontrado." });

                return Ok(endereco);
            }
            catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status502BadGateway,
                    new { message = "Serviço de CEP indisponível. Tente novamente." });
            }
        }

        private (bool flowControl, ActionResult<EnderecoResponseDTO> value) CepValidation(string cep, out string digitos)
        {
            digitos = new string(cep.Where(char.IsDigit).ToArray());
            if (digitos.Length != 8)
                return (flowControl: false, value: BadRequest(new { message = "CEP deve ter 8 dígitos." }));
            return (flowControl: true, value: null);
        }
    }
}
