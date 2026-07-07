using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories;

public interface ITargetMetornetStatisticsRepository
{
    Task EnsureTableExistsAsync(CancellationToken ct = default);
    Task InsertAsync(MetornetStatistics record, CancellationToken ct = default);
    Task<int?> GetMaxRecNoAsync(CancellationToken ct = default);
}
