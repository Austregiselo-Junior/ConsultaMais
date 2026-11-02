using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Reflection;

namespace ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection
{
    /// <summary>
    /// Filtro global: em todo POST e PUT, verifica os textos recebidos com o ISqlInjectionService
    /// e responde 400 antes de chegar ao controller caso encontre um padrão suspeito.
    /// </summary>
    public class SqlInjectionFilter : IActionFilter
    {
        private readonly ISqlInjectionService _sqlInjectionService;

        public SqlInjectionFilter(ISqlInjectionService sqlInjectionService)
        {
            _sqlInjectionService = sqlInjectionService;
        }

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var metodo = context.HttpContext.Request.Method;
            if (!HttpMethods.IsPost(metodo) && !HttpMethods.IsPut(metodo))
                return;

            foreach (var (nome, valor) in context.ActionArguments)
            {
                var campoInvalido = FindInvalidField(nome, valor);
                if (campoInvalido is not null)
                {
                    context.Result = new BadRequestObjectResult(new
                    {
                        message = $"O campo '{campoInvalido}' contém conteúdo não permitido."
                    });
                    return;
                }
            }
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }

        private string? FindInvalidField(string nome, object? valor)
        {
            if (valor is string texto)
                return _sqlInjectionService.ContemSqlInjection(texto) ? nome : null;

            if (valor is null || valor.GetType().IsValueType)
                return null;

            // DTOs de request: verifica cada propriedade string, exceto as marcadas com [IgnorarSqlInjection]
            var propriedades = valor.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string) && p.GetCustomAttribute<IgnorarSqlInjectionAttribute>() is null);

            foreach (var propriedade in propriedades) // DOTO: Validar se esse for é necessário.
            {
                if (_sqlInjectionService.ContemSqlInjection((string?)propriedade.GetValue(valor)))
                    return propriedade.Name;
            }

            return null;
        }
    }
}
