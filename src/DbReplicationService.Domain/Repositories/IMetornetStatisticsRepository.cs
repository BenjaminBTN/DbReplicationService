using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories
{
    public interface IMetornetStatisticsRepository
    {
        Task<IReadOnlyList<MetornetStatistics>> GetAllAsync(CancellationToken ct = default);
        Task<IReadOnlyList<MetornetStatistics>> GetNewSinceRecNoAsync(int lastRecNo, CancellationToken ct = default);
    }
}
