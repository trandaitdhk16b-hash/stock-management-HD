using Microsoft.Extensions.Configuration;
using Npgsql;
using WmsDemo.Api;
using Xunit;

namespace WmsDemo.Tests;

public sealed class CloudDatabaseBootstrapTests
{
    [Fact]
    public void NormalizeConnectionString_ParsesRenderAndRailwayPostgresUriCorrectly()
    {
        string uri = "postgresql://wms_user:P%40ss%3A123@dpg-abc123.singapore-postgres.render.com:5432/wms_sandbox_db?sslmode=require";
        string normalized = CloudDatabaseBootstrap.NormalizeConnectionString(uri);

        var parsed = new NpgsqlConnectionStringBuilder(normalized);
        Assert.Equal("dpg-abc123.singapore-postgres.render.com", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("wms_sandbox_db", parsed.Database);
        Assert.Equal("wms_user", parsed.Username);
        Assert.Equal("P@ss:123", parsed.Password);
        Assert.Equal(SslMode.Require, parsed.SslMode);
    }

    [Fact]
    public void NormalizeConnectionString_DefaultPortAndPreferSslForRemotePostgresScheme()
    {
        string uri = "postgres://railuser:secret@monorail.proxy.rlwy.net/railway";
        string normalized = CloudDatabaseBootstrap.NormalizeConnectionString(uri);

        var parsed = new NpgsqlConnectionStringBuilder(normalized);
        Assert.Equal("monorail.proxy.rlwy.net", parsed.Host);
        Assert.Equal(5432, parsed.Port);
        Assert.Equal("railway", parsed.Database);
        Assert.Equal("railuser", parsed.Username);
        Assert.Equal("secret", parsed.Password);
        Assert.Equal(SslMode.Prefer, parsed.SslMode);
    }

    [Fact]
    public void NormalizeConnectionString_PassesThroughStandardNpgsqlKeyValueUnchanged()
    {
        const string localConn = "Host=127.0.0.1;Port=5432;Database=wms_demo_db;Username=postgres;Password=wms_demo_local_only";
        string normalized = CloudDatabaseBootstrap.NormalizeConnectionString(localConn);
        Assert.Equal(localConn, normalized);
    }

    [Fact]
    public void ResolveConnectionString_PrefersConfiguredDefaultWhenNoCloudEnvVars()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=127.0.0.1;Port=5432;Database=wms_demo_db;Username=postgres;Password=demo"
            })
            .Build();

        string resolved = CloudDatabaseBootstrap.ResolveConnectionString(config);
        Assert.Contains("Database=wms_demo_db", resolved);
    }
}
