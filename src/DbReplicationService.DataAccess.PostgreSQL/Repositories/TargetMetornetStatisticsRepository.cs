using System;
using System.Threading;
using System.Threading.Tasks;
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

    public async Task EnsureTableExistsAsync(CancellationToken ct = default)
    {
        const string checkSql = @"
            SELECT EXISTS (
                SELECT FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name = 'Metornet_Statistics'
            )";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var checkCmd = new NpgsqlCommand(checkSql, connection);

        var exists = (bool)(await checkCmd.ExecuteScalarAsync(ct) ?? false);
        if (exists)
            return;

        const string createSql = @"
            CREATE TABLE Metornet_Statistics (
                REC_NO integer PRIMARY KEY,
                NAME character varying(50),
                ADDRESS integer,
                PAX integer,
                ALARMS integer,
                TIME_OF_EVENT timestamp,
                STATUS_CODE integer,
                RND_ALARMS integer,
                METOR_ID integer
            )";

        await using var createCmd = new NpgsqlCommand(createSql, connection);
        await createCmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<int?> GetMaxRecNoAsync(CancellationToken ct = default)
    {
        const string sql = "SELECT MAX(REC_NO) FROM Metornet_Statistics";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var cmd = new NpgsqlCommand(sql, connection);

        var result = await cmd.ExecuteScalarAsync(ct);
        return result == DBNull.Value ? null : (int?)result;
    }

    public async Task<IUnitOfWork> CreateUnitOfWorkAsync(CancellationToken ct = default)
    {
        var connection = await _connectionFactory.CreateConnectionAsync();
        var transaction = await connection.BeginTransactionAsync(ct);
        return new UnitOfWork(connection, transaction);
    }

    public async Task<int> InsertAsync(MetornetStatistics record, IUnitOfWork uow, CancellationToken ct = default)
    {
        const string sql = @"
                INSERT INTO Metornet_Statistics (
                    REC_NO, NAME, ADDRESS, PAX, ALARMS, TIME_OF_EVENT,
                    STATUS_CODE, RND_ALARMS, METOR_ID
                ) VALUES (
                    @REC_NO, @NAME, @ADDRESS, @PAX, @ALARMS, @TIME_OF_EVENT,
                    @STATUS_CODE, @RND_ALARMS, @METOR_ID
                )
                ON CONFLICT (REC_NO) DO NOTHING";

        var pgUow = (UnitOfWork)uow;
        await using var cmd = new NpgsqlCommand(sql, pgUow.Connection, pgUow.Transaction);

        cmd.Parameters.AddWithValue("@REC_NO", record.RecNo);
        cmd.Parameters.AddWithValue("@NAME", (object?)record.Name ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ADDRESS", (object?)record.Address ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@PAX", (object?)record.Pax ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ALARMS", (object?)record.Alarms ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TIME_OF_EVENT", (object?)record.TimeOfEvent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@STATUS_CODE", (object?)record.StatusCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@RND_ALARMS", (object?)record.RndAlarms ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@METOR_ID", (object?)record.MetorId ?? DBNull.Value);

        return await cmd.ExecuteNonQueryAsync(ct);
    }
}
