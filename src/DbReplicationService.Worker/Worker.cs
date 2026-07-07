using DbReplicationService.Domain.Repositories;

namespace DbReplicationService.Worker;

public class Worker : BackgroundService
{
    private readonly ISourceMetornetStatisticsRepository _source;
    private readonly ITargetMetornetStatisticsRepository _target;
    private readonly ILogger<Worker> _logger;
    private const int PollingIntervalMs = 5000;

    public Worker(
        ISourceMetornetStatisticsRepository source,
        ITargetMetornetStatisticsRepository target,
        ILogger<Worker> logger)
    {
        _source = source;
        _target = target;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Replication service started.");

        await _target.EnsureTableExistsAsync(stoppingToken);
        _logger.LogInformation("Target table checked.");

        var lastRecNo = await GetStartingRecNoAsync(stoppingToken);
        _logger.LogInformation("Starting replication from REC_NO={LastRecNo}.", lastRecNo);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                lastRecNo = await SyncBatchAsync(lastRecNo, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Replication cycle failed.");
            }

            await Task.Delay(PollingIntervalMs, stoppingToken);
        }
    }

    private async Task<int> GetStartingRecNoAsync(CancellationToken ct)
    {
        var maxInTarget = await _target.GetMaxRecNoAsync(ct);
        return maxInTarget ?? 0;
    }

    private async Task<int> SyncBatchAsync(int lastRecNo, CancellationToken ct)
    {
        var records = await _source.GetNewSinceRecNoAsync(lastRecNo, ct);
        if (records.Count == 0)
            return lastRecNo;

        _logger.LogInformation("Replicating {Count} record(s) from REC_NO > {LastRecNo}.",
            records.Count, lastRecNo);

        await using var uow = await _target.CreateUnitOfWorkAsync(ct);

        var maxRecNo = lastRecNo;
        var insertedCount = 0;
        foreach (var record in records)
        {
            var rows = await _target.InsertAsync(record, uow, ct);
            if (rows > 0)
            {
                insertedCount++;
                if (record.RecNo > maxRecNo)
                    maxRecNo = record.RecNo;
            }
        }

        await uow.CommitAsync(ct);

        if (insertedCount > 0)
        {
            _logger.LogInformation("Replicated {InsertedCount} record(s) up to REC_NO={LastRecNo}.",
                insertedCount, maxRecNo);
        }
        return maxRecNo;
    }
}
