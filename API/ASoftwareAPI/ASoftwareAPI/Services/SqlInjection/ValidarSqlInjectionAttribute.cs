namespace ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection
{
    /// <summary>
    /// Marca uma propriedade de texto de um DTO de request que deve passar pela validação de SQL Injection.
    /// Apenas as propriedades marcadas são verificadas pelo SqlInjectionFilter (CPF, e-mail, senha e confirmação).
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class ValidarSqlInjectionAttribute : Attribute
    {
    }
}
