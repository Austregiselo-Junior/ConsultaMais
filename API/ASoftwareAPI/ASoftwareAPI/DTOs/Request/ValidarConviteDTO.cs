using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Token do link de convite. Vai no corpo de um POST (e não na URL da API) para não ficar gravado em logs de acesso.
    /// </summary>
    public class ValidarConviteDTO
    {
        [Required, ValidarSqlInjection]
        public string Convite { get; set; } = string.Empty;
    }
}
