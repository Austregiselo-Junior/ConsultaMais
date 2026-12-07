using ConsultaMaisAPI.DTOs.Request;
using ConsultaMaisAPI.DTOs.Response;
using ConsultaMaisAPI.Hubs;
using ConsultaMaisAPI.Repositories.Interfaces;
using ConsultaMaisAPI.Services.Interfaces;
using ConsultaMaisAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using MySqlConnector;

namespace ConsultaMaisAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class ConsultaController : ControllerBase
    {
        private readonly IConsultaRepository _consultaRepository;
        private readonly IFinancialAnalysis _financialAnalysis;
        private readonly IHubContext<ConsultaHub> _consultaHub;
        private int IdUsuario => User.IdUsuario();

        public ConsultaController(IConsultaRepository consultaRepository, IFinancialAnalysis financialAnalysis,
            IHubContext<ConsultaHub> consultaHub)
        {
            _consultaRepository = consultaRepository;
            _financialAnalysis = financialAnalysis;
            _consultaHub = consultaHub;
        }

        /// <summary>
        /// Confirmação pelo paciente (sem login): a página pública /confirmar?token=... envia o token do link
        /// recebido no lembrete de WhatsApp. Marca a consulta como 'confirmado' e avisa em tempo real (SignalR)
        /// a tela do profissional dono da consulta. Link inválido, trocado ou de consulta já passada → 404.
        /// </summary>
        [HttpPost("confirmar")]
        [AllowAnonymous]
        [EnableRateLimiting("convite")]
        public async Task<ActionResult> PostConfirmar(ConfirmarConsultaDTO request)
        {
            var confirmacao = await _consultaRepository.ConfirmConsultation(request.Token);

            if (!confirmacao.JaConfirmada)
            {
                await _consultaHub.Clients.Group(ConsultaHub.GrupoDoUsuario(confirmacao.IdUsuario))
                    .SendAsync(ConsultaHub.EventoConsultaConfirmada, new { idConsulta = confirmacao.IdConsulta });
            }

            // Para a página pública vão só os dados que o próprio paciente já recebeu na mensagem
            return Ok(new
            {
                paciente = confirmacao.Paciente,
                dataConsulta = confirmacao.DataConsulta,
                nomeProfissional = confirmacao.NomeProfissional,
                jaConfirmada = confirmacao.JaConfirmada
            });
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<GetAllConsultationTableDetailsDTO>>> GetDataTableDetails()
        {
            return Ok(await _consultaRepository.GetAllConsultationDetail(IdUsuario));
        }

        [HttpGet("GetTableData")]
        public async Task<ActionResult<IEnumerable<GetAllConsultationsTableDTO>>> GetDataTable()
        {
            return Ok(await _consultaRepository.GetAllConsultationsTable(IdUsuario));
        }

        [HttpGet("{id:int}/Valor")]
        public async Task<ActionResult> GetConsultationValue(int id)
        {
            return Ok(new { valorFinalConsulta = await _consultaRepository.GetConsultationValue(id, IdUsuario) });
        }

        [HttpPost]
        public async Task<ActionResult> PostDataConsultation(CreateConsultationsDTO request)
        {
            var (idPaciente, idConsulta) = await _consultaRepository.InsertConsultation(request, IdUsuario);
            return StatusCode(StatusCodes.Status201Created,
                new { idPaciente, idConsulta, message = "Consulta agendada com sucesso." });
        }

        /// <summary>
        /// Cadastro em lote: cada item cria uma consulta (mesma procedure do POST /Consulta); o paciente é
        /// reaproveitado se o CPF já for paciente do usuário, então o lote pode ter várias consultas do mesmo paciente.
        /// O CPF é único no sistema: o item com CPF de paciente de outro profissional é recusado.
        /// Cada item roda na própria transação: um item recusado (conflito de horário...)
        /// não desfaz os outros. A resposta informa o resultado de cada posição da lista.
        /// </summary>
        [HttpPost("Lote")]
        public async Task<ActionResult<List<BatchConsultationResultDTO>>> PostBatchConsultations(List<CreateConsultationsDTO> request)
        {
            const int LimiteLote = 100;
            if (request.Count == 0)
                return BadRequest(new { message = "Envie ao menos uma consulta." });
            if (request.Count > LimiteLote)
                return BadRequest(new { message = $"O lote aceita no máximo {LimiteLote} consultas." });

            var resultados = new List<BatchConsultationResultDTO>();
            for (int i = 0; i < request.Count; i++)
            {
                try
                {
                    var (idPaciente, idConsulta) = await _consultaRepository.InsertConsultation(request[i], IdUsuario);
                    resultados.Add(new BatchConsultationResultDTO
                    {
                        Indice = i, Sucesso = true, IdPaciente = idPaciente, IdConsulta = idConsulta,
                        Mensagem = "Consulta agendada com sucesso."
                    });
                }
                catch (MySqlException ex)
                {
                    resultados.Add(new BatchConsultationResultDTO { Indice = i, Sucesso = false, Mensagem = MensagemErroLote(ex) });
                }
            }

            // 201 se tudo foi criado; 207 (Multi-Status) se algum item falhou
            var status = resultados.All(r => r.Sucesso) ? StatusCodes.Status201Created : StatusCodes.Status207MultiStatus;
            return StatusCode(status, resultados);
        }

        /// <summary>Mesmas mensagens do MySqlExceptionHandler, para o erro de um item do lote.</summary>
        private static string MensagemErroLote(MySqlException ex) => ex.Number switch
        {
            1644 or 50400 or 50404 or 50409 => ex.Message, // SIGNALs das procedures
            1062 => "CPF ou e-mail já cadastrado",
            1452 => "Usuário ou paciente informado não existe",
            3819 => "Valor inválido para um dos campos",
            _ => "Erro ao acessar o banco de dados"
        };

        [HttpPost("FinancialAnalysis")]
        public async Task<ActionResult<List<FinancialAnalysisResponseDTO>>> GetFinancialAnalysis(FinancialAnalysisDTO request)
        {
            var consultas = await _consultaRepository.GetConsultationsByPeriod(IdUsuario, request.Inicio, request.Fim);
            return Ok(_financialAnalysis.ChartData(consultas));
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult> PutDataConsulation(int id, UpdateConsultationsDTO request)
        {
            await _consultaRepository.UpdateAsync(id, IdUsuario, request);
            return Ok(new { message = "Paciente e consulta atualizados com sucesso." });
        }

        [HttpDelete("{id:int}")]
        public async Task<ActionResult> DeleteDataConsulation(int id)
        {
            await _consultaRepository.DeleteAsync(id, IdUsuario);
            return Ok(new { message = "Consulta excluída com sucesso." });
        }
    }
}
