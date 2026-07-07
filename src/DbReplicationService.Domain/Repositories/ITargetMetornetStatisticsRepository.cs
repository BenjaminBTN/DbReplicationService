using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories
{
    public interface ITargetMetornetStatisticsRepository
    {
        Task InsertAsync(MetornetStatistics record, CancellationToken ct = default);
    }
}
