using System.Globalization;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class OrderRepository(IDbConnectionFactory dbFactory)
{
    public async Task<(int Total, IReadOnlyList<OrderDto> Items)> GetOrdersAsync(
        string? orderType,
        string? tinhTrangXuLy,
        string? khoYeuCau,
        short? mucDoUuTien,
        string? q,
        bool mine,
        Guid callerUserId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 200);
        int offset = (safePage - 1) * safeSize;

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        if (!string.IsNullOrWhiteSpace(orderType))
        {
            where.Add("UPPER(o.order_type) = UPPER(@order_type)");
            parameters.Add(("order_type", orderType.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(tinhTrangXuLy))
        {
            where.Add("UPPER(o.tinh_trang_xu_ly) = UPPER(@status)");
            parameters.Add(("status", tinhTrangXuLy.Trim()));
        }

        if (!string.IsNullOrWhiteSpace(khoYeuCau))
        {
            where.Add("UPPER(o.kho_yeu_cau) = UPPER(@kho)");
            parameters.Add(("kho", khoYeuCau.Trim()));
        }

        if (mucDoUuTien.HasValue)
        {
            where.Add("o.muc_do_uu_tien = @priority");
            parameters.Add(("priority", mucDoUuTien.Value));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    o.ma_vat_tu ILIKE @q
                    OR m.ten_vat_tu ILIKE @q
                    OR COALESCE(o.muc_dich_su_dung, '') ILIKE @q
                    OR COALESCE(o.thong_tin_can_sua, '') ILIKE @q
                    OR COALESCE(o.nguoi_dat, '') ILIKE @q
                    OR COALESCE(o.xuong_yeu_cau, '') ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        if (mine)
        {
            where.Add("o.nguoi_dat_user_id = @caller_uid");
            parameters.Add(("caller_uid", callerUserId));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string countSql = $"""
            SELECT COUNT(*)::int
            FROM orders o
            JOIN materials m ON m.ma_vat_tu = o.ma_vat_tu
            {whereClause};
            """;

        string dataSql = $"""
            SELECT
                o.order_id, o.order_type, o.ma_vat_tu, m.ten_vat_tu, m.don_vi, o.kho_yeu_cau,
                o.current_stock_snapshot, o.min_qty_snapshot, o.sl_can_dat,
                o.muc_do_uu_tien, o.muc_dich_su_dung, o.thong_tin_can_sua, o.ngay_can,
                o.nguoi_dat_user_id, o.nguoi_dat, o.xuong_yeu_cau,
                o.tinh_trang_xu_ly, o.ngay_nhan, o.created_at, o.updated_at
            FROM orders o
            JOIN materials m ON m.ma_vat_tu = o.ma_vat_tu
            {whereClause}
            ORDER BY o.created_at DESC, o.order_id DESC
            LIMIT @limit OFFSET @offset;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            foreach (var (name, val) in parameters) cntCmd.Parameters.AddWithValue(name, val);
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<OrderDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(MapOrder(r));
            }
        }

        return (total, items);
    }

    public async Task<OrderDto?> CreateOrderAsync(
        CreateOrderRequest req,
        string resolvedOrderType,
        short priority,
        DateOnly? ngayCan,
        Guid actorUserId,
        string actorDisplayName,
        CancellationToken ct = default)
    {
        string code = req.MaVatTu.Trim();
        string kho = req.KhoYeuCau.Trim().ToUpperInvariant();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        SparePartOverviewItemDto? ov = await SparePartsRepository.LoadOverviewRowOnConnectionAsync(conn, tx, code, ct);
        if (ov is null)
        {
            return null;
        }

        decimal slCanDat = req.SlCanDat
            ?? SparePartsRuleEngine.ComputeSuggestedOrderQty(ov.TonKhoH1, ov.TonKhoH2, ov.MinQty);

        if (slCanDat <= 0m)
        {
            throw new BusinessRuleException(
                400,
                ErrorCodes.ErrValidation,
                "Vật tư hiện không dưới Min hoặc số lượng cần đặt (sl_can_dat) phải lớn hơn 0.");
        }

        const string insertSql = """
            INSERT INTO orders (
                order_type, ma_vat_tu, kho_yeu_cau, current_stock_snapshot, min_qty_snapshot,
                sl_can_dat, muc_do_uu_tien, muc_dich_su_dung, thong_tin_can_sua, ngay_can,
                nguoi_dat_user_id, nguoi_dat, xuong_yeu_cau, tinh_trang_xu_ly
            ) VALUES (
                @order_type, @ma, @kho, @stock_snap, @min_snap,
                @sl, @priority, @muc_dich, @thong_tin, @ngay_can,
                @uid, @nguoi_dat, @xuong, 'DA_LEN_DON'
            )
            RETURNING order_id;
            """;

        long orderId;
        await using (var cmd = new NpgsqlCommand(insertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("order_type", resolvedOrderType);
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("kho", kho);
            cmd.Parameters.AddWithValue("stock_snap", ov.TongTonKho);
            cmd.Parameters.AddWithValue("min_snap", ov.MinQty);
            cmd.Parameters.AddWithValue("sl", slCanDat);
            cmd.Parameters.AddWithValue("priority", priority);
            cmd.Parameters.Add("muc_dich", NpgsqlDbType.Text).Value =
                string.IsNullOrWhiteSpace(req.MucDichSuDung) ? DBNull.Value : req.MucDichSuDung.Trim();
            cmd.Parameters.Add("thong_tin", NpgsqlDbType.Text).Value =
                string.IsNullOrWhiteSpace(req.ThongTinCanSua) ? DBNull.Value : req.ThongTinCanSua.Trim();
            cmd.Parameters.Add("ngay_can", NpgsqlDbType.Date).Value =
                ngayCan.HasValue ? ngayCan.Value : DBNull.Value;
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("nguoi_dat", actorDisplayName);
            cmd.Parameters.Add("xuong", NpgsqlDbType.Text).Value =
                string.IsNullOrWhiteSpace(req.XuongYeuCau) ? DBNull.Value : req.XuongYeuCau.Trim();
            orderId = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        }

        OrderDto created = (await LoadOrderByIdAsync(conn, tx, orderId, ct))!;

        string plantCode = kho == "H1" ? "HTMV1" : "HTMV2";
        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, plantCode, "orders", orderId.ToString(), "CREATE_ORDER",
            null, created, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<ScanBelowMinResponse> ScanBelowMinAsync(
        string khoYeuCau,
        short priority,
        Guid actorUserId,
        string actorDisplayName,
        CancellationToken ct = default)
    {
        string kho = khoYeuCau.Trim().ToUpperInvariant();

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Single set-based CTE: bypasses heavy workshop aggregation in v_spare_parts_overview
        // and eliminates 2N sequential EXISTS + INSERT round-trips inside the transaction.
        const string scanAndInsertSql = """
            WITH below_min_candidates AS (
                SELECT
                    m.stt,
                    m.ma_vat_tu,
                    (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4)))::numeric(18,4) AS tong_ton_kho,
                    COALESCE(mm.min_qty, 0::numeric(18,4))::numeric(18,4) AS min_qty,
                    GREATEST(
                        0::numeric(18,4),
                        COALESCE(mm.min_qty, 0::numeric(18,4))
                            - (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4)))
                    )::numeric(18,4) AS suggested_order_qty
                FROM materials m
                INNER JOIN material_min_max mm ON mm.ma_vat_tu = m.ma_vat_tu
                LEFT JOIN warehouse_h1_stock h1 ON h1.ma_vat_tu = m.ma_vat_tu
                LEFT JOIN warehouse_h2_stock h2 ON h2.ma_vat_tu = m.ma_vat_tu
                WHERE mm.min_qty > 0
                  AND (COALESCE(h1.ton_kho_h1, 0::numeric(18,4)) + COALESCE(h2.ton_kho_h2, 0::numeric(18,4))) < mm.min_qty
            ),
            inserted AS (
                INSERT INTO orders (
                    order_type, ma_vat_tu, kho_yeu_cau, current_stock_snapshot, min_qty_snapshot,
                    sl_can_dat, muc_do_uu_tien, muc_dich_su_dung, ngay_can,
                    nguoi_dat_user_id, nguoi_dat, tinh_trang_xu_ly
                )
                SELECT
                    'BELOW_MIN',
                    c.ma_vat_tu,
                    @kho,
                    c.tong_ton_kho,
                    c.min_qty,
                    c.suggested_order_qty,
                    @priority,
                    @muc_dich,
                    NULL,
                    @uid,
                    @nguoi_dat,
                    'DA_LEN_DON'
                FROM below_min_candidates c
                WHERE c.suggested_order_qty > 0
                  AND NOT EXISTS (
                      SELECT 1
                      FROM orders o
                      WHERE o.ma_vat_tu = c.ma_vat_tu
                        AND o.kho_yeu_cau = @kho
                        AND o.tinh_trang_xu_ly NOT IN ('DA_NHAN_HANG', 'HUY')
                  )
                ORDER BY c.stt ASC NULLS LAST, c.ma_vat_tu ASC
                RETURNING 1
            )
            SELECT
                (SELECT COUNT(*)::int FROM inserted) AS created_count,
                (SELECT COUNT(*)::int FROM below_min_candidates WHERE suggested_order_qty > 0) AS total_candidates;
            """;

        int createdCount = 0;
        int totalCandidates = 0;
        await using (var cmd = new NpgsqlCommand(scanAndInsertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("kho", kho);
            cmd.Parameters.AddWithValue("priority", priority);
            cmd.Parameters.AddWithValue("muc_dich", "Cảnh báo tự động tồn kho dưới Min");
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("nguoi_dat", actorDisplayName);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            if (await r.ReadAsync(ct))
            {
                createdCount = r.GetInt32(0);
                totalCandidates = r.GetInt32(1);
            }
        }

        int skippedCount = Math.Max(0, totalCandidates - createdCount);
        var result = new ScanBelowMinResponse(createdCount, skippedCount, kho);

        string plantCode = kho == "H1" ? "HTMV1" : "HTMV2";
        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, plantCode, "orders", $"SCAN_{kho}", "SCAN_BELOW_MIN_ORDERS",
            null, result, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<OrderDto?> UpdateOrderAsync(
        long orderId,
        UpdateOrderRequest req,
        DateOnly? parsedNgayCan,
        Guid actorUserId,
        string actorRole,
        string actorPlantScope,
        CancellationToken ct = default)
    {
        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        OrderDto? before = await LoadOrderByIdAsync(conn, tx, orderId, ct);
        if (before is null)
        {
            return null;
        }

        string newKho = req.KhoYeuCau?.Trim().ToUpperInvariant() ?? before.KhoYeuCau;
        string newStatus = req.TinhTrangXuLy?.Trim().ToUpperInvariant() ?? before.TinhTrangXuLy;

        if (!RbacPolicy.IsAdminOrManager(actorRole))
        {
            if (RbacPolicy.IsEngineer(actorRole))
            {
                if (before.NguoiDatUserId != actorUserId)
                {
                    throw new BusinessRuleException(
                        403,
                        ErrorCodes.ErrForbidden,
                        "Kỹ sư chỉ được phép chỉnh sửa đơn đặt hàng do chính mình tạo.");
                }

                if (!string.Equals(before.TinhTrangXuLy, OrderStatuses.DaLenDon, StringComparison.OrdinalIgnoreCase))
                {
                    throw new BusinessRuleException(
                        403,
                        ErrorCodes.ErrForbidden,
                        "Kỹ sư chỉ được phép chỉnh sửa đơn khi đang ở trạng thái DA_LEN_DON.");
                }

                if (req.TinhTrangXuLy is not null
                    && !string.Equals(newStatus, OrderStatuses.DaLenDon, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(newStatus, OrderStatuses.Huy, StringComparison.OrdinalIgnoreCase))
                {
                    throw new BusinessRuleException(
                        403,
                        ErrorCodes.ErrForbidden,
                        "Kỹ sư không được phép tự chuyển đơn sang trạng thái xử lý kho hoặc DA_NHAN_HANG.");
                }
            }
            else
            {
                if (!RbacPolicy.CanProcessOrderForWarehouse(actorRole, actorPlantScope, before.KhoYeuCau)
                    || !RbacPolicy.CanProcessOrderForWarehouse(actorRole, actorPlantScope, newKho))
                {
                    throw new BusinessRuleException(
                        403,
                        ErrorCodes.ErrForbidden,
                        $"Tài khoản thuộc nhà máy {actorPlantScope} không có quyền xử lý đơn của Kho {before.KhoYeuCau}/{newKho}.");
                }
            }
        }

        DateOnly? newNgayCan;
        if (req.NgayCan is not null)
        {
            newNgayCan = parsedNgayCan;
        }
        else if (!string.IsNullOrWhiteSpace(before.NgayCan)
            && DateOnly.TryParseExact(before.NgayCan, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly existingDate))
        {
            newNgayCan = existingDate;
        }
        else
        {
            newNgayCan = null;
        }

        var ngayCanCheck = SparePartsRuleEngine.ValidateNgayCanForOrderType(before.OrderType, newNgayCan);
        if (!ngayCanCheck.IsValid)
        {
            throw new BusinessRuleException(400, ngayCanCheck.ErrorCode!, ngayCanCheck.Message!);
        }

        decimal newSl = req.SlCanDat ?? before.SlCanDat;
        short newPriority = req.MucDoUuTien ?? before.MucDoUuTien;
        string? newMucDich = req.MucDichSuDung is not null
            ? (string.IsNullOrWhiteSpace(req.MucDichSuDung) ? null : req.MucDichSuDung.Trim())
            : before.MucDichSuDung;
        string? newThongTin = req.ThongTinCanSua is not null
            ? (string.IsNullOrWhiteSpace(req.ThongTinCanSua) ? null : req.ThongTinCanSua.Trim())
            : before.ThongTinCanSua;
        string? newXuong = req.XuongYeuCau is not null
            ? (string.IsNullOrWhiteSpace(req.XuongYeuCau) ? null : req.XuongYeuCau.Trim())
            : before.XuongYeuCau;

        // DB triggers (trg_orders_sync_ngay_nhan & trg_orders_sync_to_warehouse)
        // automatically populate ngay_nhan and sync stock + 4 warehouse columns when status becomes DA_NHAN_HANG.
        const string updSql = """
            UPDATE orders
            SET kho_yeu_cau = @kho,
                sl_can_dat = @sl,
                muc_do_uu_tien = @priority,
                muc_dich_su_dung = @muc_dich,
                thong_tin_can_sua = @thong_tin,
                ngay_can = @ngay_can,
                xuong_yeu_cau = @xuong,
                tinh_trang_xu_ly = @status,
                updated_at = NOW()
            WHERE order_id = @id;
            """;

        await using (var cmd = new NpgsqlCommand(updSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("id", orderId);
            cmd.Parameters.AddWithValue("kho", newKho);
            cmd.Parameters.AddWithValue("sl", newSl);
            cmd.Parameters.AddWithValue("priority", newPriority);
            cmd.Parameters.Add("muc_dich", NpgsqlDbType.Text).Value = (object?)newMucDich ?? DBNull.Value;
            cmd.Parameters.Add("thong_tin", NpgsqlDbType.Text).Value = (object?)newThongTin ?? DBNull.Value;
            cmd.Parameters.Add("ngay_can", NpgsqlDbType.Date).Value = newNgayCan.HasValue ? newNgayCan.Value : DBNull.Value;
            cmd.Parameters.Add("xuong", NpgsqlDbType.Text).Value = (object?)newXuong ?? DBNull.Value;
            cmd.Parameters.AddWithValue("status", newStatus);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        OrderDto after = (await LoadOrderByIdAsync(conn, tx, orderId, ct))!;

        string plantCode = after.KhoYeuCau == "H1" ? "HTMV1" : "HTMV2";
        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, plantCode, "orders", orderId.ToString(), "UPDATE_ORDER",
            before, after, actorUserId, ct: ct);

        await tx.CommitAsync(ct);
        return after;
    }

    internal static async Task<IReadOnlyList<OrderDto>> LoadRecentOrdersForMaterialAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        string maVatTu,
        int limit,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                o.order_id, o.order_type, o.ma_vat_tu, m.ten_vat_tu, m.don_vi, o.kho_yeu_cau,
                o.current_stock_snapshot, o.min_qty_snapshot, o.sl_can_dat,
                o.muc_do_uu_tien, o.muc_dich_su_dung, o.thong_tin_can_sua, o.ngay_can,
                o.nguoi_dat_user_id, o.nguoi_dat, o.xuong_yeu_cau,
                o.tinh_trang_xu_ly, o.ngay_nhan, o.created_at, o.updated_at
            FROM orders o
            JOIN materials m ON m.ma_vat_tu = o.ma_vat_tu
            WHERE o.ma_vat_tu = @ma
            ORDER BY o.created_at DESC, o.order_id DESC
            LIMIT @limit;
            """;

        var list = new List<OrderDto>();
        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("ma", maVatTu);
        cmd.Parameters.AddWithValue("limit", limit);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            list.Add(MapOrder(r));
        }
        return list;
    }

    private static async Task<OrderDto?> LoadOrderByIdAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        long orderId,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                o.order_id, o.order_type, o.ma_vat_tu, m.ten_vat_tu, m.don_vi, o.kho_yeu_cau,
                o.current_stock_snapshot, o.min_qty_snapshot, o.sl_can_dat,
                o.muc_do_uu_tien, o.muc_dich_su_dung, o.thong_tin_can_sua, o.ngay_can,
                o.nguoi_dat_user_id, o.nguoi_dat, o.xuong_yeu_cau,
                o.tinh_trang_xu_ly, o.ngay_nhan, o.created_at, o.updated_at
            FROM orders o
            JOIN materials m ON m.ma_vat_tu = o.ma_vat_tu
            WHERE o.order_id = @id
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("id", orderId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? MapOrder(r) : null;
    }

    internal static OrderDto MapOrder(NpgsqlDataReader r) =>
        new(
            r.GetInt64(0),
            r.GetString(1),
            r.GetString(2),
            r.GetString(3),
            r.GetString(4),
            r.GetString(5),
            r.IsDBNull(6) ? null : r.GetDecimal(6),
            r.IsDBNull(7) ? null : r.GetDecimal(7),
            r.GetDecimal(8),
            r.GetInt16(9),
            r.IsDBNull(10) ? null : r.GetString(10),
            r.IsDBNull(11) ? null : r.GetString(11),
            r.IsDBNull(12) ? null : r.GetFieldValue<DateOnly>(12).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            r.IsDBNull(13) ? null : r.GetGuid(13),
            r.IsDBNull(14) ? null : r.GetString(14),
            r.IsDBNull(15) ? null : r.GetString(15),
            r.GetString(16),
            r.IsDBNull(17) ? null : r.GetFieldValue<DateTimeOffset>(17),
            r.GetFieldValue<DateTimeOffset>(18),
            r.GetFieldValue<DateTimeOffset>(19));
}
