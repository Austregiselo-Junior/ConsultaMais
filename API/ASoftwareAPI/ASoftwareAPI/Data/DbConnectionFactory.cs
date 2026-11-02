using MySqlConnector;
using System.Data.Common;

namespace ASoftwareVersaoFisioterapiaAPI.Data
{
    public class DbConnectionFactory : IDbConnectionFactory
    {
        private readonly string _connectionString;

        public DbConnectionFactory(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");
        }

        public DbConnection CreateConnection() => new MySqlConnection(_connectionString);
    }
}
