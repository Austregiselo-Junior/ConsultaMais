using ASoftwareVersaoFisioterapiaAPI.Services.Interfaces;
using System.Text.RegularExpressions;

namespace ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection
{
    /// <summary>
    /// Detecta padrões típicos de SQL Injection em textos recebidos do front.
    /// Apóstrofo sozinho é permitido (ex.: nomes como "D'Ávila"); só combinações com comandos SQL são bloqueadas.
    /// </summary>
    public class SqlInjectionService : ISqlInjectionService
    {
        private static readonly Regex Padroes = new(
            string.Join("|",
                @"'\s*(or|and)\b",
                @"\b(or|and)\s+\d+\s*=\s*\d+",
                @"--",
                @"/\*|\*/",
                @";\s*(select|insert|update|delete|drop|alter|create|truncate|call|exec)\b",
                @"\bunion\s+(all\s+)?select\b",
                @"\bselect\b.+\bfrom\b",
                @"\b(insert\s+into|delete\s+from)\b",
                @"\bupdate\b.+\bset\b",
                @"\b(drop|alter|truncate|create)\s+(table|database|procedure|trigger)\b",
                @"\b(sleep|benchmark|load_file)\s*\(",
                @"\binto\s+(outfile|dumpfile)\b"),
            RegexOptions.IgnoreCase | RegexOptions.Compiled,
            TimeSpan.FromMilliseconds(100));

        public bool ContemSqlInjection(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return false;

            try
            {
                return Padroes.IsMatch(valor);
            }
            catch (RegexMatchTimeoutException)
            {
                return true;
            }
        }
    }
}
