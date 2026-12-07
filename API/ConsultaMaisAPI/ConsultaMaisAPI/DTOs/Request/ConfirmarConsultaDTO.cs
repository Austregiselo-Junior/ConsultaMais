using ConsultaMaisAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ConsultaMaisAPI.DTOs.Request
{
    /// <summary>
    /// Token do link de confirmação enviado no lembrete de WhatsApp.
    /// Vai no corpo de um POST (e não na URL da API) para não ficar gravado em logs de acesso.
    /// </summary>
    public class ConfirmarConsultaDTO
    {
        [Required, StringLength(64), ValidarSqlInjection]
        public string Token { get; set; } = string.Empty;
    }
}
