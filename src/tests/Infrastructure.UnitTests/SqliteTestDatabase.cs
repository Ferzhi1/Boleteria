using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.UnitTests;

/// <summary>
/// Base Sqlite in-memory real (DataSource=:memory:) con la conexión abierta
/// mientras vive el helper. Cada CreateContext() produce un DbContext nuevo
/// sobre la misma base, simulando unidades de trabajo independientes.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    public static readonly DateTime NowUtc = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly SqliteConnection _connection;

    public SqliteTestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        Options = new DbContextOptionsBuilder<ConcertTicketingDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public DbContextOptions<ConcertTicketingDbContext> Options { get; }

    public ConcertTicketingDbContext CreateContext() => new(Options);

    public void Dispose() => _connection.Dispose();
}