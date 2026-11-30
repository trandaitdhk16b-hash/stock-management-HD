using Npgsql;

namespace WmsDemo.Infrastructure.Data;

public interface IDbConnectionFactory
{
    string ConnectionString { get; }
    Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct = default);
}

public sealed class NpgsqlConnectionFactory : IDbConnectionFactory
{
    private const string DefaultLocalDemoConn =
        "Host=127.0.0.1;Port=5432;Database=wms_demo_db;Username=postgres;Password=wms_demo_local_only";

    public NpgsqlConnectionFactory(string? configuredConnectionString = null)
    {
        string? envConn = Environment.GetEnvironmentVariable("WMS_DEMO_DB_CONN");

        ConnectionString = !string.IsNullOrWhiteSpace(envConn)
            ? envConn
            : !string.IsNullOrWhiteSpace(configuredConnectionString)
                ? configuredConnectionString
                : DefaultLocalDemoConn;
    }

    public string ConnectionString { get; }

    public async Task<NpgsqlConnection> OpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync(ct);
        return conn;
    }
}
