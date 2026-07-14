using DbReplicationService.DataAccess.MSSQL.Data;
using DbReplicationService.DataAccess.MSSQL.Repositories;
using DbReplicationService.DataAccess.PostgreSQL.Data;
using DbReplicationService.DataAccess.PostgreSQL.Repositories;
using DbReplicationService.Domain.Repositories;
using DbReplicationService.Worker;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    var maxLogFileCount = builder.Configuration.GetValue("Serilog:MaxLogFileCount", 30);

    Log.Logger = new LoggerConfiguration()
        .MinimumLevel.Information()
        .WriteTo.Console()
        .WriteTo.File(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "DbReplicationService", "logs", "log-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: maxLogFileCount)
        .CreateLogger();

    builder.Logging.ClearProviders();
    builder.Logging.AddSerilog();

    var mssqlConnectionString = builder.Configuration.GetConnectionString("MssqlTestDb")
        ?? throw new InvalidOperationException("Connection string 'MssqlTestDb' is required");
    builder.Services.AddSingleton(new MssqlConnectionFactory(mssqlConnectionString));
    builder.Services.AddSingleton<ISourceMetornetStatisticsRepository, SourceMetornetStatisticsRepository>();

    var pgConnectionString = builder.Configuration.GetConnectionString("PostgresTestDb")
        ?? throw new InvalidOperationException("Connection string 'PostgresTestDb' is required");
    builder.Services.AddSingleton(new PostgresConnectionFactory(pgConnectionString));
    builder.Services.AddSingleton<ITargetMetornetStatisticsRepository, TargetMetornetStatisticsRepository>();

    builder.Services.AddWindowsService(options => options.ServiceName = "DbReplicationService");
    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
