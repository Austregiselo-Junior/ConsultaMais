namespace ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection
{
    /// <summary>
    /// Marca uma propriedade que não deve passar pela validação de SQL Injection (ex.: senhas,
    /// que podem conter qualquer caractere e são enviadas ao banco apenas como parâmetro).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class IgnorarSqlInjectionAttribute : Attribute
    {
    }
}
