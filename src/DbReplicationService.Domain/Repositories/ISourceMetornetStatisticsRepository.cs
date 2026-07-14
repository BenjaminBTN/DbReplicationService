using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories;

public interface ISourceMetornetStatisticsRepository
{
    Task<IReadOnlyList<MetornetStatistics>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MetornetStatistics>> GetNewSinceRecNoAsync(int lastRecNo, CancellationToken ct = default);
    Task<int?> GetMaxRecNoAsync(CancellationToken ct = default);
}
