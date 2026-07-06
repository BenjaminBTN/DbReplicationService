using System;
using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.DataAccess.PostgreSQL.Data;
using DbReplicationService.Domain.Entities;
using DbReplicationService.Domain.Repositories;
using Npgsql;

namespace DbReplicationService.DataAccess.PostgreSQL.Repositories
{
    public class TargetCommandRepository : ITargetCommandRepository
    {
        private readonly PostgresConnectionFactory _connectionFactory;

        public TargetCommandRepository(PostgresConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task InsertAsync(Command command, CancellationToken ct = default)
        {
            const string sql = @"
                INSERT INTO commands (
                    cmd_id, cmd_type, date, source, target, metor, user_id,
                    p_1, p_2, p_3, p_4, s_1, s_2, b_1, isDone, isExecuting
                ) VALUES (
                    @cmd_id, @cmd_type, @date, @source, @target, @metor, @user_id,
                    @p_1, @p_2, @p_3, @p_4, @s_1, @s_2, @b_1, @isDone, @isExecuting
                )";

            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, connection);

            cmd.Parameters.AddWithValue("@cmd_id", command.CmdId);
            cmd.Parameters.AddWithValue("@cmd_type", (object?)command.CmdType ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@date", (object?)command.Date ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@source", (object?)command.Source ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@target", (object?)command.Target ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@metor", (object?)command.Metor ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@user_id", (object?)command.UserId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p_1", (object?)command.P1 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p_2", (object?)command.P2 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p_3", (object?)command.P3 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@p_4", (object?)command.P4 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@s_1", (object?)command.S1 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@s_2", (object?)command.S2 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@b_1", (object?)command.B1 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@isDone", (object?)command.IsDone ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@isExecuting", (object?)command.IsExecuting ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}
