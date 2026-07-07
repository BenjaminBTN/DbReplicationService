using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace DbReplicationService.DataAccess.MSSQL.Data
{
    public class MssqlConnectionFactory
    {
        private readonly string _connectionString;

        public MssqlConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<SqlConnection> CreateConnectionAsync()
        {
            var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }
    }
}
