using DbReplicationService.DataAccess.PostgreSQL.Data;
using DbReplicationService.Domain.Entities;
using DbReplicationService.Domain.Repositories;
using Npgsql;

namespace DbReplicationService.DataAccess.PostgreSQL.Repositories;

public class TargetMetornetStatisticsRepository : ITargetMetornetStatisticsRepository
{
    private readonly PostgresConnectionFactory _connectionFactory;

    public TargetMetornetStatisticsRepository(PostgresConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int?> GetMaxRecNoAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT MAX(REC_NO) FROM Metornet_Statistics";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);

        var result = await cmd.ExecuteScalarAsync(ct);
        return result == DBNull.Value ? null : (int?)result;
    }

    public async Task InsertAsync(MetornetStatistics record, CancellationToken ct = default)
    {
        const string sql = @"
                INSERT INTO Metornet_Statistics (
                    REC_NO, NAME, ADDRESS, PAX, ALARMS, TIME_OF_EVENT,
                    STATUS_CODE, RND_ALARMS, METOR_ID
                ) VALUES (
                    @REC_NO, @NAME, @ADDRESS, @PAX, @ALARMS, @TIME_OF_EVENT,
                    @STATUS_CODE, @RND_ALARMS, @METOR_ID
                )";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);

        cmd.Parameters.AddWithValue("@REC_NO", record.RecNo);
        cmd.Parameters.AddWithValue("@NAME", (object?)record.Name ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ADDRESS", (object?)record.Address ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PAX", (object?)record.Pax ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ALARMS", (object?)record.Alarms ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TIME_OF_EVENT", (object?)record.TimeOfEvent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@STATUS_CODE", (object?)record.StatusCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@RND_ALARMS", (object?)record.RndAlarms ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@METOR_ID", (object?)record.MetorId ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}
