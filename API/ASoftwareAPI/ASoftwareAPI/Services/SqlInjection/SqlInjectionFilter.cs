using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Reflection;

namespace ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection
{
    /// <summary>
    /// Filtro global: em todo POST e PUT, verifica com o ISqlInjectionService apenas as propriedades
    /// marcadas com [ValidarSqlInjection] (CPF, e-mail, senha e confirmação) e responde 400 antes de
    /// chegar ao controller caso encontre um padrão suspeito. Os demais campos não são verificados.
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
            if (valor is null || valor is string || valor.GetType().IsValueType)
                return null;

            // Listas (ex.: cadastro em lote): verifica cada item, informando a posição no campo inválido
            if (valor is System.Collections.IEnumerable itens)
            {
                var indice = 0;
                foreach (var item in itens)
                {
                    var campo = FindInvalidField(nome, item);
                    if (campo is not null)
                        return $"[{indice}].{campo}";
                    indice++;
                }
                return null;
            }

            // DTOs de request: verifica só as propriedades string marcadas com atributo [ValidarSqlInjection]
            var propriedades = valor.GetType()
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(string) && p.GetCustomAttribute<ValidarSqlInjectionAttribute>() is not null);

            foreach (var propriedade in propriedades)
            {
                if (_sqlInjectionService.ContemSqlInjection((string?)propriedade.GetValue(valor)))
                    return propriedade.Name;
            }

            return null;
        }

    }
}
