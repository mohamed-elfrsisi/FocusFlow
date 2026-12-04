using FocusFlow.DAL.Data;
using FocusFlow.DAL.UnitOfWork.Implementation;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MsSql;

namespace FocusFlow.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}

/// <summary>
/// Starts one disposable SQL Server 2022 container for the whole test run. Service tests require
/// SQL Server because EF.Functions.DateDiffMinute is not supported by the SQLite provider.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    static SqlServerFixture()
    {
        Environment.SetEnvironmentVariable("TESTCONTAINERS_RYUK_DISABLED", "true");
    }

    public MsSqlContainer Container { get; } =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async Task InitializeAsync() => await Container.StartAsync();

    public async Task DisposeAsync() => await Container.DisposeAsync();

    public string CreateConnectionString(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(Container.GetConnectionString())
        {
            InitialCatalog = databaseName,
            TrustServerCertificate = true
        };
        return builder.ConnectionString;
    }
}

public sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqlServerFixture _fixture;
    private readonly string _databaseName;

    public TestDatabase(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _databaseName = "FocusFlowTest_" + Guid.NewGuid().ToString("N");
        ConnectionString = fixture.CreateConnectionString(_databaseName);
    }

    public string ConnectionString { get; }

    public async Task InitializeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
    }

    public FocusFlowDbContext CreateContext()
        => new(new DbContextOptionsBuilder<FocusFlowDbContext>()
            .UseSqlServer(ConnectionString)
            .Options);

    public UnitOfWork CreateUnitOfWork(FocusFlowDbContext context) => TestUnitOfWork.Create(context);

    public async ValueTask DisposeAsync()
    {
        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }
}
