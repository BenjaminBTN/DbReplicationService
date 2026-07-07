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
    public class CommandRepository : ICommandRepository
    {
        private readonly MssqlConnectionFactory _connectionFactory;

        public CommandRepository(MssqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<IReadOnlyList<Command>> GetAllAsync(CancellationToken ct = default)
        {
            const string sql = @"
                SELECT cmd_id, cmd_type, date, source, target, metor, user_id,
                       p_1, p_2, p_3, p_4, s_1, s_2, b_1, isDone, isExecuting
                FROM commands
                ORDER BY cmd_id";

            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var command = new SqlCommand(sql, connection);

            await using var reader = await command.ExecuteReaderAsync(ct);
            return await ReadCommandsAsync(reader, ct);
        }

        public async Task<IReadOnlyList<Command>> GetNewSinceIdAsync(int lastId, CancellationToken ct = default)
        {
            const string sql = @"
                SELECT cmd_id, cmd_type, date, source, target, metor, user_id,
                       p_1, p_2, p_3, p_4, s_1, s_2, b_1, isDone, isExecuting
                FROM commands
                WHERE cmd_id > @LastId
                ORDER BY cmd_id";

            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@LastId", lastId);

            await using var reader = await command.ExecuteReaderAsync(ct);
            return await ReadCommandsAsync(reader, ct);
        }

        private static async Task<IReadOnlyList<Command>> ReadCommandsAsync(SqlDataReader reader, CancellationToken ct)
        {
            var result = new List<Command>();

            while (await reader.ReadAsync(ct))
            {
                result.Add(new Command
                {
                    CmdId = (int)reader["cmd_id"],
                    CmdType = reader["cmd_type"] as short?,
                    Date = reader["date"] as DateTime?,
                    Source = reader["source"] as short?,
                    Target = reader["target"] as short?,
                    Metor = reader["metor"] as short?,
                    UserId = reader["user_id"] as short?,
                    P1 = reader["p_1"] as short?,
                    P2 = reader["p_2"] as int?,
                    P3 = reader["p_3"] as short?,
                    P4 = reader["p_4"] as short?,
                    S1 = reader["s_1"] as string,
                    S2 = reader["s_2"] as string,
                    B1 = reader["b_1"] as bool?,
                    IsDone = reader["isDone"] as bool?,
                    IsExecuting = reader["isExecuting"] as bool?
                });
            }

            return result;
        }
    }
}
