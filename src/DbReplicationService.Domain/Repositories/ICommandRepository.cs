using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories
{
    public interface ICommandRepository
    {
        Task<IReadOnlyList<Command>> GetAllAsync(CancellationToken ct = default);
        Task<IReadOnlyList<Command>> GetNewSinceIdAsync(int lastId, CancellationToken ct = default);
    }
}
