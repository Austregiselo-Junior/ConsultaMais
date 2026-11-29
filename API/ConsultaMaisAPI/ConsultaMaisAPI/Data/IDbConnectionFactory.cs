using System.Data.Common;

namespace ConsultaMaisAPI.Data
{
    public interface IDbConnectionFactory
    {
        DbConnection CreateConnection();
    }
}
