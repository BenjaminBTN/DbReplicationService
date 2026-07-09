namespace DbReplicationService.Domain.Repositories;

public interface IUnitOfWork : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
}
