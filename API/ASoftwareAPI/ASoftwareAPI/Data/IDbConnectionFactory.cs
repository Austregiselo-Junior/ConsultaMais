using System.Data.Common;

namespace ASoftwareVersaoFisioterapiaAPI.Data
{
    public interface IDbConnectionFactory
    {
        DbConnection CreateConnection();
    }
}
