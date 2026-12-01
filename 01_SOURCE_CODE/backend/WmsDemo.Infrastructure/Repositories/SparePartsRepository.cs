using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class SparePartsRepository(IDbConnectionFactory dbFactory)
{
    public async Task<DashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default, string? warehouse = null)
    {
        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        string? matScope = WarehouseScopeFilter.BuildMaterialScopeSql(wh);
        string matWhere = matScope is not null ? $"WHERE {matScope}" : string.Empty;
        string belowMinExtra = matScope is not null ? $"AND {matScope}" : string.Empty;
        string orderScopeAnd = wh is not null ? $"AND UPPER(kho_yeu_cau) = '{wh}'" : string.Empty;
        string? dupScope = WarehouseScopeFilter.BuildStagingQueueScopeSql(wh, "d", "b");
        string? pendScope = WarehouseScopeFilter.BuildStagingQueueScopeSql(wh, "p", "b");

        string h1SumExpr = wh == "H2"
            ? "0::numeric(18,4)"
            : "COALESCE((SELECT SUM(ton_kho_h1) FROM warehouse_h1_stock), 0::numeric(18,4))";
        string h2SumExpr = wh == "H1"
            ? "0::numeric(18,4)"
            : "COALESCE((SELECT SUM(ton_kho_h2) FROM warehouse_h2_stock), 0::numeric(18,4))";

        string dupCountSql = dupScope is not null
            ? $"""
               (SELECT COUNT(*)::int
                FROM duplicate_material_queue d
                LEFT JOIN import_batches b ON b.batch_id = d.batch_id
                WHERE d.resolution_status = 'PENDING' AND {dupScope})
               """
            : "(SELECT COUNT(*)::int FROM duplicate_material_queue WHERE resolution_status = 'PENDING')";

        string pendCountSql = pendScope is not null
            ? $"""
               (SELECT COUNT(*)::int
                FROM pending_code_materials p
                LEFT JOIN import_batches b ON b.batch_id = p.batch_id
                WHERE p.status = 'PENDING' AND {pendScope})
               """
            : "(SELECT COUNT(*)::int FROM pending_code_materials WHERE status = 'PENDING')";

        string pendMinMaxSql = wh is not null
            ? $"(SELECT COUNT(*)::int FROM pending_minmax_materials WHERE status = 'PENDING' AND UPPER(plant_code) IN ('{wh}', 'BOTH'))"
            : "(SELECT COUNT(*)::int FROM pending_minmax_materials WHERE status = 'PENDING')";

        string summarySql = $"""
            SELECT
                (SELECT COUNT(*)::int
                 FROM materials m
                 LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                 LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                 {matWhere}
                ) AS total_materials,
                (SELECT COUNT(*)::int FROM workshops WHERE is_active = TRUE) AS total_workshops,
                {h1SumExpr} AS total_stock_h1,
                {h2SumExpr} AS total_stock_h2,
                (SELECT COUNT(*)::int
                 FROM materials m
                 LEFT JOIN material_min_max mm ON mm.ma_vat_tu = m.ma_vat_tu
                 LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                 LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                 WHERE (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) < COALESCE(mm.min_qty, 0::numeric(18,4))
                   {belowMinExtra}
                ) AS below_min_count,
                (SELECT COUNT(*)::int FROM orders WHERE tinh_trang_xu_ly NOT IN ('DA_NHAN_HANG', 'HUY') {orderScopeAnd}) AS open_orders_count,
                (SELECT COUNT(*)::int FROM orders WHERE order_type = 'BELOW_MIN' {orderScopeAnd}) AS below_min_orders_count,
                (SELECT COUNT(*)::int FROM orders WHERE order_type = 'ENGINEER_REQUEST' {orderScopeAnd}) AS engineer_orders_count,
                (SELECT COUNT(*)::int FROM orders WHERE tinh_trang_xu_ly = 'DA_NHAN_HANG' {orderScopeAnd}) AS received_orders_count,
                {dupCountSql} AS pending_duplicates_count,
                {pendCountSql} AS pending_codes_count,
                {pendMinMaxSql} AS pending_minmax_count;
            """;

        string workshopStatsSql = matScope is not null
            ? $"""
                WITH scoped_materials AS (
                    SELECT m.ma_vat_tu
                    FROM materials m
                    LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                    LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                    WHERE {matScope}
                )
                SELECT
                    w.workshop_code,
                    w.workshop_name,
                    COUNT(mwu.ma_vat_tu) FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)::int AS material_count,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty), 0::numeric(18,4)) AS total_allocated_qty,
                    COALESCE(SUM(mwu.sl_thuc_te_qty), 0::numeric(18,4)) AS total_actual_qty
                FROM workshops w
                LEFT JOIN material_workshop_usage mwu
                       ON mwu.workshop_code = w.workshop_code
                      AND mwu.ma_vat_tu IN (SELECT ma_vat_tu FROM scoped_materials)
                WHERE w.is_active = TRUE
                GROUP BY w.workshop_code, w.workshop_name, w.sort_order
                ORDER BY w.sort_order ASC, w.workshop_code ASC;
                """
            : """
                SELECT
                    w.workshop_code,
                    w.workshop_name,
                    COUNT(mwu.ma_vat_tu) FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)::int AS material_count,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty), 0::numeric(18,4)) AS total_allocated_qty,
                    COALESCE(SUM(mwu.sl_thuc_te_qty), 0::numeric(18,4)) AS total_actual_qty
                FROM workshops w
                LEFT JOIN material_workshop_usage mwu ON mwu.workshop_code = w.workshop_code
                WHERE w.is_active = TRUE
                GROUP BY w.workshop_code, w.workshop_name, w.sort_order
                ORDER BY w.sort_order ASC, w.workshop_code ASC;
                """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, null, ct);

        int totalMaterials = 0, totalWorkshops = 0, belowMinCount = 0;
        int openOrdersCount = 0, belowMinOrdersCount = 0, engineerOrdersCount = 0, receivedOrdersCount = 0;
        int pendingDuplicatesCount = 0, pendingCodesCount = 0, pendingMinMaxCount = 0;
        decimal totalH1 = 0m, totalH2 = 0m;

        await using (var cmd = new NpgsqlCommand(summarySql, conn))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            if (await r.ReadAsync(ct))
            {
                totalMaterials = r.GetInt32(0);
                totalWorkshops = r.GetInt32(1);
                totalH1 = r.GetDecimal(2);
                totalH2 = r.GetDecimal(3);
                belowMinCount = r.GetInt32(4);
                openOrdersCount = r.GetInt32(5);
                belowMinOrdersCount = r.GetInt32(6);
                engineerOrdersCount = r.GetInt32(7);
                receivedOrdersCount = r.GetInt32(8);
                pendingDuplicatesCount = r.GetInt32(9);
                pendingCodesCount = r.GetInt32(10);
                pendingMinMaxCount = r.GetInt32(11);
            }
        }

        var stats = new List<WorkshopStatDto>();
        await using (var wsCmd = new NpgsqlCommand(workshopStatsSql, conn))
        await using (var r = await wsCmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                stats.Add(new WorkshopStatDto(
                    r.GetString(0),
                    r.GetString(1),
                    r.GetInt32(2),
                    r.GetDecimal(3),
                    r.GetDecimal(4)));
            }
        }

        return new DashboardSummaryDto(
            totalMaterials,
            totalWorkshops,
            totalH1,
            totalH2,
            totalH1 + totalH2,
            belowMinCount,
            openOrdersCount,
            belowMinOrdersCount,
            engineerOrdersCount,
            receivedOrdersCount,
            pendingDuplicatesCount,
            stats,
            pendingCodesCount,
            pendingMinMaxCount);
    }

    // ---------- Workshops ----------

    public async Task<IReadOnlyList<WorkshopDto>> GetWorkshopsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT workshop_code, workshop_name, sort_order, is_active
            FROM workshops
            ORDER BY sort_order ASC, workshop_code ASC;
            """;

        var list = new List<WorkshopDto>();
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new WorkshopDto(r.GetString(0), r.GetString(1), r.GetInt16(2), r.GetBoolean(3)));
        }
        return list;
    }

    public async Task<WorkshopDto> CreateWorkshopAsync(CreateWorkshopRequest req, Guid actorUserId, CancellationToken ct = default)
    {
        string code = req.WorkshopCode.Trim().ToUpperInvariant();
        string name = req.WorkshopName.Trim();
        short sortOrder = req.SortOrder ?? 10;
        bool isActive = req.IsActive ?? true;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string sql = """
            INSERT INTO workshops (workshop_code, workshop_name, sort_order, is_active)
            VALUES (@code, @name, @sort_order, @is_active)
            RETURNING workshop_code, workshop_name, sort_order, is_active;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("code", code);
        cmd.Parameters.AddWithValue("name", name);
        cmd.Parameters.AddWithValue("sort_order", sortOrder);
        cmd.Parameters.AddWithValue("is_active", isActive);

        WorkshopDto created;
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        {
            await r.ReadAsync(ct);
            created = new WorkshopDto(r.GetString(0), r.GetString(1), r.GetInt16(2), r.GetBoolean(3));
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "workshops", created.WorkshopCode, "CREATE_WORKSHOP",
            null, created, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<WorkshopDto?> UpdateWorkshopAsync(string workshopCode, UpdateWorkshopRequest req, Guid actorUserId, CancellationToken ct = default)
    {
        string code = workshopCode.Trim().ToUpperInvariant();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string selSql = """
            SELECT workshop_code, workshop_name, sort_order, is_active
            FROM workshops
            WHERE UPPER(workshop_code) = UPPER(@code)
            LIMIT 1;
            """;

        WorkshopDto? before = null;
        await using (var sel = new NpgsqlCommand(selSql, conn, tx))
        {
            sel.Parameters.AddWithValue("code", code);
            await using var r = await sel.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                before = new WorkshopDto(r.GetString(0), r.GetString(1), r.GetInt16(2), r.GetBoolean(3));
            }
        }

        if (before is null)
        {
            return null;
        }

        string newName = req.WorkshopName?.Trim() ?? before.WorkshopName;
        short newSort = req.SortOrder ?? before.SortOrder;
        bool newActive = req.IsActive ?? before.IsActive;

        const string updSql = """
            UPDATE workshops
            SET workshop_name = @name,
                sort_order = @sort_order,
                is_active = @is_active
            WHERE workshop_code = @code
            RETURNING workshop_code, workshop_name, sort_order, is_active;
            """;

        await using var upd = new NpgsqlCommand(updSql, conn, tx);
        upd.Parameters.AddWithValue("code", before.WorkshopCode);
        upd.Parameters.AddWithValue("name", newName);
        upd.Parameters.AddWithValue("sort_order", newSort);
        upd.Parameters.AddWithValue("is_active", newActive);

        WorkshopDto after;
        await using (var r = await upd.ExecuteReaderAsync(ct))
        {
            await r.ReadAsync(ct);
            after = new WorkshopDto(r.GetString(0), r.GetString(1), r.GetInt16(2), r.GetBoolean(3));
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "workshops", after.WorkshopCode, "UPDATE_WORKSHOP",
            before, after, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    // ---------- Overview, The Kho Tong & Materials ----------

    public async Task<(int Total, IReadOnlyList<SparePartOverviewItemDto> Items)> GetOverviewAsync(
        string? q,
        string? workshop,
        bool belowMinOnly,
        int page,
        int pageSize,
        CancellationToken ct = default,
        string? warehouse = null)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        string? matScopeSql = WarehouseScopeFilter.BuildMaterialScopeSql(warehouse);
        if (matScopeSql is not null)
        {
            where.Add(matScopeSql);
        }

        bool hasSearch = !string.IsNullOrWhiteSpace(q);
        string? trimmedQ = hasSearch ? q!.Trim() : null;
        if (hasSearch)
        {
            where.Add("""
                (
                    m.ma_vat_tu ILIKE @q
                    OR m.ten_vat_tu ILIKE @q
                    OR COALESCE(m.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(m.nha_san_xuat, '') ILIKE @q
                    OR COALESCE(m.tong_thiet_bi_su_dung, '') ILIKE @q
                    OR COALESCE(h1.vi_tri, '') ILIKE @q
                    OR COALESCE(h1.muc_dich, '') ILIKE @q
                    OR COALESCE(h1.nguoi_dat, '') ILIKE @q
                    OR COALESCE(h2.vi_tri, '') ILIKE @q
                    OR COALESCE(h2.muc_dich, '') ILIKE @q
                    OR COALESCE(h2.nguoi_dat, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{trimmedQ}%"));
            parameters.Add(("q_exact", trimmedQ!));
            parameters.Add(("q_prefix", $"{trimmedQ}%"));
        }

        if (!string.IsNullOrWhiteSpace(workshop))
        {
            string normalizedWs = NormalizeWorkshopCode(workshop);
            where.Add("""
                EXISTS (
                    SELECT 1 FROM material_workshop_usage mwu_f
                    WHERE mwu_f.ma_vat_tu = m.ma_vat_tu
                      AND UPPER(mwu_f.workshop_code) = UPPER(@workshop)
                      AND mwu_f.thiet_bi_su_dung_qty > 0
                )
                """);
            parameters.Add(("workshop", normalizedWs));
        }

        if (belowMinOnly)
        {
            where.Add("(COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) < COALESCE(mm.min_qty, 0::numeric(18,4))");
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string countJoins = (belowMinOnly || hasSearch || matScopeSql is not null)
            ? """
              LEFT JOIN material_min_max mm   ON mm.ma_vat_tu = m.ma_vat_tu
              LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
              LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
              """
            : string.Empty;

        string orderByClause = hasSearch
            ? """
              ORDER BY
                  CASE
                      WHEN LOWER(m.ma_vat_tu) = LOWER(@q_exact) THEN 0
                      WHEN m.ma_vat_tu ILIKE @q_prefix THEN 1
                      WHEN m.ma_vat_tu ILIKE @q THEN 2
                      ELSE 3
                  END ASC,
                  m.stt ASC NULLS LAST,
                  m.ma_vat_tu ASC
              """
            : "ORDER BY m.stt ASC NULLS LAST, m.ma_vat_tu ASC";

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM materials m
            {countJoins}
            {whereClause};
            """;

        string searchRankSelect = hasSearch
            ? """
              CASE
                  WHEN LOWER(m.ma_vat_tu) = LOWER(@q_exact) THEN 0
                  WHEN m.ma_vat_tu ILIKE @q_prefix THEN 1
                  WHEN m.ma_vat_tu ILIKE @q THEN 2
                  ELSE 3
              END AS search_rank
              """
            : "0 AS search_rank";

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        string plantProfileJoin = wh is not null
            ? $"LEFT JOIN material_plant_profiles mpp_sel ON mpp_sel.ma_vat_tu = m.ma_vat_tu AND mpp_sel.plant_code = '{wh}'"
            : string.Empty;
        string tenExpr = wh is not null
            ? "COALESCE(NULLIF(mpp_sel.ten_vat_tu_rieng, ''), m.ten_vat_tu)"
            : "m.ten_vat_tu";
        string specExpr = wh is not null
            ? "COALESCE(NULLIF(mpp_sel.dac_diem_ky_thuat_rieng, ''), m.dac_diem_ky_thuat)"
            : "m.dac_diem_ky_thuat";

        string dataSql = $"""
            WITH paged_materials AS (
                SELECT
                    m.stt,
                    m.ma_vat_tu,
                    {tenExpr} AS ten_vat_tu,
                    {specExpr} AS dac_diem_ky_thuat,
                    m.nha_san_xuat,
                    m.tong_thiet_bi_su_dung,
                    m.don_vi,
                    COALESCE(mm.min_qty, 0::numeric(18,4))    AS min_qty,
                    COALESCE(mm.max_qty, 0::numeric(18,4))    AS max_qty,
                    COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) AS ton_kho_h1,
                    COALESCE(h2.ton_kho_h2, 0::numeric(18,4)) AS ton_kho_h2,
                    GREATEST(
                        m.updated_at,
                        COALESCE(mm.updated_at, m.updated_at),
                        COALESCE(h1.updated_at, m.updated_at),
                        COALESCE(h2.updated_at, m.updated_at)
                    ) AS effective_updated_at,
                    {WarehouseScopeFilter.BuildMaterialScopeSql("H1")} AS has_h1_scope,
                    {WarehouseScopeFilter.BuildMaterialScopeSql("H2")} AS has_h2_scope,
                    {searchRankSelect}
                FROM materials m
                LEFT JOIN material_min_max mm   ON mm.ma_vat_tu = m.ma_vat_tu
                LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                {plantProfileJoin}
                {whereClause}
                {orderByClause}
                LIMIT @limit OFFSET @offset
            ),
            usage_agg AS (
                SELECT
                    mwu.ma_vat_tu,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'BS'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_bs,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'PS'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_ps,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'ASS'), 0::numeric(18,4))::numeric(18,4) AS thiet_bi_ass,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'QC'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_qc,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'ME'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_me,
                    COALESCE(SUM(mwu.thiet_bi_su_dung_qty) FILTER (WHERE mwu.workshop_code = 'ES'),  0::numeric(18,4))::numeric(18,4) AS thiet_bi_es,
                    COUNT(*) FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)::integer                                                     AS so_xuong_su_dung,
                    STRING_AGG(mwu.workshop_code, ', ' ORDER BY w.sort_order, mwu.workshop_code)
                        FILTER (WHERE mwu.thiet_bi_su_dung_qty > 0)                                                                   AS danh_sach_xuong,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'BS'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_bs,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'PS'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_ps,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'ASS'), 0::numeric(18,4))::numeric(18,4)       AS thuc_te_ass,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'QC'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_qc,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'ME'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_me,
                    COALESCE(SUM(mwu.sl_thuc_te_qty) FILTER (WHERE mwu.workshop_code = 'ES'),  0::numeric(18,4))::numeric(18,4)       AS thuc_te_es,
                    COALESCE(SUM(mwu.sl_thuc_te_qty), 0::numeric(18,4))::numeric(18,4)                                                AS tong_sl_thuc_te
                FROM material_workshop_usage mwu
                LEFT JOIN workshops w ON w.workshop_code = mwu.workshop_code
                WHERE mwu.ma_vat_tu IN (SELECT ma_vat_tu FROM paged_materials)
                GROUP BY mwu.ma_vat_tu
            )
            SELECT
                pm.stt,
                pm.ma_vat_tu,
                pm.ten_vat_tu,
                pm.dac_diem_ky_thuat,
                pm.nha_san_xuat,
                pm.tong_thiet_bi_su_dung,
                pm.don_vi,
                COALESCE(u.thiet_bi_bs,     0::numeric(18,4)) AS thiet_bi_bs,
                COALESCE(u.thiet_bi_ps,     0::numeric(18,4)) AS thiet_bi_ps,
                COALESCE(u.thiet_bi_ass,    0::numeric(18,4)) AS thiet_bi_ass,
                COALESCE(u.thiet_bi_qc,     0::numeric(18,4)) AS thiet_bi_qc,
                COALESCE(u.thiet_bi_me,     0::numeric(18,4)) AS thiet_bi_me,
                COALESCE(u.so_xuong_su_dung, 0)               AS so_xuong_su_dung,
                u.danh_sach_xuong,
                COALESCE(u.thuc_te_bs,      0::numeric(18,4)) AS thuc_te_bs,
                COALESCE(u.thuc_te_ps,      0::numeric(18,4)) AS thuc_te_ps,
                COALESCE(u.thuc_te_ass,     0::numeric(18,4)) AS thuc_te_ass,
                COALESCE(u.thuc_te_qc,      0::numeric(18,4)) AS thuc_te_qc,
                COALESCE(u.thuc_te_me,      0::numeric(18,4)) AS thuc_te_me,
                COALESCE(u.tong_sl_thuc_te, 0::numeric(18,4)) AS tong_sl_thuc_te,
                pm.min_qty,
                pm.max_qty,
                pm.ton_kho_h1,
                pm.ton_kho_h2,
                (pm.ton_kho_h1 + pm.ton_kho_h2)::numeric(18,4) AS tong_ton_kho,
                ((pm.ton_kho_h1 + pm.ton_kho_h2) - pm.min_qty)::numeric(18,4) AS chenh_lech_min,
                ((pm.ton_kho_h1 + pm.ton_kho_h2) < pm.min_qty) AS is_below_min,
                GREATEST(0::numeric(18,4), pm.min_qty - (pm.ton_kho_h1 + pm.ton_kho_h2))::numeric(18,4) AS suggested_order_qty,
                pm.effective_updated_at,
                pm.has_h1_scope,
                pm.has_h2_scope,
                COALESCE(u.thiet_bi_es,     0::numeric(18,4)) AS thiet_bi_es,
                COALESCE(u.thuc_te_es,      0::numeric(18,4)) AS thuc_te_es
            FROM paged_materials pm
            LEFT JOIN usage_agg u ON u.ma_vat_tu = pm.ma_vat_tu
            ORDER BY pm.search_rank ASC, pm.stt ASC NULLS LAST, pm.ma_vat_tu ASC;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, null, ct);

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            foreach (var (name, val) in parameters) cntCmd.Parameters.AddWithValue(name, val);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<SparePartOverviewItemDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(MapOverviewItem(r, includeExtendedCols: true));
            }
        }

        return (total, items);
    }

    public async Task<(int Total, IReadOnlyList<TheKhoTongItemDto> Items)> GetTheKhoTongAsync(
        string? q,
        int page,
        int pageSize,
        CancellationToken ct = default,
        string[]? codes = null,
        string? warehouse = null)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        string? searchPattern = null;

        string? theKhoScopeSql = WarehouseScopeFilter.BuildTheKhoScopeSql(warehouse);
        if (theKhoScopeSql is not null)
        {
            where.Add(theKhoScopeSql);
        }

        if (codes is { Length: > 0 })
        {
            where.Add("v.ma_vat_tu = ANY(@codes)");
            safeSize = Math.Max(safeSize, Math.Min(codes.Length, 200));
            offset = 0;
        }

        string? trimmedSearch = !string.IsNullOrWhiteSpace(q) ? q.Trim() : null;
        if (trimmedSearch is not null)
        {
            where.Add("""
                (
                    v.ma_vat_tu ILIKE @q
                    OR v.ten_vat_tu ILIKE @q
                    OR COALESCE(v.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(v.h1_vi_tri, '') ILIKE @q
                    OR COALESCE(v.h1_muc_dich, '') ILIKE @q
                    OR COALESCE(v.h1_nguoi_dat, '') ILIKE @q
                    OR COALESCE(v.h1_nhom, '') ILIKE @q
                    OR COALESCE(v.h1_phan_loai, '') ILIKE @q
                    OR COALESCE(v.h2_vi_tri, '') ILIKE @q
                    OR COALESCE(v.h2_muc_dich, '') ILIKE @q
                    OR COALESCE(v.h2_nguoi_dat, '') ILIKE @q
                    OR COALESCE(v.h2_nhom, '') ILIKE @q
                    OR COALESCE(v.h2_md, '') ILIKE @q
                    OR COALESCE(v.h2_phan_loai, '') ILIKE @q
                )
                """);
            searchPattern = $"%{trimmedSearch}%";
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;
        string tkOrderBy = trimmedSearch is not null
            ? """
              ORDER BY
                  CASE
                      WHEN LOWER(v.ma_vat_tu) = LOWER(@q_exact) THEN 0
                      WHEN v.ma_vat_tu ILIKE @q_prefix THEN 1
                      WHEN v.ma_vat_tu ILIKE @q THEN 2
                      ELSE 3
                  END ASC,
                  v.stt ASC NULLS LAST,
                  v.ma_vat_tu ASC
              """
            : "ORDER BY v.stt ASC NULLS LAST, v.ma_vat_tu ASC";

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        string plantProfileJoin = wh is not null
            ? $"LEFT JOIN material_plant_profiles mpp_sel ON mpp_sel.ma_vat_tu = v.ma_vat_tu AND mpp_sel.plant_code = '{wh}'"
            : string.Empty;
        string tenExpr = wh is not null
            ? "COALESCE(NULLIF(mpp_sel.ten_vat_tu_rieng, ''), v.ten_vat_tu)"
            : "v.ten_vat_tu";
        string specExpr = wh is not null
            ? "COALESCE(NULLIF(mpp_sel.dac_diem_ky_thuat_rieng, ''), v.dac_diem_ky_thuat)"
            : "v.dac_diem_ky_thuat";

        string countSql = $"SELECT COUNT(*)::int FROM v_the_kho_tong v {whereClause};";
        string dataSql = $"""
            SELECT
                v.stt, v.ma_vat_tu, {tenExpr} AS ten_vat_tu, v.don_vi,
                v.ton_kho_h1, v.ton_kho_h2,
                v.h1_vi_tri, v.h1_muc_dich, v.h1_nguoi_dat, v.h1_nhom, v.h1_phan_loai, v.h1_thoi_gian_nhap,
                v.h2_vi_tri, v.h2_muc_dich, v.h2_nguoi_dat, v.h2_nhom, v.h2_md, v.h2_phan_loai, v.h2_thoi_gian_nhap,
                {specExpr} AS dac_diem_ky_thuat
            FROM v_the_kho_tong v
            {plantProfileJoin}
            {whereClause}
            {tkOrderBy}
            LIMIT @limit OFFSET @offset;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, null, ct);

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            if (codes is { Length: > 0 }) cntCmd.Parameters.Add("codes", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = codes;
            if (searchPattern is not null) cntCmd.Parameters.AddWithValue("q", searchPattern);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<TheKhoTongItemDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            if (codes is { Length: > 0 }) cmd.Parameters.Add("codes", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = codes;
            if (searchPattern is not null)
            {
                cmd.Parameters.AddWithValue("q", searchPattern);
                cmd.Parameters.AddWithValue("q_exact", trimmedSearch!);
                cmd.Parameters.AddWithValue("q_prefix", $"{trimmedSearch}%");
            }
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(new TheKhoTongItemDto(
                    r.IsDBNull(0) ? null : r.GetInt32(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.GetString(3),
                    r.GetDecimal(4),
                    r.GetDecimal(5),
                    r.IsDBNull(6) ? null : r.GetString(6),
                    r.IsDBNull(7) ? null : r.GetString(7),
                    r.IsDBNull(8) ? null : r.GetString(8),
                    r.IsDBNull(9) ? null : r.GetString(9),
                    r.IsDBNull(10) ? null : r.GetString(10),
                    r.IsDBNull(11) ? null : r.GetFieldValue<DateTimeOffset>(11),
                    r.IsDBNull(12) ? null : r.GetString(12),
                    r.IsDBNull(13) ? null : r.GetString(13),
                    r.IsDBNull(14) ? null : r.GetString(14),
                    r.IsDBNull(15) ? null : r.GetString(15),
                    r.IsDBNull(16) ? null : r.GetString(16),
                    r.IsDBNull(17) ? null : r.GetString(17),
                    r.IsDBNull(18) ? null : r.GetFieldValue<DateTimeOffset>(18),
                    r.IsDBNull(19) ? null : r.GetString(19)));
            }
        }

        return (total, items);
    }

    public async Task<(IReadOnlyList<TheKhoTongExportRowDto> Items, bool IsDemoSeedOnly)> GetAllTheKhoTongForExportAsync(
        string? q,
        CancellationToken ct = default,
        string? warehouse = null)
    {
        var where = new List<string>();
        string? searchPattern = null;

        string? wh = WarehouseScopeFilter.Normalize(warehouse);
        string? scopeSql = WarehouseScopeFilter.BuildTheKhoScopeSql(wh, "v");
        if (scopeSql is not null)
        {
            where.Add(scopeSql);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    v.ma_vat_tu ILIKE @q
                    OR v.ten_vat_tu ILIKE @q
                    OR COALESCE(v.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(v.h1_vi_tri, '') ILIKE @q
                    OR COALESCE(v.h1_muc_dich, '') ILIKE @q
                    OR COALESCE(v.h1_nguoi_dat, '') ILIKE @q
                    OR COALESCE(v.h1_nhom, '') ILIKE @q
                    OR COALESCE(v.h1_phan_loai, '') ILIKE @q
                    OR COALESCE(v.h2_vi_tri, '') ILIKE @q
                    OR COALESCE(v.h2_muc_dich, '') ILIKE @q
                    OR COALESCE(v.h2_nguoi_dat, '') ILIKE @q
                    OR COALESCE(v.h2_nhom, '') ILIKE @q
                    OR COALESCE(v.h2_md, '') ILIKE @q
                    OR COALESCE(v.h2_phan_loai, '') ILIKE @q
                )
                """);
            searchPattern = $"%{q.Trim()}%";
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;
        string tenExpr = wh switch
        {
            "H1" => "COALESCE(NULLIF(p1.ten_vat_tu_rieng, ''), v.ten_vat_tu)",
            "H2" => "COALESCE(NULLIF(p2.ten_vat_tu_rieng, ''), v.ten_vat_tu)",
            _ => "v.ten_vat_tu"
        };
        string specExpr = wh switch
        {
            "H1" => "COALESCE(NULLIF(p1.dac_diem_ky_thuat_rieng, ''), v.dac_diem_ky_thuat)",
            "H2" => "COALESCE(NULLIF(p2.dac_diem_ky_thuat_rieng, ''), v.dac_diem_ky_thuat)",
            _ => "v.dac_diem_ky_thuat"
        };

        string dataSql = $"""
            WITH open_orders_agg AS (
                SELECT
                    o.ma_vat_tu,
                    COALESCE(SUM(o.sl_can_dat), 0::numeric(18,4)) AS open_qty_all,
                    COALESCE(SUM(o.sl_can_dat) FILTER (WHERE o.kho_yeu_cau = 'H1'), 0::numeric(18,4)) AS open_qty_h1,
                    COALESCE(SUM(o.sl_can_dat) FILTER (WHERE o.kho_yeu_cau = 'H2'), 0::numeric(18,4)) AS open_qty_h2,
                    (ARRAY_AGG(o.tinh_trang_xu_ly ORDER BY o.created_at DESC, o.order_id DESC))[1] AS latest_status_all,
                    (ARRAY_AGG(o.tinh_trang_xu_ly ORDER BY o.created_at DESC, o.order_id DESC) FILTER (WHERE o.kho_yeu_cau = 'H1'))[1] AS latest_status_h1,
                    (ARRAY_AGG(o.tinh_trang_xu_ly ORDER BY o.created_at DESC, o.order_id DESC) FILTER (WHERE o.kho_yeu_cau = 'H2'))[1] AS latest_status_h2
                FROM orders o
                WHERE o.tinh_trang_xu_ly NOT IN ('DA_NHAN_HANG', 'HUY')
                GROUP BY o.ma_vat_tu
            ),
            profile_flags AS (
                SELECT EXISTS(SELECT 1 FROM material_plant_profiles) AS has_plant_profiles
            )
            SELECT
                v.stt, v.ma_vat_tu, {tenExpr} AS ten_vat_tu, v.don_vi,
                v.ton_kho_h1, v.ton_kho_h2,
                COALESCE(mm.min_qty, 0::numeric(18,4)) AS min_qty,
                COALESCE(mm.max_qty, 0::numeric(18,4)) AS max_qty,
                COALESCE(oo.open_qty_all, 0::numeric(18,4)) AS open_qty_all,
                COALESCE(oo.open_qty_h1, 0::numeric(18,4)) AS open_qty_h1,
                COALESCE(oo.open_qty_h2, 0::numeric(18,4)) AS open_qty_h2,
                oo.latest_status_all,
                oo.latest_status_h1,
                oo.latest_status_h2,
                v.h1_vi_tri, v.h1_muc_dich, v.h1_nguoi_dat, v.h1_nhom, v.h1_phan_loai, v.h1_thoi_gian_nhap,
                v.h2_vi_tri, v.h2_muc_dich, v.h2_nguoi_dat, v.h2_nhom, v.h2_md, v.h2_phan_loai, v.h2_thoi_gian_nhap,
                {specExpr} AS dac_diem_ky_thuat,
                CASE WHEN pf.has_plant_profiles THEN COALESCE(p1.min_qty, 0::numeric(18,4)) ELSE COALESCE(mm.min_qty, 0::numeric(18,4)) END AS min_qty_h1,
                CASE WHEN pf.has_plant_profiles THEN COALESCE(p1.max_qty, 0::numeric(18,4)) ELSE COALESCE(mm.max_qty, 0::numeric(18,4)) END AS max_qty_h1,
                CASE WHEN pf.has_plant_profiles THEN COALESCE(p2.min_qty, 0::numeric(18,4)) ELSE COALESCE(mm.min_qty, 0::numeric(18,4)) END AS min_qty_h2,
                CASE WHEN pf.has_plant_profiles THEN COALESCE(p2.max_qty, 0::numeric(18,4)) ELSE COALESCE(mm.max_qty, 0::numeric(18,4)) END AS max_qty_h2
            FROM v_the_kho_tong v
            CROSS JOIN profile_flags pf
            LEFT JOIN material_min_max mm ON mm.ma_vat_tu = v.ma_vat_tu
            LEFT JOIN material_plant_profiles p1 ON p1.ma_vat_tu = v.ma_vat_tu AND p1.plant_code = 'H1'
            LEFT JOIN material_plant_profiles p2 ON p2.ma_vat_tu = v.ma_vat_tu AND p2.plant_code = 'H2'
            LEFT JOIN open_orders_agg oo ON oo.ma_vat_tu = v.ma_vat_tu
            {whereClause}
            ORDER BY v.stt ASC NULLS LAST, v.ma_vat_tu ASC
            LIMIT 100000;
            """;

        const string checkDemoSql = """
            SELECT (
                (SELECT COUNT(*) FROM import_batches) = 1
                AND EXISTS (SELECT 1 FROM import_batches WHERE file_name = 'DEMO_SPARE_H2_SAMPLE.xlsx')
            );
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, null, ct);

        bool isDemoSeedOnly = false;
        await using (var demoCmd = new NpgsqlCommand(checkDemoSql, conn))
        {
            object? res = await demoCmd.ExecuteScalarAsync(ct);
            isDemoSeedOnly = res is bool b && b;
        }

        var items = new List<TheKhoTongExportRowDto>();
        await using var cmd = new NpgsqlCommand(dataSql, conn);
        if (searchPattern is not null) cmd.Parameters.AddWithValue("q", searchPattern);

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            items.Add(new TheKhoTongExportRowDto(
                r.IsDBNull(0) ? null : r.GetInt32(0),
                r.GetString(1),
                r.GetString(2),
                r.GetString(3),
                r.GetDecimal(4),
                r.GetDecimal(5),
                r.GetDecimal(6),
                r.GetDecimal(7),
                r.GetDecimal(8),
                r.GetDecimal(9),
                r.GetDecimal(10),
                r.IsDBNull(11) ? null : r.GetString(11),
                r.IsDBNull(12) ? null : r.GetString(12),
                r.IsDBNull(13) ? null : r.GetString(13),
                r.IsDBNull(14) ? null : r.GetString(14),
                r.IsDBNull(15) ? null : r.GetString(15),
                r.IsDBNull(16) ? null : r.GetString(16),
                r.IsDBNull(17) ? null : r.GetString(17),
                r.IsDBNull(18) ? null : r.GetString(18),
                r.IsDBNull(19) ? null : r.GetFieldValue<DateTimeOffset>(19),
                r.IsDBNull(20) ? null : r.GetString(20),
                r.IsDBNull(21) ? null : r.GetString(21),
                r.IsDBNull(22) ? null : r.GetString(22),
                r.IsDBNull(23) ? null : r.GetString(23),
                r.IsDBNull(24) ? null : r.GetString(24),
                r.IsDBNull(25) ? null : r.GetString(25),
                r.IsDBNull(26) ? null : r.GetFieldValue<DateTimeOffset>(26),
                r.IsDBNull(27) ? null : r.GetString(27),
                r.GetDecimal(28),
                r.GetDecimal(29),
                r.GetDecimal(30),
                r.GetDecimal(31)));
        }

        return (items, isDemoSeedOnly);
    }

    public async Task<IReadOnlyList<SparePartOverviewItemDto>> GetAllBelowMinForExportAsync(
        string? q,
        string? workshop,
        CancellationToken ct = default,
        string? warehouse = null)
    {
        var (_, items) = await GetOverviewAsync(q, workshop, belowMinOnly: true, page: 1, pageSize: 200, ct, warehouse);
        if (items.Count < 200)
        {
            return items;
        }

        // If more than 200 below-min items exist, fetch all pages cleanly
        var all = new List<SparePartOverviewItemDto>(items);
        int page = 2;
        while (all.Count < 50000)
        {
            var (_, nextItems) = await GetOverviewAsync(q, workshop, belowMinOnly: true, page, pageSize: 200, ct, warehouse);
            if (nextItems.Count == 0) break;
            all.AddRange(nextItems);
            if (nextItems.Count < 200) break;
            page++;
        }

        return all;
    }

    public async Task<IReadOnlyList<PurchaseOrderExportRowDto>> GetPurchaseOrderBelowMinAsync(
        string plantCode,
        string? q = null,
        short? priority = null,
        CancellationToken ct = default)
    {
        string plant = ExcelReportExportEngine.NormalizePlantCode(plantCode);

        var where = new List<string> { "v.plant_code = @plant" };
        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    v.ma_vat_tu ILIKE @q
                    OR COALESCE(NULLIF(p.ten_vat_tu_rieng, ''), v.ten_vat_tu) ILIKE @q
                    OR COALESCE(NULLIF(p.dac_diem_ky_thuat_rieng, ''), v.dac_diem_ky_thuat, '') ILIKE @q
                    OR COALESCE(v.xuong_su_dung, '') ILIKE @q
                    OR COALESCE(v.muc_dich_su_dung, '') ILIKE @q
                )
                """);
        }
        if (priority is >= 1 and <= 3)
        {
            where.Add("v.muc_do_uu_tien = @priority");
        }

        string sql = $"""
            SELECT
                v.plant_code, v.stt, v.ma_vat_tu,
                COALESCE(NULLIF(p.ten_vat_tu_rieng, ''), v.ten_vat_tu) AS ten_vat_tu,
                COALESCE(NULLIF(p.dac_diem_ky_thuat_rieng, ''), v.dac_diem_ky_thuat) AS dac_diem_ky_thuat,
                v.don_vi,
                v.sl_thuc_te_chuyen, v.su_dung_2025, v.su_dung_2026,
                v.dang_mua_qty, v.ton_kho_h1, v.ton_kho_h2,
                v.min_qty, v.max_qty, v.sl_can_dat, v.muc_do_uu_tien,
                v.nguoi_yeu_cau, v.bo_phan_yeu_cau, v.xuong_su_dung,
                v.muc_dich_su_dung, v.purpose_category, v.ghi_chu
            FROM v_purchase_order_below_min v
            LEFT JOIN material_plant_profiles p
                   ON p.ma_vat_tu = v.ma_vat_tu AND p.plant_code = v.plant_code
            WHERE {string.Join(" AND ", where)}
            ORDER BY v.muc_do_uu_tien ASC, v.stt ASC NULLS LAST, v.ma_vat_tu ASC
            LIMIT 50000;
            """;

        var list = new List<PurchaseOrderExportRowDto>();
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, null, ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("plant", plant);
        if (!string.IsNullOrWhiteSpace(q))
        {
            cmd.Parameters.AddWithValue("q", $"%{q.Trim()}%");
        }
        if (priority is >= 1 and <= 3)
        {
            cmd.Parameters.AddWithValue("priority", priority.Value);
        }

        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(new PurchaseOrderExportRowDto(
                r.GetString(0),
                r.IsDBNull(1) ? null : r.GetInt32(1),
                r.GetString(2),
                r.GetString(3),
                r.IsDBNull(4) ? null : r.GetString(4),
                r.GetString(5),
                r.GetDecimal(6),
                r.GetDecimal(7),
                r.GetDecimal(8),
                r.GetDecimal(9),
                r.GetDecimal(10),
                r.GetDecimal(11),
                r.GetDecimal(12),
                r.GetDecimal(13),
                r.GetDecimal(14),
                r.GetInt16(15),
                r.IsDBNull(16) ? null : r.GetString(16),
                r.IsDBNull(17) ? null : r.GetString(17),
                r.IsDBNull(18) ? null : r.GetString(18),
                r.IsDBNull(19) ? null : r.GetString(19),
                r.IsDBNull(20) ? null : r.GetString(20),
                r.IsDBNull(21) ? null : r.GetString(21)));
        }

        return list;
    }

    public async Task<(int H1BelowMinCount, int H2BelowMinCount)> GetPurchaseOrderBelowMinCountsAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT
                COUNT(*) FILTER (WHERE plant_code = 'H1')::int AS h1_count,
                COUNT(*) FILTER (WHERE plant_code = 'H2')::int AS h2_count
            FROM v_purchase_order_below_min;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (await r.ReadAsync(ct))
        {
            return (r.GetInt32(0), r.GetInt32(1));
        }

        return (0, 0);
    }

    public async Task<MaterialDetailDto?> GetMaterialDetailAsync(string maVatTu, CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        return await LoadMaterialDetailOnConnectionAsync(conn, null, maVatTu.Trim(), ct);
    }

    public async Task<MaterialDetailDto> CreateMaterialAsync(
        CreateMaterialRequest req,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        string code = req.MaVatTu.Trim();
        decimal minQty = req.MinQty ?? 0m;
        decimal maxQty = req.MaxQty ?? minQty;
        decimal tonH1 = req.TonKhoH1 ?? 0m;
        decimal tonH2 = req.TonKhoH2 ?? 0m;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string insMatSql = """
            INSERT INTO materials (ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung)
            VALUES (@ma, @stt, @ten, @ddkt, @nsx, @dv, @ttb);
            """;

        await using (var cmd = new NpgsqlCommand(insMatSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.Add("stt", NpgsqlDbType.Integer).Value = (object?)req.Stt ?? DBNull.Value;
            cmd.Parameters.AddWithValue("ten", req.TenVatTu.Trim());
            cmd.Parameters.Add("ddkt", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.DacDiemKyThuat) ? DBNull.Value : req.DacDiemKyThuat.Trim();
            cmd.Parameters.Add("nsx", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.NhaSanXuat) ? DBNull.Value : req.NhaSanXuat.Trim();
            cmd.Parameters.AddWithValue("dv", req.DonVi.Trim());
            cmd.Parameters.Add("ttb", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(req.TongThietBiSuDung) ? DBNull.Value : req.TongThietBiSuDung.Trim();
            await cmd.ExecuteNonQueryAsync(ct);
        }

        const string insMinMaxSql = """
            INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by)
            VALUES (@ma, @min_qty, @max_qty, @updated_by_user_id, @updated_by);
            """;
        await using (var cmd = new NpgsqlCommand(insMinMaxSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("min_qty", minQty);
            cmd.Parameters.AddWithValue("max_qty", maxQty);
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        const string insH1Sql = """
            INSERT INTO warehouse_h1_stock (ma_vat_tu, ton_kho_h1, updated_by_user_id, updated_by)
            VALUES (@ma, @ton, @updated_by_user_id, @updated_by);
            """;
        await using (var cmd = new NpgsqlCommand(insH1Sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", tonH1);
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        const string insH2Sql = """
            INSERT INTO warehouse_h2_stock (ma_vat_tu, ton_kho_h2, updated_by_user_id, updated_by)
            VALUES (@ma, @ton, @updated_by_user_id, @updated_by);
            """;
        await using (var cmd = new NpgsqlCommand(insH2Sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", tonH2);
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        if (req.Usages is { Count: > 0 })
        {
            const string upsertUsageSql = """
                INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty, updated_at)
                VALUES (@ma, @ws, @tb, @tt, NOW())
                ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
                    thiet_bi_su_dung_qty = EXCLUDED.thiet_bi_su_dung_qty,
                    sl_thuc_te_qty = EXCLUDED.sl_thuc_te_qty,
                    updated_at = NOW();
                """;
            foreach (var usage in req.Usages)
            {
                await using var uCmd = new NpgsqlCommand(upsertUsageSql, conn, tx);
                uCmd.Parameters.AddWithValue("ma", code);
                uCmd.Parameters.AddWithValue("ws", NormalizeWorkshopCode(usage.WorkshopCode));
                uCmd.Parameters.AddWithValue("tb", usage.ThietBiSuDungQty);
                uCmd.Parameters.AddWithValue("tt", usage.SlThucTeQty);
                await uCmd.ExecuteNonQueryAsync(ct);
            }
        }

        MaterialDetailDto detail = (await LoadMaterialDetailOnConnectionAsync(conn, tx, code, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "materials", code, "CREATE_MATERIAL",
            null, detail, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return detail;
    }

    public async Task<MaterialDetailDto?> UpdateMaterialAsync(
        string maVatTu,
        UpdateMaterialRequest req,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        string code = maVatTu.Trim();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        MaterialDetailDto? before = await LoadMaterialDetailOnConnectionAsync(conn, tx, code, ct);
        if (before is null)
        {
            return null;
        }

        int? newStt = req.Stt ?? before.Stt;
        string newTen = req.TenVatTu?.Trim() ?? before.TenVatTu;
        string? newDdkt = req.DacDiemKyThuat is not null ? (string.IsNullOrWhiteSpace(req.DacDiemKyThuat) ? null : req.DacDiemKyThuat.Trim()) : before.DacDiemKyThuat;
        string? newNsx = req.NhaSanXuat is not null ? (string.IsNullOrWhiteSpace(req.NhaSanXuat) ? null : req.NhaSanXuat.Trim()) : before.NhaSanXuat;
        string newDv = req.DonVi?.Trim() ?? before.DonVi;
        string? newTtb = req.TongThietBiSuDung is not null ? (string.IsNullOrWhiteSpace(req.TongThietBiSuDung) ? null : req.TongThietBiSuDung.Trim()) : before.TongThietBiSuDung;

        const string updSql = """
            UPDATE materials
            SET stt = @stt,
                ten_vat_tu = @ten,
                dac_diem_ky_thuat = @ddkt,
                nha_san_xuat = @nsx,
                don_vi = @dv,
                tong_thiet_bi_su_dung = @ttb,
                updated_at = NOW()
            WHERE ma_vat_tu = @ma;
            """;

        await using (var cmd = new NpgsqlCommand(updSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.Add("stt", NpgsqlDbType.Integer).Value = (object?)newStt ?? DBNull.Value;
            cmd.Parameters.AddWithValue("ten", newTen);
            cmd.Parameters.Add("ddkt", NpgsqlDbType.Text).Value = (object?)newDdkt ?? DBNull.Value;
            cmd.Parameters.Add("nsx", NpgsqlDbType.Text).Value = (object?)newNsx ?? DBNull.Value;
            cmd.Parameters.AddWithValue("dv", newDv);
            cmd.Parameters.Add("ttb", NpgsqlDbType.Text).Value = (object?)newTtb ?? DBNull.Value;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        MaterialDetailDto after = (await LoadMaterialDetailOnConnectionAsync(conn, tx, code, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "materials", code, "UPDATE_MATERIAL",
            before, after, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    public async Task<MaterialDetailDto?> UpdateMaterialWorkshopsAsync(
        string maVatTu,
        IReadOnlyList<WorkshopUsageInput> usages,
        Guid actorUserId,
        CancellationToken ct = default)
    {
        string code = maVatTu.Trim();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        MaterialDetailDto? before = await LoadMaterialDetailOnConnectionAsync(conn, tx, code, ct);
        if (before is null)
        {
            return null;
        }

        const string upsertSql = """
            INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty, updated_at)
            VALUES (@ma, @ws, @tb, @tt, NOW())
            ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
                thiet_bi_su_dung_qty = EXCLUDED.thiet_bi_su_dung_qty,
                sl_thuc_te_qty = EXCLUDED.sl_thuc_te_qty,
                updated_at = NOW();
            """;

        foreach (var item in usages)
        {
            await using var cmd = new NpgsqlCommand(upsertSql, conn, tx);
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ws", NormalizeWorkshopCode(item.WorkshopCode));
            cmd.Parameters.AddWithValue("tb", item.ThietBiSuDungQty);
            cmd.Parameters.AddWithValue("tt", item.SlThucTeQty);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        MaterialDetailDto after = (await LoadMaterialDetailOnConnectionAsync(conn, tx, code, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "material_workshop_usage", code, "UPDATE_MATERIAL_WORKSHOPS",
            before.Usages, after.Usages, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    public async Task<MinMaxUpdateResponse?> UpdateMinMaxAsync(
        string maVatTu,
        decimal minQty,
        decimal maxQty,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        string code = maVatTu.Trim();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        SparePartOverviewItemDto? before = await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct);
        if (before is null)
        {
            return null;
        }

        const string upsertSql = """
            INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by, updated_at)
            VALUES (@ma, @min_qty, @max_qty, @updated_by_user_id, @updated_by, NOW())
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                min_qty = EXCLUDED.min_qty,
                max_qty = EXCLUDED.max_qty,
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW()
            RETURNING updated_at;
            """;

        DateTimeOffset updatedAt;
        await using (var cmd = new NpgsqlCommand(upsertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("min_qty", minQty);
            cmd.Parameters.AddWithValue("max_qty", maxQty);
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            updatedAt = (DateTimeOffset)(await cmd.ExecuteScalarAsync(ct))!;
        }

        SparePartOverviewItemDto after = (await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "material_min_max", code, "UPDATE_MIN_MAX",
            new { before.MinQty, before.MaxQty },
            new { after.MinQty, after.MaxQty },
            actorUserId, ct: ct);

        await tx.CommitAsync(ct);

        return new MinMaxUpdateResponse(
            code,
            after.MinQty,
            after.MaxQty,
            after.TonKhoH1,
            after.TonKhoH2,
            after.TongTonKho,
            after.ChenhLechMin,
            after.IsBelowMin,
            after.SuggestedOrderQty,
            actorUsername,
            updatedAt);
    }

    // ---------- Warehouse H1 / H2 Stock & NOI DUNG ----------

    public async Task<WarehouseStockUpdateResponse?> UpdateWarehouseH1StockAsync(
        string maVatTu,
        UpdateWarehouseH1Request req,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        string code = maVatTu.Trim();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        SparePartOverviewItemDto? beforeOverview = await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct);
        if (beforeOverview is null)
        {
            return null;
        }

        WarehouseH1ContentDto? beforeContent = await LoadH1ContentOnConnectionAsync(conn, tx, code, ct);

        decimal newTon = req.TonKhoH1 ?? beforeOverview.TonKhoH1;
        string? newViTri = req.ViTri is not null
            ? (string.IsNullOrWhiteSpace(req.ViTri) ? null : req.ViTri.Trim())
            : beforeContent?.ViTri;
        string? newPhanLoai = req.PhanLoai is not null
            ? (string.IsNullOrWhiteSpace(req.PhanLoai) ? null : req.PhanLoai.Trim())
            : beforeContent?.PhanLoai;

        const string upsertSql = """
            INSERT INTO warehouse_h1_stock (ma_vat_tu, ton_kho_h1, vi_tri, phan_loai, updated_by_user_id, updated_by, updated_at)
            VALUES (@ma, @ton, @vi_tri, @phan_loai, @updated_by_user_id, @updated_by, NOW())
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h1 = EXCLUDED.ton_kho_h1,
                vi_tri = EXCLUDED.vi_tri,
                phan_loai = EXCLUDED.phan_loai,
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW()
            RETURNING updated_at;
            """;

        DateTimeOffset updatedAt;
        await using (var cmd = new NpgsqlCommand(upsertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", newTon);
            cmd.Parameters.Add("vi_tri", NpgsqlDbType.Varchar).Value = (object?)newViTri ?? DBNull.Value;
            cmd.Parameters.Add("phan_loai", NpgsqlDbType.Varchar).Value = (object?)newPhanLoai ?? DBNull.Value;
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            updatedAt = (DateTimeOffset)(await cmd.ExecuteScalarAsync(ct))!;
        }

        SparePartOverviewItemDto afterOverview = (await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct))!;
        WarehouseH1ContentDto? afterContent = await LoadH1ContentOnConnectionAsync(conn, tx, code, ct);

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "HTMV1", "warehouse_h1_stock", code, "UPDATE_WAREHOUSE_H1_STOCK",
            new
            {
                ton_kho_h1 = beforeOverview.TonKhoH1,
                tong_ton_kho = beforeOverview.TongTonKho,
                vi_tri = beforeContent?.ViTri,
                phan_loai = beforeContent?.PhanLoai
            },
            new
            {
                ton_kho_h1 = afterOverview.TonKhoH1,
                tong_ton_kho = afterOverview.TongTonKho,
                is_below_min = afterOverview.IsBelowMin,
                vi_tri = afterContent?.ViTri,
                phan_loai = afterContent?.PhanLoai
            },
            actorUserId, req.Reason, ct);

        await tx.CommitAsync(ct);

        return new WarehouseStockUpdateResponse(
            code,
            afterOverview.TonKhoH1,
            afterOverview.TonKhoH2,
            afterOverview.TongTonKho,
            afterOverview.MinQty,
            afterOverview.ChenhLechMin,
            afterOverview.IsBelowMin,
            afterOverview.SuggestedOrderQty,
            afterContent?.ViTri,
            afterContent?.PhanLoai,
            null,
            afterContent?.MucDich,
            afterContent?.NguoiDat,
            afterContent?.Nhom,
            afterContent?.ThoiGianNhap,
            actorUsername,
            updatedAt);
    }

    public async Task<WarehouseStockUpdateResponse?> UpdateWarehouseH2StockAsync(
        string maVatTu,
        UpdateWarehouseH2Request req,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        string code = maVatTu.Trim();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        SparePartOverviewItemDto? beforeOverview = await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct);
        if (beforeOverview is null)
        {
            return null;
        }

        WarehouseH2ContentDto? beforeContent = await LoadH2ContentOnConnectionAsync(conn, tx, code, ct);

        decimal newTon = req.TonKhoH2 ?? beforeOverview.TonKhoH2;
        string? newViTri = req.ViTri is not null
            ? (string.IsNullOrWhiteSpace(req.ViTri) ? null : req.ViTri.Trim())
            : beforeContent?.ViTri;
        string? newMd = req.Md is not null
            ? (string.IsNullOrWhiteSpace(req.Md) ? null : req.Md.Trim())
            : beforeContent?.Md;
        string? newPhanLoai = req.PhanLoai is not null
            ? (string.IsNullOrWhiteSpace(req.PhanLoai) ? null : req.PhanLoai.Trim())
            : beforeContent?.PhanLoai;

        const string upsertSql = """
            INSERT INTO warehouse_h2_stock (ma_vat_tu, ton_kho_h2, vi_tri, md, phan_loai, updated_by_user_id, updated_by, updated_at)
            VALUES (@ma, @ton, @vi_tri, @md, @phan_loai, @updated_by_user_id, @updated_by, NOW())
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h2 = EXCLUDED.ton_kho_h2,
                vi_tri = EXCLUDED.vi_tri,
                md = EXCLUDED.md,
                phan_loai = EXCLUDED.phan_loai,
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW()
            RETURNING updated_at;
            """;

        DateTimeOffset updatedAt;
        await using (var cmd = new NpgsqlCommand(upsertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", newTon);
            cmd.Parameters.Add("vi_tri", NpgsqlDbType.Varchar).Value = (object?)newViTri ?? DBNull.Value;
            cmd.Parameters.Add("md", NpgsqlDbType.Varchar).Value = (object?)newMd ?? DBNull.Value;
            cmd.Parameters.Add("phan_loai", NpgsqlDbType.Varchar).Value = (object?)newPhanLoai ?? DBNull.Value;
            cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
            cmd.Parameters.AddWithValue("updated_by", actorUsername);
            updatedAt = (DateTimeOffset)(await cmd.ExecuteScalarAsync(ct))!;
        }

        SparePartOverviewItemDto afterOverview = (await LoadOverviewRowOnConnectionAsync(conn, tx, code, ct))!;
        WarehouseH2ContentDto? afterContent = await LoadH2ContentOnConnectionAsync(conn, tx, code, ct);

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "HTMV2", "warehouse_h2_stock", code, "UPDATE_WAREHOUSE_H2_STOCK",
            new
            {
                ton_kho_h2 = beforeOverview.TonKhoH2,
                tong_ton_kho = beforeOverview.TongTonKho,
                vi_tri = beforeContent?.ViTri,
                md = beforeContent?.Md,
                phan_loai = beforeContent?.PhanLoai
            },
            new
            {
                ton_kho_h2 = afterOverview.TonKhoH2,
                tong_ton_kho = afterOverview.TongTonKho,
                is_below_min = afterOverview.IsBelowMin,
                vi_tri = afterContent?.ViTri,
                md = afterContent?.Md,
                phan_loai = afterContent?.PhanLoai
            },
            actorUserId, req.Reason, ct);

        await tx.CommitAsync(ct);

        return new WarehouseStockUpdateResponse(
            code,
            afterOverview.TonKhoH1,
            afterOverview.TonKhoH2,
            afterOverview.TongTonKho,
            afterOverview.MinQty,
            afterOverview.ChenhLechMin,
            afterOverview.IsBelowMin,
            afterOverview.SuggestedOrderQty,
            afterContent?.ViTri,
            afterContent?.PhanLoai,
            afterContent?.Md,
            afterContent?.MucDich,
            afterContent?.NguoiDat,
            afterContent?.Nhom,
            afterContent?.ThoiGianNhap,
            actorUsername,
            updatedAt);
    }

    // ---------- Helpers ----------

    internal static string NormalizeWorkshopCode(string? workshopCode)
    {
        if (string.IsNullOrWhiteSpace(workshopCode)) return string.Empty;
        string upper = workshopCode.Trim().ToUpperInvariant();
        return upper is "ASS+QC" or "ASS/QC" or "ASS&QC" or "ASS & QC" or "ASS-QC" or "ASS_QC"
            ? "ASS"
            : upper;
    }

    internal static async Task<SparePartOverviewItemDto?> LoadOverviewRowOnConnectionAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                v.stt, v.ma_vat_tu, v.ten_vat_tu, v.dac_diem_ky_thuat, v.nha_san_xuat,
                v.tong_thiet_bi_su_dung, v.don_vi,
                v.thiet_bi_bs, v.thiet_bi_ps, v.thiet_bi_ass, v.thiet_bi_qc, v.thiet_bi_me,
                v.so_xuong_su_dung, v.danh_sach_xuong,
                v.thuc_te_bs, v.thuc_te_ps, v.thuc_te_ass, v.thuc_te_qc, v.thuc_te_me,
                v.tong_sl_thuc_te, v.min_qty, v.max_qty,
                v.ton_kho_h1, v.ton_kho_h2, v.tong_ton_kho,
                v.chenh_lech_min, v.is_below_min, v.suggested_order_qty
            FROM v_spare_parts_overview v
            WHERE v.ma_vat_tu = @ma
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("ma", maVatTu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? MapOverviewItem(r) : null;
    }

    private static async Task<WarehouseH1ContentDto?> LoadH1ContentOnConnectionAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        CancellationToken ct)
    {
        const string sql = """
            SELECT vi_tri, muc_dich, nguoi_dat, nhom, phan_loai, thoi_gian_nhap, last_order_id, updated_by, updated_at
            FROM warehouse_h1_stock
            WHERE ma_vat_tu = @ma
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("ma", maVatTu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct))
        {
            return null;
        }

        return new WarehouseH1ContentDto(
            r.IsDBNull(0) ? null : r.GetString(0),
            r.IsDBNull(1) ? null : r.GetString(1),
            r.IsDBNull(2) ? null : r.GetString(2),
            r.IsDBNull(3) ? null : r.GetString(3),
            r.IsDBNull(4) ? null : r.GetString(4),
            r.IsDBNull(5) ? null : r.GetFieldValue<DateTimeOffset>(5),
            r.IsDBNull(6) ? null : r.GetInt64(6),
            r.IsDBNull(7) ? null : r.GetString(7),
            r.IsDBNull(8) ? null : r.GetFieldValue<DateTimeOffset>(8));
    }

    private static async Task<WarehouseH2ContentDto?> LoadH2ContentOnConnectionAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        CancellationToken ct)
    {
        const string sql = """
            SELECT vi_tri, muc_dich, nguoi_dat, nhom, md, phan_loai, thoi_gian_nhap, last_order_id, updated_by, updated_at
            FROM warehouse_h2_stock
            WHERE ma_vat_tu = @ma
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("ma", maVatTu);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct))
        {
            return null;
        }

        return new WarehouseH2ContentDto(
            r.IsDBNull(0) ? null : r.GetString(0),
            r.IsDBNull(1) ? null : r.GetString(1),
            r.IsDBNull(2) ? null : r.GetString(2),
            r.IsDBNull(3) ? null : r.GetString(3),
            r.IsDBNull(4) ? null : r.GetString(4),
            r.IsDBNull(5) ? null : r.GetString(5),
            r.IsDBNull(6) ? null : r.GetFieldValue<DateTimeOffset>(6),
            r.IsDBNull(7) ? null : r.GetInt64(7),
            r.IsDBNull(8) ? null : r.GetString(8),
            r.IsDBNull(9) ? null : r.GetFieldValue<DateTimeOffset>(9));
    }

    private static async Task<MaterialDetailDto?> LoadMaterialDetailOnConnectionAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                v.stt, v.ma_vat_tu, v.ten_vat_tu, v.dac_diem_ky_thuat, v.nha_san_xuat,
                v.tong_thiet_bi_su_dung, v.don_vi,
                v.thiet_bi_bs, v.thiet_bi_ps, v.thiet_bi_ass, v.thiet_bi_qc, v.thiet_bi_me,
                v.so_xuong_su_dung, v.danh_sach_xuong,
                v.thuc_te_bs, v.thuc_te_ps, v.thuc_te_ass, v.thuc_te_qc, v.thuc_te_me,
                v.tong_sl_thuc_te, v.min_qty, v.max_qty,
                v.ton_kho_h1, v.ton_kho_h2, v.tong_ton_kho,
                v.chenh_lech_min, v.is_below_min, v.suggested_order_qty,
                m.created_at,
                GREATEST(
                    m.updated_at,
                    COALESCE((SELECT mm.updated_at FROM material_min_max mm WHERE mm.ma_vat_tu = m.ma_vat_tu), m.updated_at),
                    COALESCE((SELECT h1.updated_at FROM warehouse_h1_stock h1 WHERE h1.ma_vat_tu = m.ma_vat_tu), m.updated_at),
                    COALESCE((SELECT h2.updated_at FROM warehouse_h2_stock h2 WHERE h2.ma_vat_tu = m.ma_vat_tu), m.updated_at)
                ) AS effective_updated_at
            FROM v_spare_parts_overview v
            JOIN materials m ON m.ma_vat_tu = v.ma_vat_tu
            WHERE v.ma_vat_tu = @ma
            LIMIT 1;
            """;

        SparePartOverviewItemDto? ov = null;
        DateTimeOffset createdAt = default, updatedAt = default;
        await using (var cmd = new NpgsqlCommand(sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", maVatTu);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                ov = MapOverviewItem(r);
                createdAt = r.GetFieldValue<DateTimeOffset>(28);
                updatedAt = r.GetFieldValue<DateTimeOffset>(29);
            }
        }

        if (ov is null)
        {
            return null;
        }

        const string usageSql = """
            SELECT w.workshop_code, w.workshop_name,
                   COALESCE(u.thiet_bi_su_dung_qty, 0::numeric(18,4)),
                   COALESCE(u.sl_thuc_te_qty, 0::numeric(18,4)),
                   COALESCE(u.updated_at, NOW())
            FROM workshops w
            LEFT JOIN material_workshop_usage u
                   ON u.workshop_code = w.workshop_code AND u.ma_vat_tu = @ma
            WHERE w.is_active = TRUE OR u.id IS NOT NULL
            ORDER BY w.sort_order ASC, w.workshop_code ASC;
            """;

        var usages = new List<MaterialWorkshopUsageDto>();
        await using (var uCmd = new NpgsqlCommand(usageSql, conn, tx))
        {
            uCmd.Parameters.AddWithValue("ma", maVatTu);
            await using var r = await uCmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                usages.Add(new MaterialWorkshopUsageDto(
                    r.GetString(0),
                    r.GetString(1),
                    r.GetDecimal(2),
                    r.GetDecimal(3),
                    r.GetFieldValue<DateTimeOffset>(4)));
            }
        }

        WarehouseH1ContentDto? h1Content = await LoadH1ContentOnConnectionAsync(conn, tx, maVatTu, ct);
        WarehouseH2ContentDto? h2Content = await LoadH2ContentOnConnectionAsync(conn, tx, maVatTu, ct);
        IReadOnlyList<OrderDto> recentOrders = await OrderRepository.LoadRecentOrdersForMaterialAsync(conn, tx, maVatTu, 20, ct);

        return new MaterialDetailDto(
            ov.Stt, ov.MaVatTu, ov.TenVatTu, ov.DacDiemKyThuat, ov.NhaSanXuat, ov.TongThietBiSuDung, ov.DonVi,
            ov.ThietBiBs, ov.ThietBiPs, ov.ThietBiAss, ov.ThietBiQc, ov.ThietBiMe,
            ov.SoXuongSuDung, ov.DanhSachXuong,
            ov.ThucTeBs, ov.ThucTePs, ov.ThucTeAss, ov.ThucTeQc, ov.ThucTeMe, ov.TongSlThucTe,
            ov.MinQty, ov.MaxQty, ov.TonKhoH1, ov.TonKhoH2, ov.TongTonKho,
            ov.ChenhLechMin, ov.IsBelowMin, ov.SuggestedOrderQty,
            h1Content, h2Content, usages, recentOrders, createdAt, updatedAt);
    }

    private static SparePartOverviewItemDto MapOverviewItem(NpgsqlDataReader r, bool includeExtendedCols = false) =>
        new(
            r.IsDBNull(0) ? null : r.GetInt32(0),
            r.GetString(1),
            r.GetString(2),
            r.IsDBNull(3) ? null : r.GetString(3),
            r.IsDBNull(4) ? null : r.GetString(4),
            r.IsDBNull(5) ? null : r.GetString(5),
            r.GetString(6),
            r.GetDecimal(7),
            r.GetDecimal(8),
            r.GetDecimal(9),
            r.GetDecimal(10),
            r.GetDecimal(11),
            r.GetInt32(12),
            r.IsDBNull(13) ? null : r.GetString(13),
            r.GetDecimal(14),
            r.GetDecimal(15),
            r.GetDecimal(16),
            r.GetDecimal(17),
            r.GetDecimal(18),
            r.GetDecimal(19),
            r.GetDecimal(20),
            r.GetDecimal(21),
            r.GetDecimal(22),
            r.GetDecimal(23),
            r.GetDecimal(24),
            r.GetDecimal(25),
            r.GetBoolean(26),
            r.GetDecimal(27),
            includeExtendedCols && !r.IsDBNull(28) ? r.GetFieldValue<DateTimeOffset>(28) : null,
            includeExtendedCols && !r.IsDBNull(29) && r.GetBoolean(29),
            includeExtendedCols && !r.IsDBNull(30) && r.GetBoolean(30),
            includeExtendedCols && r.FieldCount > 31 && !r.IsDBNull(31) ? r.GetDecimal(31) : 0m,
            includeExtendedCols && r.FieldCount > 32 && !r.IsDBNull(32) ? r.GetDecimal(32) : 0m);
}
