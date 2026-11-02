using Microsoft.AspNetCore.Diagnostics;
using MySqlConnector;

namespace ASoftwareVersaoFisioterapiaAPI.HandlerExceptions
{
    /// <summary>
    /// Classe que trata exceções do MySQL e converte em respostas HTTP apropriadas.
    /// </summary>
    public class MySqlExceptionHandler : IExceptionHandler
    {
        private const int SignalException = 1644;
        private const int DuplicateEntry = 1062;
        private const int ForeignKeyViolation = 1452;
        private const int CheckViolation = 3819;

        private readonly ILogger<MySqlExceptionHandler> _logger;

        public MySqlExceptionHandler(ILogger<MySqlExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (exception is not MySqlException ex)
                return false;

            var (status, message) = ex.Number switch
            {
                SignalException => (StatusFromSignal(ex.Message), ex.Message),
                DuplicateEntry => (StatusCodes.Status409Conflict, "CPF ou e-mail já cadastrado"),
                ForeignKeyViolation => (StatusCodes.Status400BadRequest, "Usuário ou paciente informado não existe"),
                CheckViolation => (StatusCodes.Status400BadRequest, "Valor inválido para um dos campos"),
                _ => (StatusCodes.Status500InternalServerError, "Erro ao acessar o banco de dados")
            };

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(ex, "Erro MySQL {Number}", ex.Number);

            httpContext.Response.StatusCode = status;
            await httpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
            return true;
        }

        private static int StatusFromSignal(string message)
        {
            if (message.Contains("nao encontrad", StringComparison.OrdinalIgnoreCase))
                return StatusCodes.Status404NotFound;

            if (message.StartsWith("CPF ou senha", StringComparison.OrdinalIgnoreCase))
                return StatusCodes.Status401Unauthorized;

            return StatusCodes.Status400BadRequest;
        }
    }
}
