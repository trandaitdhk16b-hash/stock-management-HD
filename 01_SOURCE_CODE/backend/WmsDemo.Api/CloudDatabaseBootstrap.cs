using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using WmsDemo.Infrastructure.Data;

namespace WmsDemo.Api;

/// <summary>
/// Cloud-ready helpers for Render / Railway / Fly.io / Docker VPS deployments.
/// Keeps local Windows development (appsettings.json / ConnectionStrings__DefaultConnection) 100% unchanged.
/// </summary>
public static class CloudDatabaseBootstrap
{
    /// <summary>
    /// Resolves PostgreSQL connection string with clear priority:
    /// 1. Explicit env override ConnectionStrings__DefaultConnection (e.g. local Sandbox 5001)
    /// 2. Cloud URI env var DATABASE_URL (postgres:// or postgresql:// injected by Render / Railway / Neon)
    /// 3. Fallback appsettings.json ConnectionStrings:DefaultConnection (local Windows wms_demo_db)
    /// </summary>
    public static string ResolveConnectionString(IConfiguration configuration)
    {
        string? explicitEnvConn = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (!string.IsNullOrWhiteSpace(explicitEnvConn))
        {
            return NormalizeConnectionString(explicitEnvConn);
        }

        string? databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
        if (!string.IsNullOrWhiteSpace(databaseUrl))
        {
            return NormalizeConnectionString(databaseUrl);
        }

        string? configured = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return NormalizeConnectionString(configured);
        }

        throw new InvalidOperationException(
            "Thiếu chuỗi kết nối PostgreSQL (ConnectionStrings__DefaultConnection hoặc DATABASE_URL).");
    }

    public static string NormalizeConnectionString(string raw)
    {
        string trimmed = raw.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Pooling = true,
            Timeout = 30,
            CommandTimeout = 120
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            int sep = uri.UserInfo.IndexOf(':');
            if (sep >= 0)
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo[..sep]);
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(sep + 1)..]);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        // Parse optional query string parameters (e.g. ?sslmode=require)
        bool hasSslMode = false;
        if (!string.IsNullOrWhiteSpace(uri.Query))
        {
            foreach (string pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                string key = Uri.UnescapeDataString(pair[..eq]).Trim();
                string val = Uri.UnescapeDataString(pair[(eq + 1)..]).Trim();

                if (key.Equals("sslmode", StringComparison.OrdinalIgnoreCase)
                    && Enum.TryParse<SslMode>(val, ignoreCase: true, out SslMode sslMode))
                {
                    builder.SslMode = sslMode;
                    hasSslMode = true;
                }
            }
        }

        // Remote cloud PostgreSQL providers typically require or prefer TLS
        bool isLocal = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("postgres", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("db", StringComparison.OrdinalIgnoreCase);

        if (!hasSslMode)
        {
            builder.SslMode = isLocal ? SslMode.Disable : SslMode.Prefer;
        }

        return builder.ConnectionString;
    }

    /// <summary>
    /// Opt-in Cloud Sandbox DB initializer. Only executes when WMS_AUTO_INIT_DB=true
    /// AND the target database has not yet been initialized (table public.materials does not exist).
    /// Safe across container restarts: never overwrites an already-populated database.
    /// </summary>
    public static async Task EnsureInitializedIfEnabledAsync(
        IDbConnectionFactory dbFactory,
        ILogger logger,
        string contentRootPath,
        CancellationToken ct = default)
    {
        string? autoInit = Environment.GetEnvironmentVariable("WMS_AUTO_INIT_DB");
        if (!string.Equals(autoInit, "true", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        const int maxAttempts = 10;
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await using var conn = await dbFactory.OpenConnectionAsync(ct);

                bool alreadyInitialized;
                await using (var checkCmd = new NpgsqlCommand("SELECT to_regclass('public.materials') IS NOT NULL;", conn))
                {
                    alreadyInitialized = Convert.ToBoolean(await checkCmd.ExecuteScalarAsync(ct));
                }

                if (alreadyInitialized)
                {
                    logger.LogInformation("CloudDatabaseBootstrap: Database đã có sẵn bảng materials — bỏ qua bước khởi tạo tự động.");
                    return;
                }

                string migrationPath = ResolveSqlPath(contentRootPath, "001_init_07db_core.sql", Path.Combine("migrations", "001_init_07db_core.sql"));
                if (!File.Exists(migrationPath))
                {
                    logger.LogWarning("CloudDatabaseBootstrap: Không tìm thấy file migration tại '{Path}'.", migrationPath);
                    return;
                }

                logger.LogInformation("CloudDatabaseBootstrap: Khởi tạo schema mới từ '{Path}'...", migrationPath);
                string migrationSql = await File.ReadAllTextAsync(migrationPath, ct);
                await using (var migCmd = new NpgsqlCommand(migrationSql, conn) { CommandTimeout = 180 })
                {
                    await migCmd.ExecuteNonQueryAsync(ct);
                }

                bool seedDemo = !string.Equals(
                    Environment.GetEnvironmentVariable("WMS_AUTO_SEED_DEMO"),
                    "false",
                    StringComparison.OrdinalIgnoreCase);

                if (seedDemo)
                {
                    string seedPath = ResolveSqlPath(contentRootPath, "002_seed_07db_demo.sql", Path.Combine("seed_demo", "002_seed_07db_demo.sql"));
                    if (File.Exists(seedPath))
                    {
                        logger.LogInformation("CloudDatabaseBootstrap: Nạp tài khoản & dữ liệu Demo mẫu từ '{Path}'...", seedPath);
                        string seedSql = await File.ReadAllTextAsync(seedPath, ct);
                        await using var seedCmd = new NpgsqlCommand(seedSql, conn) { CommandTimeout = 180 };
                        await seedCmd.ExecuteNonQueryAsync(ct);
                    }
                }

                logger.LogInformation("CloudDatabaseBootstrap: Khởi tạo Cloud Sandbox DB hoàn tất 100%.");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex,
                    "CloudDatabaseBootstrap: Chờ PostgreSQL sẵn sàng (lần {Attempt}/{Max})...",
                    attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(3), ct);
            }
        }
    }

    private static string ResolveSqlPath(string contentRootPath, string dockerFileName, string repoRelativeSubPath)
    {
        string dockerPath = Path.Combine(contentRootPath, "db", dockerFileName);
        if (File.Exists(dockerPath))
        {
            return dockerPath;
        }

        return Path.GetFullPath(Path.Combine(contentRootPath, "..", "..", "..", "02_DATABASE", repoRelativeSubPath));
    }
}
