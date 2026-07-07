using System;
using System.Threading;
using System.Threading.Tasks;

namespace DbReplicationService.Domain.Repositories;

public interface IUnitOfWork : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}
