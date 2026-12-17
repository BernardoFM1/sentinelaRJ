using Microsoft.Data.Sqlite;

namespace SentinelaRj.Infrastructure.Persistence;

public interface ISqliteConnectionFactory
{
    string DatabasePath { get; }

    Task<SqliteConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}

public sealed class SqliteConnectionFactory : ISqliteConnectionFactory
{
    private readonly string _connectionString;

    public SqliteConnectionFactory(SentinelaStorageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        DatabasePath = Path.IsPathRooted(options.DatabasePath)
            ? options.DatabasePath
            : Path.GetFullPath(options.DatabasePath);

        var dir = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        };

        _connectionString = builder.ToString();
    }

    public string DatabasePath { get; }

    public async Task<SqliteConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL; PRAGMA busy_timeout = 5000;";
        await pragma.ExecuteNonQueryAsync(cancellationToken);

        return connection;
    }
}
