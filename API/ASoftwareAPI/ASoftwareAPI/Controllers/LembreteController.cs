using ASoftwareVersaoFisioterapiaAPI.Services.Lembrete;
using ASoftwareVersaoFisioterapiaAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASoftwareVersaoFisioterapiaAPI.Controllers
{
    [Route("[controller]")]
    [ApiController]
    [Authorize]
    public class LembreteController : ControllerBase
    {
        private readonly LembreteConsultaWorker _worker;

        public LembreteController(LembreteConsultaWorker worker)
        {
            _worker = worker;
        }

        /// <summary>
        /// Envia agora os lembretes das consultas de amanhã, sem esperar a HoraEnvio (para testar o fluxo).
        /// Quem já recebeu o lembrete não recebe de novo.
        /// O envio vale para a clínica toda, mas a resposta mostra só as consultas do usuário logado
        /// (um profissional não vê os pacientes de outro).
        /// </summary>
        [HttpPost("executar-agora")]
        public async Task<ActionResult> PostExecutarAgora(CancellationToken cancellationToken)
        {
            var resultado = await _worker.ExecutarAsync(ignorarHorario: true, cancellationToken);
            var idUsuario = User.IdUsuario();

            var consultas = resultado.Itens
                .Where(item => item.IdUsuario == idUsuario)
                .Select(item => new
                {
                    paciente = item.Paciente,
                    dataConsulta = item.DataConsulta.ToString("dd/MM/yyyy 'às' HH:mm"),
                    situacao = item.Situacao switch
                    {
                        SituacaoLembrete.Enviado => "Enviado agora",
                        SituacaoLembrete.JaAvisado => "Já avisado anteriormente",
                        _ => "Falhou (será tentado de novo no próximo ciclo)"
                    }
                })
                .ToList();

            var enviados = consultas.Count(c => c.situacao == "Enviado agora");
            var jaAvisados = consultas.Count(c => c.situacao == "Já avisado anteriormente");
            var falhas = consultas.Count - enviados - jaAvisados;

            var mensagem = (consultas.Count, falhas, enviados) switch
            {
                (0, _, _) => "Você não tem consultas amanhã.",
                (_, > 0, _) => "Alguns lembretes falharam; veja o log da API.",
                (_, _, 0) => "Todos os pacientes de amanhã já tinham sido avisados.",
                _ => "Lembretes enviados."
            };

            return Ok(new { enviados, jaAvisados, falhas, mensagem, consultas });
        }
    }
}
