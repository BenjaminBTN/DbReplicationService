using System.Threading;
using System.Threading.Tasks;
using DbReplicationService.Domain.Entities;

namespace DbReplicationService.Domain.Repositories
{
    public interface ITargetCommandRepository
    {
        Task InsertAsync(Command command, CancellationToken ct = default);
    }
}
