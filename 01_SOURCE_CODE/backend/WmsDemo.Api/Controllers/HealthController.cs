using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WmsDemo.Infrastructure.Data;

namespace WmsDemo.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController(IDbConnectionFactory dbFactory) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetHealth(CancellationToken ct)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        const string sql = """
            SELECT
                version(),
                (SELECT COUNT(*)::int FROM information_schema.tables WHERE table_schema = 'public' AND table_type = 'BASE TABLE') AS tables_count,
                (SELECT COUNT(*)::int FROM materials) AS materials_count,
                (SELECT COUNT(*)::int
                 FROM materials m
                 LEFT JOIN material_min_max mm ON mm.ma_vat_tu = m.ma_vat_tu
                 LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                 LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                 WHERE (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) < COALESCE(mm.min_qty, 0::numeric(18,4))
                ) AS below_min_count,
                (SELECT COUNT(*)::int FROM duplicate_material_queue WHERE resolution_status = 'PENDING') AS pending_duplicates_count,
                (SELECT COUNT(*)::int FROM pending_code_materials WHERE status = 'PENDING') AS pending_codes_count;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        await r.ReadAsync(ct);

        return Ok(new
        {
            status = "HEALTHY",
            schema_version = "07_DATABASE_UD_V3",
            runtime = RuntimeInformation.FrameworkDescription,
            backend_runtime = "R1_DOTNET_8",
            database = new
            {
                connected = true,
                postgres_version = r.GetString(0)
            },
            tables_count = r.GetInt32(1),
            materials_count = r.GetInt32(2),
            below_min_count = r.GetInt32(3),
            pending_duplicates_count = r.GetInt32(4),
            pending_codes_count = r.GetInt32(5),
            timestamp_utc = DateTimeOffset.UtcNow
        });
    }
}
