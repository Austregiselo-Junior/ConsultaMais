using ConsultaMaisAPI.Services.Token;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ConsultaMaisAPI.Hubs
{
    /// <summary>
    /// Canal em tempo real (SignalR) entre a API e a tela de consultas do profissional.
    /// Cada conexão entra no grupo do próprio usuário, então um profissional só recebe avisos das suas consultas.
    /// Eventos enviados pela API:
    ///   "ConsultaConfirmada" { idConsulta } → o paciente confirmou pelo link do lembrete.
    /// </summary>
    [Authorize]
    public class ConsultaHub : Hub
    {
        public const string Rota = "/hubs/consulta";
        public const string EventoConsultaConfirmada = "ConsultaConfirmada";

        public static string GrupoDoUsuario(int idUsuario) => $"usuario-{idUsuario}";

        public override async Task OnConnectedAsync()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, GrupoDoUsuario(Context.User!.IdUsuario()));
            await base.OnConnectedAsync();
        }
    }
}
