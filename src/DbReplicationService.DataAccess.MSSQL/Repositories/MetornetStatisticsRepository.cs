using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.DataAccess.MSSQL.Data;
using DbReplicationService.Domain.Entities;
using DbReplicationService.Domain.Repositories;
using Microsoft.Data.SqlClient;

namespace DbReplicationService.DataAccess.MSSQL.Repositories
{
    public class MetornetStatisticsRepository : IMetornetStatisticsRepository
    {
        private readonly MssqlConnectionFactory _connectionFactory;

        public MetornetStatisticsRepository(MssqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IReadOnlyList<MetornetStatistics>> GetAllAsync(CancellationToken ct = default)
        {
            const string sql = @"
                SELECT REC_NO, NAME, ADDRESS, PAX, ALARMS, TIME_OF_EVENT,
                       STATUS_CODE, RND_ALARMS, METOR_ID
                FROM Metornet_Statistics
                ORDER BY REC_NO";

            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var command = new SqlCommand(sql, connection);

            await using var reader = await command.ExecuteReaderAsync(ct);
            return await ReadRecordsAsync(reader, ct);
        }

        public async Task<IReadOnlyList<MetornetStatistics>> GetNewSinceRecNoAsync(int lastRecNo, CancellationToken ct = default)
        {
            const string sql = @"
                SELECT REC_NO, NAME, ADDRESS, PAX, ALARMS, TIME_OF_EVENT,
                       STATUS_CODE, RND_ALARMS, METOR_ID
                FROM Metornet_Statistics
                WHERE REC_NO > @LastRecNo
                ORDER BY REC_NO";

            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@LastRecNo", lastRecNo);

            await using var reader = await command.ExecuteReaderAsync(ct);
            return await ReadRecordsAsync(reader, ct);
        }

        private static async Task<IReadOnlyList<MetornetStatistics>> ReadRecordsAsync(SqlDataReader reader, CancellationToken ct)
        {
            var result = new List<MetornetStatistics>();

            while (await reader.ReadAsync(ct))
            {
                result.Add(new MetornetStatistics(
                    (int)reader["REC_NO"],
                    reader["NAME"] as string,
                    reader["ADDRESS"] as int?,
                    reader["PAX"] as int?,
                    reader["ALARMS"] as int?,
                    reader["TIME_OF_EVENT"] as DateTime?,
                    reader["STATUS_CODE"] as int?,
                    reader["RND_ALARMS"] as int?,
                    reader["METOR_ID"] as int?
                ));
            }

            return result;
        }
    }
}
