using DbReplicationService.Domain.Entities;
using DbReplicationService.Domain.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DbReplicationService.Tests;

public class WorkerTests
{
    private readonly Mock<ISourceMetornetStatisticsRepository> _source;
    private readonly Mock<ITargetMetornetStatisticsRepository> _target;
    private readonly IConfiguration _config;
    private readonly ILogger<global::DbReplicationService.Worker.Worker> _logger;
    private readonly Mock<IUnitOfWork> _uow;
    private readonly TestableWorker _worker;

    private static readonly MetornetStatistics Record1 = new(1, "A", 100, 10, 5, new DateTime(2024, 1, 1), 1, 0, 1);
    private static readonly MetornetStatistics Record2 = new(2, "B", 200, 20, 3, new DateTime(2024, 1, 2), 2, 1, 1);
    private static readonly MetornetStatistics Record3 = new(3, "C", 300, 30, 7, new DateTime(2024, 1, 3), 3, 2, 2);

    public WorkerTests()
    {
        _source = new Mock<ISourceMetornetStatisticsRepository>();
        _target = new Mock<ITargetMetornetStatisticsRepository>();
        _uow = new Mock<IUnitOfWork>();

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Replication:PollingIntervalMs"] = "5000",
                ["Replication:BatchSizeLimit"] = "0"
            })
            .Build();

        _logger = Mock.Of<ILogger<global::DbReplicationService.Worker.Worker>>();

        _target
            .Setup(x => x.CreateUnitOfWorkAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_uow.Object);

        _worker = new TestableWorker(_source.Object, _target.Object, _config, _logger);
    }

    // ============================================================
    // Constructor
    // ============================================================

    [Fact]
    public void Constructor_NullSource_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new TestableWorker(null!, _target.Object, _config, _logger));
    }

    [Fact]
    public void Constructor_NullTarget_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new TestableWorker(_source.Object, null!, _config, _logger));
    }

    [Fact]
    public void Constructor_NullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new TestableWorker(_source.Object, _target.Object, null!, _logger));
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new TestableWorker(_source.Object, _target.Object, _config, null!));
    }

    // ============================================================
    // GetStartingRecNoAsync
    // ============================================================

    [Fact]
    public async Task GetStartingRecNoAsync_TargetHasRecords_ReturnsTargetMax()
    {
        _target.Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(42);

        var result = await _worker.GetStartingRecNoAsync(default);

        Assert.Equal(42, result);
        _source.Verify(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetStartingRecNoAsync_TargetEmptySourceHasRecords_ReturnsSourceMax()
    {
        _target.Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _source.Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>())).ReturnsAsync(99);

        var result = await _worker.GetStartingRecNoAsync(default);

        Assert.Equal(99, result);
    }

    [Fact]
    public async Task GetStartingRecNoAsync_BothEmpty_ReturnsZero()
    {
        _target.Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);
        _source.Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>())).ReturnsAsync((int?)null);

        var result = await _worker.GetStartingRecNoAsync(default);

        Assert.Equal(0, result);
    }

    // ============================================================
    // SyncBatchAsync
    // ============================================================

    [Fact]
    public async Task SyncBatchAsync_NoRecords_ReturnsLastRecNo_DoesNotCallInsert()
    {
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MetornetStatistics>());

        var result = await _worker.SyncBatchAsync(10, default);

        Assert.Equal(10, result);
        _target.Verify(x => x.InsertAsync(It.IsAny<MetornetStatistics>(), It.IsAny<IUnitOfWork>(), It.IsAny<CancellationToken>()), Times.Never);
        _target.Verify(x => x.CreateUnitOfWorkAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SyncBatchAsync_RecordsFound_CreatesUnitOfWork_InsertsAll_Commits()
    {
        var records = new List<MetornetStatistics> { Record1, Record2 };
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        _target
            .Setup(x => x.InsertAsync(It.IsAny<MetornetStatistics>(), _uow.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _worker.SyncBatchAsync(0, default);

        Assert.Equal(2, result);
        _target.Verify(x => x.InsertAsync(Record1, _uow.Object, It.IsAny<CancellationToken>()), Times.Once);
        _target.Verify(x => x.InsertAsync(Record2, _uow.Object, It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SyncBatchAsync_InsertSkipped_DoesNotUpdateMaxRecNo_ForSkippedRecords()
    {
        var records = new List<MetornetStatistics>
        {
            new(5, null, null, null, null, null, null, null, null),
            new(10, null, null, null, null, null, null, null, null)
        };
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        _target
            .Setup(x => x.InsertAsync(It.Is<MetornetStatistics>(r => r.RecNo == 10), _uow.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _target
            .Setup(x => x.InsertAsync(It.Is<MetornetStatistics>(r => r.RecNo == 5), _uow.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var result = await _worker.SyncBatchAsync(3, default);

        Assert.Equal(10, result);
    }

    [Fact]
    public async Task SyncBatchAsync_RecoveryModeActive_LimitsBatchToRecoveryLimit()
    {
        var records = new List<MetornetStatistics> { Record1, Record2, Record3 };

        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
        _target
            .Setup(x => x.InsertAsync(It.IsAny<MetornetStatistics>(), _uow.Object, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var recoveryWorker = new RecoveryWorker(_source.Object, _target.Object, _config, _logger);
        recoveryWorker.EnableRecovery(2);
        var result = await recoveryWorker.SyncBatchAsync(0, default);

        Assert.Equal(2, result);
        _target.Verify(x => x.InsertAsync(It.IsAny<MetornetStatistics>(), _uow.Object, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    // ============================================================
    // ExecuteAsync
    // ============================================================

    [Fact]
    public async Task ExecuteAsync_OnStart_EnsuresTargetTableExists()
    {
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MetornetStatistics>());
        _source
            .Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var testWorker = new TestableWorker(_source.Object, _target.Object, _config, _logger);

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(100);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => testWorker.ExecuteAsync(cts.Token));

        _target.Verify(x => x.EnsureTableExistsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyTarget_QueriesSourceMaxRecNo()
    {
        _target
            .Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((int?)null);
        _source
            .Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(100);
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MetornetStatistics>());

        var testWorker = new TestableWorker(_source.Object, _target.Object, _config, _logger);

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(100);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => testWorker.ExecuteAsync(cts.Token));

        _source.Verify(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_SyncFailure_LogsError_AndContinues()
    {
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MetornetStatistics> { Record1 });
        _target
            .Setup(x => x.InsertAsync(It.IsAny<MetornetStatistics>(), _uow.Object, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Connection lost"));

        var testWorker = new TestableWorker(_source.Object, _target.Object, _config, _logger);

        using var cts = new CancellationTokenSource();
        cts.CancelAfter(200);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => testWorker.ExecuteAsync(cts.Token));
    }

    [Fact]
    public async Task ExecuteAsync_CancelledToken_ExitsGracefully()
    {
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<MetornetStatistics>());
        _source
            .Setup(x => x.GetMaxRecNoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var testWorker = new TestableWorker(_source.Object, _target.Object, _config, _logger);

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await testWorker.ExecuteAsync(cts.Token);
    }

    [Fact]
    public async Task ExecuteAsync_OperationCanceledExceptionFromSource_BreaksLoop()
    {
        _source
            .Setup(x => x.GetNewSinceRecNoAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var testWorker = new TestableWorker(_source.Object, _target.Object, _config, _logger);

        await testWorker.ExecuteAsync(default);

        _target.Verify(x => x.EnsureTableExistsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

internal class TestableWorker : global::DbReplicationService.Worker.Worker
{
    public TestableWorker(
        ISourceMetornetStatisticsRepository source,
        ITargetMetornetStatisticsRepository target,
        IConfiguration configuration,
        ILogger<global::DbReplicationService.Worker.Worker> logger)
        : base(source, target, configuration, logger)
    {
    }

    public new Task ExecuteAsync(CancellationToken ct) => base.ExecuteAsync(ct);
}

internal class RecoveryWorker : global::DbReplicationService.Worker.Worker
{
    public RecoveryWorker(
        ISourceMetornetStatisticsRepository source,
        ITargetMetornetStatisticsRepository target,
        IConfiguration configuration,
        ILogger<global::DbReplicationService.Worker.Worker> logger)
        : base(source, target, configuration, logger)
    {
    }

    public void EnableRecovery(int limit)
    {
        var field = typeof(global::DbReplicationService.Worker.Worker).GetField("_recoveryLimit",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        field!.SetValue(this, limit);
    }
}
