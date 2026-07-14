using System.Diagnostics;
using DbReplicationService.Domain.Repositories;

namespace DbReplicationService.Worker;

public class Worker : BackgroundService
{
    private readonly ISourceMetornetStatisticsRepository _source;
    private readonly ITargetMetornetStatisticsRepository _target;
    private readonly ILogger<Worker> _logger;
    private readonly int _pollingIntervalMs;
    private readonly int _batchSizeLimit;
    private int _recoveryLimit;

    public Worker(
        ISourceMetornetStatisticsRepository source,
        ITargetMetornetStatisticsRepository target,
        IConfiguration configuration,
        ILogger<Worker> logger)
    {
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _target = target ?? throw new ArgumentNullException(nameof(target));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _pollingIntervalMs = (configuration ?? throw new ArgumentNullException(nameof(configuration)))
            .GetValue("Replication:PollingIntervalMs", 5000);
        _batchSizeLimit = configuration.GetValue("Replication:BatchSizeLimit", 0);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Replication service started.");

        await _target.EnsureTableExistsAsync(stoppingToken);
        _logger.LogInformation("Target table checked.");

        var lastRecNo = await GetStartingRecNoAsync(stoppingToken);
        _logger.LogInformation("Starting replication from next one after REC_NO={LastRecNo}.", lastRecNo);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                lastRecNo = await SyncBatchAsync(lastRecNo, stoppingToken);
                if (_recoveryLimit > 0)
                {
                    _recoveryLimit = 0;
                    _logger.LogInformation("Recovery mode disabled.");
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Replication cycle failed.");
                if (_batchSizeLimit > 0)
                {
                    _recoveryLimit = _batchSizeLimit;
                    _logger.LogInformation("Recovery mode enabled, batch limited to {Limit} records.", _recoveryLimit);
                }
            }

            await Task.Delay(_pollingIntervalMs, stoppingToken);
        }
    }

    internal async Task<int> GetStartingRecNoAsync(CancellationToken ct)
    {
        var maxInTarget = await _target.GetMaxRecNoAsync(ct);
        if (maxInTarget.HasValue)
            return maxInTarget.Value;

        var maxInSource = await _source.GetMaxRecNoAsync(ct);
        _logger.LogInformation("Target table is empty, starting from source table max REC_NO={RecNo}.", maxInSource);
        return maxInSource ?? 0;
    }

    internal async Task<int> SyncBatchAsync(int lastRecNo, CancellationToken ct)
    {
        var records = await _source.GetNewSinceRecNoAsync(lastRecNo, ct);
        var totalCount = records.Count;

        if (totalCount == 0)
            return lastRecNo;

        _logger.LogInformation("Replicating {Count} record(s) from REC_NO > {LastRecNo}.",
            totalCount, lastRecNo);

        if (_recoveryLimit > 0)
            records = records.Take(_recoveryLimit).ToList();

        var sw = Stopwatch.StartNew();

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

        sw.Stop();

        if (insertedCount > 0)
        {
            _logger.LogInformation(
                "Replicated {InsertedCount}/{TotalCount} record(s) up to REC_NO={LastRecNo} in {ElapsedMs}ms.",
                insertedCount, totalCount, maxRecNo, sw.ElapsedMilliseconds);
        }

        return maxRecNo;
    }
}
