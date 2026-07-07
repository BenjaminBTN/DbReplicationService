using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories;

public interface ITargetMetornetStatisticsRepository
{
    Task EnsureTableExistsAsync(CancellationToken ct = default);
    Task<int?> GetMaxRecNoAsync(CancellationToken ct = default);
    Task<IUnitOfWork> CreateUnitOfWorkAsync(CancellationToken ct = default);
    Task<int> InsertAsync(MetornetStatistics record, IUnitOfWork uow, CancellationToken ct = default);
}
