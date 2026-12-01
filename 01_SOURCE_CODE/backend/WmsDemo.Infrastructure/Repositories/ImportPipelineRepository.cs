using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Core.Engine;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class ImportPipelineRepository(IDbConnectionFactory dbFactory)
{
    private const int ChunkSize = 4000;
    private const int SimulationSampleLimit = 200;

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    private const string TruncateCoreDataSql = """
        TRUNCATE TABLE
            orders,
            warehouse_h1_stock,
            warehouse_h2_stock,
            material_plant_profiles,
            material_min_max,
            material_workshop_usage,
            duplicate_material_queue,
            pending_code_materials,
            import_batches,
            materials
        RESTART IDENTITY CASCADE;
        """;

    /// <summary>
    /// Runs a strictly read-only dry-run simulation of an Excel import without writing anything to the database.
    /// </summary>
    public async Task<ImportSimulationResponse> SimulateImportAsync(
        ImportPreviewResponse preview,
        IReadOnlyList<ParsedExcelRow> rows,
        bool resetBeforeImport,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(preview);
        ArgumentNullException.ThrowIfNull(rows);

        var existingMaterials = new Dictionary<string, ExistingMaterialSnapshot>(StringComparer.OrdinalIgnoreCase);

        if (!resetBeforeImport)
        {
            await using var conn = await dbFactory.OpenConnectionAsync(ct);
            const string existingSql = "SELECT ma_vat_tu, ten_vat_tu, don_vi, nha_san_xuat FROM materials;";
            await using var exCmd = new NpgsqlCommand(existingSql, conn);
            await using var r = await exCmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                string code = r.GetString(0);
                var snap = new ExistingMaterialSnapshot(
                    code,
                    r.GetString(1),
                    r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetString(3));
                existingMaterials[code] = snap;

                string normCode = ExcelImportPipelineEngine.NormalizeCode(code);
                if (normCode.Length > 0 && !existingMaterials.ContainsKey(normCode))
                {
                    existingMaterials[normCode] = snap;
                }
            }
        }

        ImportClassificationResult classification = ExcelImportPipelineEngine.Classify(
            rows, existingMaterials, preview.DetectedSourceType);

        var allWarnings = new List<string>(preview.Warnings.Count + classification.Warnings.Count);
        allWarnings.AddRange(preview.Warnings);
        allWarnings.AddRange(classification.Warnings);

        int cleanNewCount = classification.CleanNewRows.Count;
        int autoUpdateCount = classification.AutoUpdateRows.Count;
        int duplicateInFileCount = classification.DuplicateRows.Count(d =>
            string.Equals(d.ConflictType, DuplicateConflictTypes.DUPLICATE_IN_FILE, StringComparison.OrdinalIgnoreCase));
        int conflictWithDbCount = classification.DuplicateRows.Count(d =>
            string.Equals(d.ConflictType, DuplicateConflictTypes.CONFLICT_WITH_DB, StringComparison.OrdinalIgnoreCase));
        int pendingCodeCount = classification.PendingCodeRows.Count;
        int totalRows = cleanNewCount + autoUpdateCount + classification.DuplicateRows.Count + pendingCodeCount;

        var sampleCleanNew = classification.CleanNewRows
            .Take(SimulationSampleLimit)
            .Select(row => ToSimulationRowDto(
                row,
                category: "CLEAN_NEW",
                detailNote: "Mã mới hợp lệ — sẽ được thêm mới vào danh mục vật tư.",
                existing: null))
            .ToList();

        var sampleAutoUpdate = classification.AutoUpdateRows
            .Take(SimulationSampleLimit)
            .Select(row =>
            {
                ExistingMaterialSnapshot? existing = LookupExistingMaterial(
                    existingMaterials,
                    row.NormalizedMaVatTu ?? row.RawMaVatTu);
                return ToSimulationRowDto(
                    row,
                    category: "AUTO_UPDATE",
                    detailNote: "Khớp thông tin cơ bản với DB — tự động cập nhật tồn kho / định mức.",
                    existing: existing);
            })
            .ToList();

        var sampleDuplicates = classification.DuplicateRows
            .Take(SimulationSampleLimit)
            .Select(item =>
            {
                bool isConflictWithDb = string.Equals(
                    item.ConflictType,
                    DuplicateConflictTypes.CONFLICT_WITH_DB,
                    StringComparison.OrdinalIgnoreCase);

                ExistingMaterialSnapshot? existing = isConflictWithDb
                    ? LookupExistingMaterial(
                        existingMaterials,
                        item.ExistingMaVatTu ?? item.Row.NormalizedMaVatTu ?? item.Row.RawMaVatTu)
                    : LookupExistingMaterial(existingMaterials, item.ExistingMaVatTu);

                return ToSimulationRowDto(
                    item.Row,
                    category: item.ConflictType,
                    detailNote: BuildDuplicateDetailNote(item, existing),
                    existing: isConflictWithDb ? existing : null);
            })
            .ToList();

        var samplePendingCodes = classification.PendingCodeRows
            .Take(SimulationSampleLimit)
            .Select(item => ToSimulationRowDto(
                item.Row,
                category: item.IssueType,
                detailNote: BuildPendingCodeDetailNote(item.IssueType),
                existing: null))
            .ToList();

        bool canApprove = preview.CanProceedToReview
            && (cleanNewCount + autoUpdateCount + classification.DuplicateRows.Count + pendingCodeCount) > 0;

        return new ImportSimulationResponse(
            PreviewToken: preview.PreviewToken,
            FileName: preview.FileName,
            DetectedSourceType: preview.DetectedSourceType,
            SheetName: preview.SheetName,
            TrackingStatus: preview.TrackingStatus,
            CanApprove: canApprove,
            MissingRequiredFields: preview.MissingRequiredFields ?? [],
            LowConfidenceFields: preview.LowConfidenceFields ?? [],
            DetectedColumns: preview.DetectedColumns,
            AllExcelColumns: preview.AllExcelColumns ?? [],
            UnmappedHeaders: preview.UnmappedHeaders,
            Warnings: allWarnings,
            TotalRows: totalRows,
            CleanNewCount: cleanNewCount,
            AutoUpdateCount: autoUpdateCount,
            DuplicateInFileCount: duplicateInFileCount,
            ConflictWithDbCount: conflictWithDbCount,
            PendingCodeCount: pendingCodeCount,
            SampleCleanNew: sampleCleanNew,
            SampleAutoUpdate: sampleAutoUpdate,
            SampleDuplicates: sampleDuplicates,
            SamplePendingCodes: samplePendingCodes);
    }

    private static ImportSimulationRowDto ToSimulationRowDto(
        ParsedExcelRow row,
        string category,
        string? detailNote,
        ExistingMaterialSnapshot? existing)
        => new(
            SourceRowNumber: row.SourceRowNumber,
            RawMaVatTu: row.RawMaVatTu,
            NormalizedMaVatTu: row.NormalizedMaVatTu,
            TenVatTu: row.TenVatTu,
            DonVi: row.DonVi,
            NhaSanXuat: row.NhaSanXuat,
            TonKhoH1: row.TonKhoH1,
            TonKhoH2: row.TonKhoH2,
            MinQty: row.MinQty,
            MaxQty: row.MaxQty,
            Category: category,
            DetailNote: detailNote,
            ExistingMaterial: existing,
            DacDiemKyThuat: row.DacDiemKyThuat,
            TongThietBiSuDung: row.TongThietBiSuDung,
            WorkshopSummary: FormatWorkshopSummary(row.WorkshopUsages),
            H1ViTri: row.H1ViTri,
            H2ViTri: row.H2ViTri);

    private static string? FormatWorkshopSummary(Dictionary<string, (decimal Allocated, decimal Actual)>? usages)
    {
        if (usages is null || usages.Count == 0)
        {
            return null;
        }

        string[] order = ["BS", "PS", "ASS", "QC", "ME", "ES"];
        var parts = new List<string>(order.Length);
        foreach (string code in order)
        {
            if (usages.TryGetValue(code, out var qty) && (qty.Allocated > 0 || qty.Actual > 0))
            {
                parts.Add($"{code}: {qty.Allocated:0.##}/{qty.Actual:0.##}");
            }
        }

        return parts.Count > 0 ? string.Join(" • ", parts) : null;
    }

    private static ExistingMaterialSnapshot? LookupExistingMaterial(
        Dictionary<string, ExistingMaterialSnapshot> existingMaterials,
        string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        if (existingMaterials.TryGetValue(code, out ExistingMaterialSnapshot? direct))
        {
            return direct;
        }

        string norm = ExcelImportPipelineEngine.NormalizeCode(code);
        return norm.Length > 0 && existingMaterials.TryGetValue(norm, out ExistingMaterialSnapshot? normalized)
            ? normalized
            : null;
    }

    private static string BuildDuplicateDetailNote(
        ClassifiedDuplicateRow item,
        ExistingMaterialSnapshot? existing)
    {
        if (string.Equals(item.ConflictType, DuplicateConflictTypes.DUPLICATE_IN_FILE, StringComparison.OrdinalIgnoreCase))
        {
            return existing is not null
                ? "Trùng mã lặp lại nhiều dòng trong cùng file Excel (mã này cũng đã tồn tại trong DB) — sẽ đưa vào Hàng chờ Trùng lặp."
                : "Trùng mã lặp lại nhiều dòng trong cùng file Excel — sẽ đưa vào Hàng chờ Trùng lặp.";
        }

        if (string.Equals(item.ConflictType, DuplicateConflictTypes.CONFLICT_WITH_DB, StringComparison.OrdinalIgnoreCase))
        {
            if (existing is null)
            {
                return "Xung đột dữ liệu với bản ghi hiện có trong DB.";
            }

            ParsedExcelRow row = item.Row;
            var diffs = new List<string>();

            if (!string.IsNullOrWhiteSpace(row.TenVatTu) && !string.IsNullOrWhiteSpace(existing.TenVatTu)
                && !string.Equals(
                    ExcelImportPipelineEngine.NormalizeCode(row.TenVatTu),
                    ExcelImportPipelineEngine.NormalizeCode(existing.TenVatTu),
                    StringComparison.OrdinalIgnoreCase))
            {
                diffs.Add($"Tên vật tư (Excel: '{row.TenVatTu.Trim()}' ≠ DB: '{existing.TenVatTu.Trim()}')");
            }

            if (!string.IsNullOrWhiteSpace(row.DonVi) && !string.IsNullOrWhiteSpace(existing.DonVi)
                && !string.Equals(
                    ExcelImportPipelineEngine.NormalizeCode(row.DonVi),
                    ExcelImportPipelineEngine.NormalizeCode(existing.DonVi),
                    StringComparison.OrdinalIgnoreCase))
            {
                diffs.Add($"Đơn vị (Excel: '{row.DonVi.Trim()}' ≠ DB: '{existing.DonVi.Trim()}')");
            }

            if (!string.IsNullOrWhiteSpace(row.NhaSanXuat) && !string.IsNullOrWhiteSpace(existing.NhaSanXuat)
                && !string.Equals(
                    ExcelImportPipelineEngine.NormalizeCode(row.NhaSanXuat),
                    ExcelImportPipelineEngine.NormalizeCode(existing.NhaSanXuat),
                    StringComparison.OrdinalIgnoreCase))
            {
                diffs.Add($"Nhà sản xuất (Excel: '{row.NhaSanXuat.Trim()}' ≠ DB: '{existing.NhaSanXuat.Trim()}')");
            }

            return diffs.Count > 0
                ? $"Xung đột với DB — Khác biệt: {string.Join("; ", diffs)}"
                : "Xung đột dữ liệu với bản ghi hiện có trong DB.";
        }

        return $"Cần rà soát trùng lặp ({item.ConflictType}).";
    }

    private static string BuildPendingCodeDetailNote(string issueType) => issueType switch
    {
        PendingCodeIssueTypes.PLACEHOLDER_CODE => "Mã mới / Chưa cấp mã",
        PendingCodeIssueTypes.EMPTY_CODE => "Ô mã trống",
        PendingCodeIssueTypes.AMBIGUOUS_CODE => "Mã mơ hồ nhiều lựa chọn",
        _ => "Mã vật tư chưa chuẩn — cần rà soát cấp mã chính thức"
    };

    public async Task<ImportExecuteResponse> ExecuteImportAsync(
        string fileName,
        string sourceType,
        string sheetName,
        IReadOnlyList<DetectedColumnMapping> detectedColumns,
        IReadOnlyList<ParsedExcelRow> parsedRows,
        IReadOnlyList<string> parserWarnings,
        bool resetBeforeImport,
        Guid actorUserId,
        string actorUsername,
        string actorFullName,
        Stopwatch stopwatch,
        CancellationToken ct = default)
    {
        string normalizedSourceType = ImportSourceTypes.All.Contains(sourceType)
            ? sourceType.Trim().ToUpperInvariant()
            : ImportSourceTypes.SPARE_PARTS;

        string actorDisplay = string.IsNullOrWhiteSpace(actorFullName) ? actorUsername : actorFullName;
        string mappingJson = JsonSerializer.Serialize(
            detectedColumns.ToDictionary(c => c.FieldKey, c => c.HeaderText, StringComparer.OrdinalIgnoreCase),
            JsonOptions);

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        await PendingMinMaxRepository.EnsureSchemaOnConnectionAsync(conn, tx, ct);

        if (resetBeforeImport)
        {
            await using (var truncCmd = new NpgsqlCommand(TruncateCoreDataSql, conn, tx))
            {
                await truncCmd.ExecuteNonQueryAsync(ct);
            }

            await AuditLogService.WriteOnConnectionAsync(
                conn, tx, "ALL", "materials", "CORE_DATA_RESET", "RESET_CORE_DATA_BEFORE_IMPORT",
                null,
                new { file_name = fileName, source_type = normalizedSourceType, reset_at = DateTimeOffset.UtcNow },
                actorUserId,
                $"Reset toàn bộ dữ liệu lõi trước khi import file '{fileName}'",
                ct);
        }

        // 1. Load existing materials in 1 single query
        var existingMaterials = new Dictionary<string, ExistingMaterialSnapshot>(StringComparer.OrdinalIgnoreCase);
        const string existingSql = "SELECT ma_vat_tu, ten_vat_tu, don_vi, nha_san_xuat FROM materials;";
        await using (var exCmd = new NpgsqlCommand(existingSql, conn, tx))
        await using (var r = await exCmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                string code = r.GetString(0);
                var snap = new ExistingMaterialSnapshot(
                    code,
                    r.GetString(1),
                    r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetString(3));
                existingMaterials[code] = snap;
            }
        }

        // Load valid workshop codes once so workshop FK never fails
        var validWorkshops = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var wsCmd = new NpgsqlCommand("SELECT workshop_code FROM workshops;", conn, tx))
        await using (var r = await wsCmd.ExecuteReaderAsync(ct))
        {
            while (await r.ReadAsync(ct))
            {
                validWorkshops.Add(r.GetString(0));
            }
        }

        // 2. Run classification engine
        ImportClassificationResult classified = ExcelImportPipelineEngine.Classify(
            parsedRows, existingMaterials, normalizedSourceType);

        var allWarnings = new List<string>(parserWarnings.Count + classified.Warnings.Count);
        allWarnings.AddRange(parserWarnings);
        allWarnings.AddRange(classified.Warnings);

        int cleanCount = classified.CleanNewRows.Count;
        int autoUpdateCount = classified.AutoUpdateRows.Count;
        int duplicateCount = classified.DuplicateRows.Count;
        int pendingCount = classified.PendingCodeRows.Count;
        int totalRows = cleanCount + autoUpdateCount + duplicateCount + pendingCount;
        string batchStatus = (duplicateCount + pendingCount) > 0 ? "PENDING_REVIEW" : "COMPLETED";

        // 3. Create import_batches record
        const string insertBatchSql = """
            INSERT INTO import_batches (
                source_type, file_name, sheet_name, detected_mapping_json,
                total_rows, clean_rows, auto_updated_rows, duplicate_rows, pending_code_rows,
                status, imported_by_user_id, imported_by
            ) VALUES (
                @source_type, @file_name, @sheet_name, @mapping_json,
                @total_rows, @clean_rows, @auto_updated_rows, @duplicate_rows, @pending_code_rows,
                @status, @actor_id, @actor_name
            )
            RETURNING batch_id;
            """;

        long batchId;
        await using (var bCmd = new NpgsqlCommand(insertBatchSql, conn, tx))
        {
            bCmd.Parameters.AddWithValue("source_type", normalizedSourceType);
            bCmd.Parameters.AddWithValue("file_name", fileName);
            bCmd.Parameters.Add("sheet_name", NpgsqlDbType.Text).Value = string.IsNullOrWhiteSpace(sheetName) ? DBNull.Value : sheetName;
            bCmd.Parameters.Add("mapping_json", NpgsqlDbType.Jsonb).Value = mappingJson;
            bCmd.Parameters.AddWithValue("total_rows", totalRows);
            bCmd.Parameters.AddWithValue("clean_rows", cleanCount);
            bCmd.Parameters.AddWithValue("auto_updated_rows", autoUpdateCount);
            bCmd.Parameters.AddWithValue("duplicate_rows", duplicateCount);
            bCmd.Parameters.AddWithValue("pending_code_rows", pendingCount);
            bCmd.Parameters.AddWithValue("status", batchStatus);
            bCmd.Parameters.AddWithValue("actor_id", actorUserId);
            bCmd.Parameters.Add("actor_name", NpgsqlDbType.Varchar).Value = Truncate(actorDisplay, 100) ?? actorUsername;
            batchId = Convert.ToInt64(await bCmd.ExecuteScalarAsync(ct));
        }

        // 4. High-speed Bulk Upsert via UNNEST for CleanNewRows + AutoUpdateRows
        var upsertMap = new Dictionary<string, ParsedExcelRow>(cleanCount + autoUpdateCount, StringComparer.OrdinalIgnoreCase);
        foreach (ParsedExcelRow row in classified.CleanNewRows)
        {
            string code = Truncate(row.NormalizedMaVatTu ?? ExcelImportPipelineEngine.NormalizeCode(row.RawMaVatTu ?? string.Empty), 64)!;
            if (!string.IsNullOrWhiteSpace(code))
            {
                upsertMap[code] = row with { NormalizedMaVatTu = code };
            }
        }
        foreach (ParsedExcelRow row in classified.AutoUpdateRows)
        {
            string code = Truncate(row.NormalizedMaVatTu ?? ExcelImportPipelineEngine.NormalizeCode(row.RawMaVatTu ?? string.Empty), 64)!;
            if (!string.IsNullOrWhiteSpace(code))
            {
                // Preserve exact casing of existing PK in materials
                if (existingMaterials.TryGetValue(code, out ExistingMaterialSnapshot? snap))
                {
                    code = snap.MaVatTu;
                }
                upsertMap[code] = row with { NormalizedMaVatTu = code };
            }
        }

        string? targetSparePlant = SmartExcelHeaderTracker.DetectSpareTargetPlant(
            normalizedSourceType,
            fileName,
            sheetName,
            detectedColumns.Select(c => c.FieldKey));

        List<ParsedExcelRow> upsertList = upsertMap.Values.ToList();

        // Mục 10: Đối với file Spare có cột Min/Max, các vật tư kho quên KHÔNG điền Min hoặc Max (ô trống, KHÔNG phải số 0)
        // sẽ đẩy sang hàng đợi Bổ sung Min/Max; xử lý xong mới đẩy lưu vào bộ nhớ dữ liệu.
        bool fileHasMinMaxColumns = detectedColumns.Any(c =>
            string.Equals(c.FieldKey, "min_qty", StringComparison.OrdinalIgnoreCase)
            || string.Equals(c.FieldKey, "max_qty", StringComparison.OrdinalIgnoreCase));

        var missingMinMaxRows = new List<ParsedExcelRow>();
        if (targetSparePlant is "H1" or "H2" && fileHasMinMaxColumns)
        {
            var readyToUpsert = new List<ParsedExcelRow>(upsertList.Count);
            foreach (ParsedExcelRow row in upsertList)
            {
                bool hasExplicitMin = row.MinQty.HasValue; // 0m vẫn là đã điền!
                bool hasExplicitMax = row.MaxQty.HasValue; // 0m vẫn là đã điền!
                if (!hasExplicitMin || !hasExplicitMax)
                {
                    missingMinMaxRows.Add(row);
                    // Nếu mã đã có sẵn trong DB (vd: từ Thẻ kho tổng hoặc kho kia), vẫn giữ nó trong DB nhưng không ghi đè Min/Max;
                    // nếu là mã hoàn toàn mới thì giữ ở hàng đợi chờ điền Min/Max xong mới đẩy vào bộ nhớ!
                    if (existingMaterials.ContainsKey(row.NormalizedMaVatTu!))
                    {
                        readyToUpsert.Add(row);
                    }
                }
                else
                {
                    readyToUpsert.Add(row);
                }
            }
            upsertList = readyToUpsert;
        }

        if (upsertList.Count > 0)
        {
            bool preserveExistingMasterMetadata = normalizedSourceType is ImportSourceTypes.THE_KHO_TONG
                or ImportSourceTypes.THE_KHO_H1
                or ImportSourceTypes.THE_KHO_H2;
            await BulkUpsertMaterialsAndStockAsync(
                conn, tx, upsertList, validWorkshops, targetSparePlant,
                preserveExistingMasterMetadata, actorUserId, actorUsername, ct);
        }

        if (missingMinMaxRows.Count > 0 && targetSparePlant is "H1" or "H2")
        {
            await PendingMinMaxRepository.UpsertMissingMinMaxRowsOnTxAsync(
                conn, tx, batchId, targetSparePlant, missingMinMaxRows, ct);
            allWarnings.Add(
                $"Đã chuyển {missingMinMaxRows.Count} vật tư chưa điền Min/Max (ô trống) sang mục 'Bổ sung Min/Max' để kho hoàn thiện trước khi lưu.");
        }

        // 5. Bulk insert DuplicateRows -> duplicate_material_queue
        if (classified.DuplicateRows.Count > 0)
        {
            await BulkInsertDuplicateQueueAsync(conn, tx, batchId, classified.DuplicateRows, existingMaterials, ct);
        }

        // 6. Bulk insert PendingCodeRows -> pending_code_materials
        if (classified.PendingCodeRows.Count > 0)
        {
            await BulkInsertPendingCodesAsync(conn, tx, batchId, classified.PendingCodeRows, ct);
        }

        stopwatch.Stop();
        long durationMs = stopwatch.ElapsedMilliseconds;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, "ALL", "import_batches", batchId.ToString(CultureInfo.InvariantCulture), "IMPORT_EXCEL_EXECUTE",
            null,
            new
            {
                batch_id = batchId,
                file_name = fileName,
                source_type = normalizedSourceType,
                sheet_name = sheetName,
                reset_before_import = resetBeforeImport,
                total_rows = totalRows,
                clean_rows = cleanCount,
                auto_updated_rows = autoUpdateCount,
                duplicate_rows = duplicateCount,
                pending_code_rows = pendingCount,
                status = batchStatus,
                duration_ms = durationMs
            },
            actorUserId,
            $"Import Excel '{fileName}' ({normalizedSourceType})",
            ct);

        await tx.CommitAsync(ct);

        return new ImportExecuteResponse(
            BatchId: batchId,
            FileName: fileName,
            SourceType: normalizedSourceType,
            SheetName: sheetName,
            Status: batchStatus,
            TotalRows: totalRows,
            CleanRows: cleanCount,
            AutoUpdatedRows: autoUpdateCount,
            DuplicateRows: duplicateCount,
            PendingCodeRows: pendingCount,
            DurationMs: durationMs,
            Warnings: allWarnings);
    }

    public async Task<(int Total, IReadOnlyList<ImportBatchDto> Items)> GetImportBatchesAsync(
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        int safePage = Math.Max(1, page);
        int safeSize = Math.Clamp(pageSize, 1, 100);
        int offset = (safePage - 1) * safeSize;

        const string countSql = "SELECT COUNT(*)::int FROM import_batches;";
        const string dataSql = """
            SELECT
                batch_id, source_type, file_name, sheet_name,
                total_rows, clean_rows, auto_updated_rows, duplicate_rows, pending_code_rows,
                status, imported_by, created_at
            FROM import_batches
            ORDER BY created_at DESC, batch_id DESC
            LIMIT @limit OFFSET @offset;
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        int total;
        await using (var cntCmd = new NpgsqlCommand(countSql, conn))
        {
            total = Convert.ToInt32(await cntCmd.ExecuteScalarAsync(ct));
        }

        var items = new List<ImportBatchDto>();
        await using (var cmd = new NpgsqlCommand(dataSql, conn))
        {
            cmd.Parameters.AddWithValue("limit", safeSize);
            cmd.Parameters.AddWithValue("offset", offset);

            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                items.Add(new ImportBatchDto(
                    r.GetInt64(0),
                    r.GetString(1),
                    r.GetString(2),
                    r.IsDBNull(3) ? null : r.GetString(3),
                    r.GetInt32(4),
                    r.GetInt32(5),
                    r.GetInt32(6),
                    r.GetInt32(7),
                    r.GetInt32(8),
                    r.GetString(9),
                    r.IsDBNull(10) ? null : r.GetString(10),
                    r.GetFieldValue<DateTimeOffset>(11)));
            }
        }

        return (total, items);
    }

    // ---------- Bulk Upsert & Shared DB Helpers ----------

    private static async Task BulkUpsertMaterialsAndStockAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        List<ParsedExcelRow> rows,
        HashSet<string> validWorkshops,
        string? targetSparePlant,
        bool preserveExistingMasterMetadata,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct)
    {
        string updatedBy = Truncate(actorUsername, 64) ?? "system";

        for (int start = 0; start < rows.Count; start += ChunkSize)
        {
            int count = Math.Min(ChunkSize, rows.Count - start);
            var chunk = rows.GetRange(start, count);

            var maArr = new string[count];
            var sttArr = new int?[count];
            var tenArr = new string[count];
            var ddktArr = new string?[count];
            var nsxArr = new string?[count];
            var dvArr = new string[count];
            var ttbArr = new string?[count];

            var minArr = new decimal?[count];
            var maxArr = new decimal?[count];

            var h1TonArr = new decimal?[count];
            var h1ViTriArr = new string?[count];
            var h1MucDichArr = new string?[count];
            var h1NguoiDatArr = new string?[count];
            var h1NhomArr = new string?[count];
            var h1PhanLoaiArr = new string?[count];
            var h1TgNhapArr = new DateTimeOffset?[count];

            var h2TonArr = new decimal?[count];
            var h2ViTriArr = new string?[count];
            var h2MucDichArr = new string?[count];
            var h2NguoiDatArr = new string?[count];
            var h2NhomArr = new string?[count];
            var h2MdArr = new string?[count];
            var h2PhanLoaiArr = new string?[count];
            var h2TgNhapArr = new DateTimeOffset?[count];

            var wsMaList = new List<string>();
            var wsCodeList = new List<string>();
            var wsTbList = new List<decimal>();
            var wsTtList = new List<decimal>();

            for (int i = 0; i < count; i++)
            {
                ParsedExcelRow r = chunk[i];
                string code = Truncate(r.NormalizedMaVatTu!, 64)!;
                maArr[i] = code;
                sttArr[i] = r.Stt;
                tenArr[i] = string.IsNullOrWhiteSpace(r.TenVatTu) ? code : r.TenVatTu.Trim();
                ddktArr[i] = NullIfBlank(r.DacDiemKyThuat);
                nsxArr[i] = NullIfBlank(r.NhaSanXuat);
                dvArr[i] = Truncate(string.IsNullOrWhiteSpace(r.DonVi) ? "Cái" : r.DonVi.Trim(), 32)!;
                ttbArr[i] = NullIfBlank(r.TongThietBiSuDung);

                decimal? minQ = r.MinQty.HasValue ? Math.Max(0m, decimal.Round(r.MinQty.Value, 4)) : null;
                decimal? maxQ = r.MaxQty.HasValue ? Math.Max(0m, decimal.Round(r.MaxQty.Value, 4)) : null;
                if (minQ.HasValue && maxQ.HasValue && maxQ.Value < minQ.Value)
                {
                    maxQ = minQ.Value;
                }
                minArr[i] = minQ;
                maxArr[i] = maxQ;

                h1TonArr[i] = r.TonKhoH1.HasValue ? Math.Max(0m, decimal.Round(r.TonKhoH1.Value, 4)) : null;
                h1ViTriArr[i] = Truncate(NullIfBlank(r.H1ViTri), 100);
                h1MucDichArr[i] = NullIfBlank(r.H1MucDich);
                h1NguoiDatArr[i] = Truncate(NullIfBlank(r.H1NguoiDat), 100);
                h1NhomArr[i] = Truncate(NullIfBlank(r.H1Nhom), 100);
                h1PhanLoaiArr[i] = Truncate(NullIfBlank(r.H1PhanLoai), 50);
                h1TgNhapArr[i] = r.H1ThoiGianNhap;

                h2TonArr[i] = r.TonKhoH2.HasValue ? Math.Max(0m, decimal.Round(r.TonKhoH2.Value, 4)) : null;
                h2ViTriArr[i] = Truncate(NullIfBlank(r.H2ViTri), 100);
                h2MucDichArr[i] = NullIfBlank(r.H2MucDich);
                h2NguoiDatArr[i] = Truncate(NullIfBlank(r.H2NguoiDat), 100);
                h2NhomArr[i] = Truncate(NullIfBlank(r.H2Nhom), 100);
                h2MdArr[i] = Truncate(NullIfBlank(r.H2Md), 50);
                h2PhanLoaiArr[i] = Truncate(NullIfBlank(r.H2PhanLoai), 50);
                h2TgNhapArr[i] = r.H2ThoiGianNhap;

                if (r.WorkshopUsages is { Count: > 0 })
                {
                    foreach (var (wsKey, (allocated, actual)) in r.WorkshopUsages)
                    {
                        string wsCode = wsKey.Trim().ToUpperInvariant();
                        if (!validWorkshops.Contains(wsCode))
                        {
                            continue;
                        }
                        decimal safeTb = Math.Max(0m, decimal.Round(allocated, 4));
                        decimal safeTt = Math.Clamp(decimal.Round(actual, 4), 0m, safeTb);
                        wsMaList.Add(code);
                        wsCodeList.Add(wsCode);
                        wsTbList.Add(safeTb);
                        wsTtList.Add(safeTt);
                    }
                }
            }

            // 1. UPSERT materials (when importing Thẻ kho stock cards, keep master TenVT/TSKT/NSX/DVT intact for existing codes)
            string upsertMatSql = preserveExistingMasterMetadata
                ? """
                  INSERT INTO materials (
                      ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung, updated_at
                  )
                  SELECT t.ma, t.stt, t.ten, t.ddkt, t.nsx, t.dv, t.ttb, NOW()
                  FROM UNNEST(@ma, @stt, @ten, @ddkt, @nsx, @dv, @ttb)
                       AS t(ma, stt, ten, ddkt, nsx, dv, ttb)
                  ON CONFLICT (ma_vat_tu) DO UPDATE SET
                      stt = COALESCE(materials.stt, EXCLUDED.stt),
                      ten_vat_tu = COALESCE(NULLIF(materials.ten_vat_tu, ''), EXCLUDED.ten_vat_tu),
                      dac_diem_ky_thuat = COALESCE(NULLIF(materials.dac_diem_ky_thuat, ''), EXCLUDED.dac_diem_ky_thuat),
                      nha_san_xuat = COALESCE(NULLIF(materials.nha_san_xuat, ''), EXCLUDED.nha_san_xuat),
                      don_vi = COALESCE(NULLIF(materials.don_vi, ''), EXCLUDED.don_vi),
                      tong_thiet_bi_su_dung = COALESCE(NULLIF(materials.tong_thiet_bi_su_dung, ''), EXCLUDED.tong_thiet_bi_su_dung),
                      updated_at = NOW();
                  """
                : """
                  INSERT INTO materials (
                      ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung, updated_at
                  )
                  SELECT t.ma, t.stt, t.ten, t.ddkt, t.nsx, t.dv, t.ttb, NOW()
                  FROM UNNEST(@ma, @stt, @ten, @ddkt, @nsx, @dv, @ttb)
                       AS t(ma, stt, ten, ddkt, nsx, dv, ttb)
                  ON CONFLICT (ma_vat_tu) DO UPDATE SET
                      stt = COALESCE(EXCLUDED.stt, materials.stt),
                      ten_vat_tu = COALESCE(NULLIF(EXCLUDED.ten_vat_tu, ''), materials.ten_vat_tu),
                      dac_diem_ky_thuat = CASE
                          WHEN NULLIF(EXCLUDED.dac_diem_ky_thuat, '') IS NULL THEN materials.dac_diem_ky_thuat
                          WHEN NULLIF(materials.dac_diem_ky_thuat, '') IS NULL THEN EXCLUDED.dac_diem_ky_thuat
                          WHEN LENGTH(EXCLUDED.dac_diem_ky_thuat) >= LENGTH(materials.dac_diem_ky_thuat) THEN EXCLUDED.dac_diem_ky_thuat
                          ELSE materials.dac_diem_ky_thuat
                      END,
                      nha_san_xuat = COALESCE(NULLIF(EXCLUDED.nha_san_xuat, ''), materials.nha_san_xuat),
                      don_vi = COALESCE(NULLIF(EXCLUDED.don_vi, ''), materials.don_vi),
                      tong_thiet_bi_su_dung = COALESCE(NULLIF(EXCLUDED.tong_thiet_bi_su_dung, ''), materials.tong_thiet_bi_su_dung),
                      updated_at = NOW();
                  """;
            await using (var cmd = new NpgsqlCommand(upsertMatSql, conn, tx))
            {
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.Add("stt", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = sttArr;
                cmd.Parameters.Add("ten", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = tenArr;
                cmd.Parameters.Add("ddkt", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = ddktArr;
                cmd.Parameters.Add("nsx", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = nsxArr;
                cmd.Parameters.Add("dv", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = dvArr;
                cmd.Parameters.Add("ttb", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = ttbArr;
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 2. Ensure base rows in material_min_max, warehouse_h1_stock, warehouse_h2_stock
            const string ensureChildRowsSql = """
                INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by)
                SELECT ma, 0::numeric(18,4), 0::numeric(18,4), @updated_by_user_id, @updated_by
                FROM UNNEST(@ma) AS ma
                ON CONFLICT (ma_vat_tu) DO NOTHING;

                INSERT INTO warehouse_h1_stock (ma_vat_tu, ton_kho_h1, updated_by_user_id, updated_by)
                SELECT ma, 0::numeric(18,4), @updated_by_user_id, @updated_by
                FROM UNNEST(@ma) AS ma
                ON CONFLICT (ma_vat_tu) DO NOTHING;

                INSERT INTO warehouse_h2_stock (ma_vat_tu, ton_kho_h2, updated_by_user_id, updated_by)
                SELECT ma, 0::numeric(18,4), @updated_by_user_id, @updated_by
                FROM UNNEST(@ma) AS ma
                ON CONFLICT (ma_vat_tu) DO NOTHING;
                """;
            await using (var cmd = new NpgsqlCommand(ensureChildRowsSql, conn, tx))
            {
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
                cmd.Parameters.AddWithValue("updated_by", updatedBy);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 3. UPDATE material_min_max (only where imported file has min or max, preserving max_qty >= min_qty)
            const string updateMinMaxSql = """
                UPDATE material_min_max mm
                SET min_qty = COALESCE(t.min_q, mm.min_qty),
                    max_qty = GREATEST(
                        COALESCE(t.min_q, mm.min_qty),
                        COALESCE(t.max_q, mm.max_qty)
                    ),
                    updated_by_user_id = @updated_by_user_id,
                    updated_by = @updated_by,
                    updated_at = NOW()
                FROM UNNEST(@ma, @min_q, @max_q) AS t(ma, min_q, max_q)
                WHERE mm.ma_vat_tu = t.ma
                  AND (t.min_q IS NOT NULL OR t.max_q IS NOT NULL);
                """;
            await using (var cmd = new NpgsqlCommand(updateMinMaxSql, conn, tx))
            {
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.Add("min_q", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = minArr;
                cmd.Parameters.Add("max_q", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = maxArr;
                cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
                cmd.Parameters.AddWithValue("updated_by", updatedBy);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 4. UPDATE warehouse_h1_stock (never overwrites existing vi_tri/phan_loai/etc. with NULL/empty)
            const string updateH1Sql = """
                UPDATE warehouse_h1_stock w
                SET ton_kho_h1         = COALESCE(t.ton, w.ton_kho_h1),
                    vi_tri             = COALESCE(NULLIF(t.vi_tri, ''), w.vi_tri),
                    muc_dich           = COALESCE(NULLIF(t.muc_dich, ''), w.muc_dich),
                    nguoi_dat          = COALESCE(NULLIF(t.nguoi_dat, ''), w.nguoi_dat),
                    nhom               = COALESCE(NULLIF(t.nhom, ''), w.nhom),
                    phan_loai          = COALESCE(NULLIF(t.phan_loai, ''), w.phan_loai),
                    thoi_gian_nhap     = COALESCE(t.tg_nhap, w.thoi_gian_nhap),
                    updated_by_user_id = @updated_by_user_id,
                    updated_by         = @updated_by,
                    updated_at         = NOW()
                FROM UNNEST(@ma, @ton, @vi_tri, @muc_dich, @nguoi_dat, @nhom, @phan_loai, @tg_nhap)
                     AS t(ma, ton, vi_tri, muc_dich, nguoi_dat, nhom, phan_loai, tg_nhap)
                WHERE w.ma_vat_tu = t.ma
                  AND (
                      t.ton IS NOT NULL
                      OR t.vi_tri IS NOT NULL
                      OR t.muc_dich IS NOT NULL
                      OR t.nguoi_dat IS NOT NULL
                      OR t.nhom IS NOT NULL
                      OR t.phan_loai IS NOT NULL
                      OR t.tg_nhap IS NOT NULL
                  );
                """;
            await using (var cmd = new NpgsqlCommand(updateH1Sql, conn, tx))
            {
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.Add("ton", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = h1TonArr;
                cmd.Parameters.Add("vi_tri", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h1ViTriArr;
                cmd.Parameters.Add("muc_dich", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = h1MucDichArr;
                cmd.Parameters.Add("nguoi_dat", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h1NguoiDatArr;
                cmd.Parameters.Add("nhom", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h1NhomArr;
                cmd.Parameters.Add("phan_loai", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h1PhanLoaiArr;
                cmd.Parameters.Add("tg_nhap", NpgsqlDbType.Array | NpgsqlDbType.TimestampTz).Value = h1TgNhapArr;
                cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
                cmd.Parameters.AddWithValue("updated_by", updatedBy);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 5. UPDATE warehouse_h2_stock (never overwrites existing vi_tri/md/phan_loai/etc. with NULL/empty)
            const string updateH2Sql = """
                UPDATE warehouse_h2_stock w
                SET ton_kho_h2         = COALESCE(t.ton, w.ton_kho_h2),
                    vi_tri             = COALESCE(NULLIF(t.vi_tri, ''), w.vi_tri),
                    muc_dich           = COALESCE(NULLIF(t.muc_dich, ''), w.muc_dich),
                    nguoi_dat          = COALESCE(NULLIF(t.nguoi_dat, ''), w.nguoi_dat),
                    nhom               = COALESCE(NULLIF(t.nhom, ''), w.nhom),
                    md                 = COALESCE(NULLIF(t.md, ''), w.md),
                    phan_loai          = COALESCE(NULLIF(t.phan_loai, ''), w.phan_loai),
                    thoi_gian_nhap     = COALESCE(t.tg_nhap, w.thoi_gian_nhap),
                    updated_by_user_id = @updated_by_user_id,
                    updated_by         = @updated_by,
                    updated_at         = NOW()
                FROM UNNEST(@ma, @ton, @vi_tri, @muc_dich, @nguoi_dat, @nhom, @md, @phan_loai, @tg_nhap)
                     AS t(ma, ton, vi_tri, muc_dich, nguoi_dat, nhom, md, phan_loai, tg_nhap)
                WHERE w.ma_vat_tu = t.ma
                  AND (
                      t.ton IS NOT NULL
                      OR t.vi_tri IS NOT NULL
                      OR t.muc_dich IS NOT NULL
                      OR t.nguoi_dat IS NOT NULL
                      OR t.nhom IS NOT NULL
                      OR t.md IS NOT NULL
                      OR t.phan_loai IS NOT NULL
                      OR t.tg_nhap IS NOT NULL
                  );
                """;
            await using (var cmd = new NpgsqlCommand(updateH2Sql, conn, tx))
            {
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.Add("ton", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = h2TonArr;
                cmd.Parameters.Add("vi_tri", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h2ViTriArr;
                cmd.Parameters.Add("muc_dich", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = h2MucDichArr;
                cmd.Parameters.Add("nguoi_dat", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h2NguoiDatArr;
                cmd.Parameters.Add("nhom", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h2NhomArr;
                cmd.Parameters.Add("md", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h2MdArr;
                cmd.Parameters.Add("phan_loai", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = h2PhanLoaiArr;
                cmd.Parameters.Add("tg_nhap", NpgsqlDbType.Array | NpgsqlDbType.TimestampTz).Value = h2TgNhapArr;
                cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
                cmd.Parameters.AddWithValue("updated_by", updatedBy);
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 6. Bulk UPSERT material_workshop_usage
            if (wsMaList.Count > 0)
            {
                const string upsertUsageSql = """
                    INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty, updated_at)
                    SELECT t.ma, t.ws, t.tb, t.tt, NOW()
                    FROM UNNEST(@ma, @ws, @tb, @tt) AS t(ma, ws, tb, tt)
                    ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
                        thiet_bi_su_dung_qty = EXCLUDED.thiet_bi_su_dung_qty,
                        sl_thuc_te_qty = EXCLUDED.sl_thuc_te_qty,
                        updated_at = NOW();
                    """;
                await using var cmd = new NpgsqlCommand(upsertUsageSql, conn, tx);
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = wsMaList.ToArray();
                cmd.Parameters.Add("ws", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = wsCodeList.ToArray();
                cmd.Parameters.Add("tb", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = wsTbList.ToArray();
                cmd.Parameters.Add("tt", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = wsTtList.ToArray();
                await cmd.ExecuteNonQueryAsync(ct);
            }

            // 7. Bulk UPSERT material_plant_profiles for Spare H1 / Spare H2 (per-plant Min/Max, Actual, 2025/2026 usage, Priority 1-2-3)
            if (targetSparePlant is "H1" or "H2")
            {
                var pMinArr = new decimal?[count];
                var pMaxArr = new decimal?[count];
                var pActArr = new decimal?[count];
                var pUse25Arr = new decimal?[count];
                var pUse26Arr = new decimal?[count];
                var pPrioArr = new short?[count];
                var pXuongArr = new string?[count];
                var pBpYcArr = new string?[count];
                var pNguoiYcArr = new string?[count];
                var pMucDichArr = new string?[count];
                var pGhiChuArr = new string?[count];

                for (int i = 0; i < count; i++)
                {
                    ParsedExcelRow r = chunk[i];
                    pMinArr[i] = minArr[i];
                    pMaxArr[i] = maxArr[i];

                    decimal? actualTotal = r.SlThucTeTong.HasValue
                        ? Math.Max(0m, decimal.Round(r.SlThucTeTong.Value, 4))
                        : (r.WorkshopUsages is { Count: > 0 }
                            ? Math.Max(0m, decimal.Round(r.WorkshopUsages.Values.Sum(v => v.Actual), 4))
                            : null);
                    pActArr[i] = actualTotal;
                    pUse25Arr[i] = r.SuDung2025.HasValue ? Math.Max(0m, decimal.Round(r.SuDung2025.Value, 4)) : null;
                    pUse26Arr[i] = r.SuDung2026.HasValue ? Math.Max(0m, decimal.Round(r.SuDung2026.Value, 4)) : null;
                    pPrioArr[i] = r.MucDoUuTien is >= 1 and <= 3 ? r.MucDoUuTien : null;

                    string? wsText = NullIfBlank(r.XuongSuDung);
                    if (wsText is null && r.WorkshopUsages is { Count: > 0 })
                    {
                        var activeWs = r.WorkshopUsages
                            .Where(kv => kv.Value.Allocated > 0m || kv.Value.Actual > 0m)
                            .Select(kv => kv.Key.ToUpperInvariant())
                            .ToList();
                        if (activeWs.Count > 0) wsText = string.Join(", ", activeWs);
                    }

                    pXuongArr[i] = Truncate(wsText, 120);
                    pBpYcArr[i] = Truncate(NullIfBlank(r.SpareXuongYeuCau), 100);
                    pNguoiYcArr[i] = Truncate(NullIfBlank(r.SpareNguoiDat), 100);
                    pMucDichArr[i] = NullIfBlank(r.SpareMucDich);
                    pGhiChuArr[i] = NullIfBlank(r.GhiChu);
                }

                const string upsertProfileSql = """
                    INSERT INTO material_plant_profiles (
                        ma_vat_tu, plant_code, min_qty, max_qty, sl_thuc_te_chuyen,
                        su_dung_2025, su_dung_2026, muc_do_uu_tien, xuong_su_dung,
                        bo_phan_yeu_cau, nguoi_yeu_cau, muc_dich_su_dung, ghi_chu,
                        ten_vat_tu_rieng, dac_diem_ky_thuat_rieng,
                        updated_by_user_id, updated_by, updated_at
                    )
                    SELECT
                        t.ma,
                        @plant_code,
                        COALESCE(t.min_q, 0::numeric(18,4)),
                        GREATEST(COALESCE(t.min_q, 0::numeric(18,4)), COALESCE(t.max_q, 0::numeric(18,4))),
                        COALESCE(t.act_q, 0::numeric(18,4)),
                        COALESCE(t.use25, 0::numeric(18,4)),
                        COALESCE(t.use26, 0::numeric(18,4)),
                        COALESCE(t.prio, 2::smallint),
                        t.xuong,
                        t.bp_yc,
                        t.nguoi_yc,
                        t.muc_dich,
                        t.ghi_chu,
                        t.ten_rieng,
                        t.spec_rieng,
                        @updated_by_user_id,
                        @updated_by,
                        NOW()
                    FROM UNNEST(@ma, @min_q, @max_q, @act_q, @use25, @use26, @prio, @xuong, @bp_yc, @nguoi_yc, @muc_dich, @ghi_chu, @ten_rieng, @spec_rieng)
                         AS t(ma, min_q, max_q, act_q, use25, use26, prio, xuong, bp_yc, nguoi_yc, muc_dich, ghi_chu, ten_rieng, spec_rieng)
                    ON CONFLICT (ma_vat_tu, plant_code) DO UPDATE SET
                        min_qty                 = CASE WHEN EXCLUDED.min_qty > 0 THEN EXCLUDED.min_qty ELSE material_plant_profiles.min_qty END,
                        max_qty                 = GREATEST(
                                                      CASE WHEN EXCLUDED.min_qty > 0 THEN EXCLUDED.min_qty ELSE material_plant_profiles.min_qty END,
                                                      CASE WHEN EXCLUDED.max_qty > 0 THEN EXCLUDED.max_qty ELSE material_plant_profiles.max_qty END
                                                  ),
                        sl_thuc_te_chuyen       = CASE WHEN EXCLUDED.sl_thuc_te_chuyen > 0 THEN EXCLUDED.sl_thuc_te_chuyen ELSE material_plant_profiles.sl_thuc_te_chuyen END,
                        su_dung_2025            = CASE WHEN EXCLUDED.su_dung_2025 > 0 THEN EXCLUDED.su_dung_2025 ELSE material_plant_profiles.su_dung_2025 END,
                        su_dung_2026            = CASE WHEN EXCLUDED.su_dung_2026 > 0 THEN EXCLUDED.su_dung_2026 ELSE material_plant_profiles.su_dung_2026 END,
                        muc_do_uu_tien          = EXCLUDED.muc_do_uu_tien,
                        xuong_su_dung           = COALESCE(NULLIF(EXCLUDED.xuong_su_dung, ''), material_plant_profiles.xuong_su_dung),
                        bo_phan_yeu_cau         = COALESCE(NULLIF(EXCLUDED.bo_phan_yeu_cau, ''), material_plant_profiles.bo_phan_yeu_cau),
                        nguoi_yeu_cau           = COALESCE(NULLIF(EXCLUDED.nguoi_yeu_cau, ''), material_plant_profiles.nguoi_yeu_cau),
                        muc_dich_su_dung        = COALESCE(NULLIF(EXCLUDED.muc_dich_su_dung, ''), material_plant_profiles.muc_dich_su_dung),
                        ghi_chu                 = COALESCE(NULLIF(EXCLUDED.ghi_chu, ''), material_plant_profiles.ghi_chu),
                        ten_vat_tu_rieng        = COALESCE(NULLIF(EXCLUDED.ten_vat_tu_rieng, ''), material_plant_profiles.ten_vat_tu_rieng),
                        dac_diem_ky_thuat_rieng = COALESCE(NULLIF(EXCLUDED.dac_diem_ky_thuat_rieng, ''), material_plant_profiles.dac_diem_ky_thuat_rieng),
                        updated_by_user_id      = @updated_by_user_id,
                        updated_by              = @updated_by,
                        updated_at              = NOW();
                    """;

                await using var cmd = new NpgsqlCommand(upsertProfileSql, conn, tx);
                cmd.Parameters.AddWithValue("plant_code", targetSparePlant);
                cmd.Parameters.Add("ma", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = maArr;
                cmd.Parameters.Add("min_q", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = pMinArr;
                cmd.Parameters.Add("max_q", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = pMaxArr;
                cmd.Parameters.Add("act_q", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = pActArr;
                cmd.Parameters.Add("use25", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = pUse25Arr;
                cmd.Parameters.Add("use26", NpgsqlDbType.Array | NpgsqlDbType.Numeric).Value = pUse26Arr;
                cmd.Parameters.Add("prio", NpgsqlDbType.Array | NpgsqlDbType.Smallint).Value = pPrioArr;
                cmd.Parameters.Add("xuong", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = pXuongArr;
                cmd.Parameters.Add("bp_yc", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = pBpYcArr;
                cmd.Parameters.Add("nguoi_yc", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = pNguoiYcArr;
                cmd.Parameters.Add("muc_dich", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = pMucDichArr;
                cmd.Parameters.Add("ghi_chu", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = pGhiChuArr;
                cmd.Parameters.Add("ten_rieng", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = tenArr;
                cmd.Parameters.Add("spec_rieng", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = ddktArr;
                cmd.Parameters.AddWithValue("updated_by_user_id", actorUserId);
                cmd.Parameters.AddWithValue("updated_by", updatedBy);
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
    }

    private static async Task BulkInsertDuplicateQueueAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long batchId,
        IReadOnlyList<ClassifiedDuplicateRow> dupRows,
        Dictionary<string, ExistingMaterialSnapshot> existingMaterials,
        CancellationToken ct)
    {
        for (int start = 0; start < dupRows.Count; start += ChunkSize)
        {
            int count = Math.Min(ChunkSize, dupRows.Count - start);
            var rowNumArr = new int[count];
            var rawCodeArr = new string[count];
            var normCodeArr = new string[count];
            var conflictArr = new string[count];
            var existingArr = new string?[count];
            var payloadArr = new string[count];

            for (int i = 0; i < count; i++)
            {
                ClassifiedDuplicateRow item = dupRows[start + i];
                ParsedExcelRow r = item.Row;
                string rawCode = string.IsNullOrEmpty(r.RawMaVatTu) ? (r.NormalizedMaVatTu ?? string.Empty) : r.RawMaVatTu;
                string normCode = Truncate(r.NormalizedMaVatTu ?? ExcelImportPipelineEngine.NormalizeCode(rawCode), 64)!;

                string? existingFk = null;
                if (!string.IsNullOrWhiteSpace(item.ExistingMaVatTu) && existingMaterials.TryGetValue(item.ExistingMaVatTu, out var snap))
                {
                    existingFk = snap.MaVatTu;
                }

                rowNumArr[i] = Math.Max(1, r.SourceRowNumber);
                rawCodeArr[i] = rawCode;
                normCodeArr[i] = normCode;
                conflictArr[i] = item.ConflictType;
                existingArr[i] = existingFk;
                payloadArr[i] = SerializeRowPayload(r);
            }

            const string sql = """
                INSERT INTO duplicate_material_queue (
                    batch_id, source_row_number, raw_ma_vat_tu, normalized_ma_vat_tu,
                    conflict_type, existing_ma_vat_tu, raw_payload, resolution_status
                )
                SELECT
                    @batch_id, t.row_num, t.raw_code, t.norm_code,
                    t.conflict_type, t.existing_code, t.payload::jsonb, 'PENDING'
                FROM UNNEST(@row_num, @raw_code, @norm_code, @conflict_type, @existing_code, @payload)
                     AS t(row_num, raw_code, norm_code, conflict_type, existing_code, payload);
                """;

            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("batch_id", batchId);
            cmd.Parameters.Add("row_num", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = rowNumArr;
            cmd.Parameters.Add("raw_code", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = rawCodeArr;
            cmd.Parameters.Add("norm_code", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = normCodeArr;
            cmd.Parameters.Add("conflict_type", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = conflictArr;
            cmd.Parameters.Add("existing_code", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = existingArr;
            cmd.Parameters.Add("payload", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = payloadArr;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    private static async Task BulkInsertPendingCodesAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long batchId,
        IReadOnlyList<ClassifiedPendingCodeRow> pendingRows,
        CancellationToken ct)
    {
        for (int start = 0; start < pendingRows.Count; start += ChunkSize)
        {
            int count = Math.Min(ChunkSize, pendingRows.Count - start);
            var rowNumArr = new int[count];
            var rawCodeArr = new string?[count];
            var issueArr = new string[count];
            var payloadArr = new string[count];

            for (int i = 0; i < count; i++)
            {
                ClassifiedPendingCodeRow item = pendingRows[start + i];
                ParsedExcelRow r = item.Row;
                rowNumArr[i] = Math.Max(1, r.SourceRowNumber);
                rawCodeArr[i] = r.RawMaVatTu;
                issueArr[i] = item.IssueType;
                payloadArr[i] = SerializeRowPayload(r);
            }

            const string sql = """
                INSERT INTO pending_code_materials (
                    batch_id, source_row_number, raw_ma_vat_tu, issue_type, raw_payload, status
                )
                SELECT
                    @batch_id, t.row_num, t.raw_code, t.issue_type, t.payload::jsonb, 'PENDING'
                FROM UNNEST(@row_num, @raw_code, @issue_type, @payload)
                     AS t(row_num, raw_code, issue_type, payload);
                """;

            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("batch_id", batchId);
            cmd.Parameters.Add("row_num", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = rowNumArr;
            cmd.Parameters.Add("raw_code", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = rawCodeArr;
            cmd.Parameters.Add("issue_type", NpgsqlDbType.Array | NpgsqlDbType.Varchar).Value = issueArr;
            cmd.Parameters.Add("payload", NpgsqlDbType.Array | NpgsqlDbType.Text).Value = payloadArr;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

    internal static async Task RefreshBatchStatusAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        long batchId,
        CancellationToken ct)
    {
        const string sql = """
            UPDATE import_batches b
            SET status = CASE
                WHEN (
                    (SELECT COUNT(*) FROM duplicate_material_queue WHERE batch_id = b.batch_id AND resolution_status = 'PENDING')
                    + (SELECT COUNT(*) FROM pending_code_materials WHERE batch_id = b.batch_id AND status = 'PENDING')
                ) = 0 THEN 'COMPLETED'
                ELSE 'PENDING_REVIEW'
            END
            WHERE b.batch_id = @batch_id;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("batch_id", batchId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    internal static string? InferTargetPlantFromBatch(string? sourceType, string? fileName)
    {
        if (string.Equals(sourceType, ImportSourceTypes.SPARE_H1, StringComparison.OrdinalIgnoreCase))
        {
            return "H1";
        }
        if (string.Equals(sourceType, ImportSourceTypes.SPARE_H2, StringComparison.OrdinalIgnoreCase))
        {
            return "H2";
        }
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            string upper = fileName.ToUpperInvariant();
            bool hasH1 = upper.Contains("H1") || upper.Contains("HTMV1");
            bool hasH2 = upper.Contains("H2") || upper.Contains("HTMV2");
            if (hasH1 && !hasH2) return "H1";
            if (hasH2 && !hasH1) return "H2";
            if (hasH1 && hasH2) return "BOTH";
        }
        return null;
    }

    internal static string? NormalizeTargetPlant(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToUpperInvariant() switch
        {
            "H1" or "HTMV1" => "H1",
            "H2" or "HTMV2" => "H2",
            "BOTH" or "ALL" or "H1+H2" or "H1_H2" => "BOTH",
            _ => null
        };
    }

    internal static PayloadMaterialData ApplyMaterialOverride(
        PayloadMaterialData baseData,
        MaterialUpsertOverrideDto? ov,
        string? resolvedTargetPlant)
    {
        if (ov is null)
        {
            return baseData;
        }

        string? plant = NormalizeTargetPlant(ov.TargetPlant) ?? resolvedTargetPlant;
        bool applyH1 = plant is null or "H1" or "BOTH";
        bool applyH2 = plant is null or "H2" or "BOTH";

        var workshops = new Dictionary<string, (decimal Allocated, decimal Actual)>(
            baseData.WorkshopUsages, StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(ov.XuongSuDung))
        {
            string[] tokens = ov.XuongSuDung
                .Split(new[] { ',', ';', '/', '|', '+' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (string tok in tokens)
            {
                string wsCode = SparePartsRepository.NormalizeWorkshopCode(tok);
                if (!string.IsNullOrWhiteSpace(wsCode) && !workshops.ContainsKey(wsCode))
                {
                    workshops[wsCode] = (1m, 1m);
                }
            }
        }

        decimal? minVal = ov.MinQty.HasValue ? Math.Max(0m, ov.MinQty.Value) : baseData.MinQty;
        decimal? maxVal = ov.MaxQty.HasValue ? Math.Max(0m, ov.MaxQty.Value) : baseData.MaxQty;
        if (minVal.HasValue && maxVal.HasValue && maxVal.Value < minVal.Value)
        {
            maxVal = minVal.Value;
        }

        return baseData with
        {
            TenVatTu = !string.IsNullOrWhiteSpace(ov.TenVatTu) ? ov.TenVatTu.Trim() : baseData.TenVatTu,
            DacDiemKyThuat = ov.DacDiemKyThuat is not null ? NullIfBlank(ov.DacDiemKyThuat) : baseData.DacDiemKyThuat,
            NhaSanXuat = ov.NhaSanXuat is not null ? NullIfBlank(ov.NhaSanXuat) : baseData.NhaSanXuat,
            DonVi = !string.IsNullOrWhiteSpace(ov.DonVi) ? ov.DonVi.Trim() : baseData.DonVi,
            TongThietBiSuDung = ov.TongThietBiSuDung is not null ? NullIfBlank(ov.TongThietBiSuDung) : baseData.TongThietBiSuDung,
            MinQty = minVal,
            MaxQty = maxVal,
            TonKhoH1 = ov.TonKhoH1.HasValue ? Math.Max(0m, ov.TonKhoH1.Value) : baseData.TonKhoH1,
            TonKhoH2 = ov.TonKhoH2.HasValue ? Math.Max(0m, ov.TonKhoH2.Value) : baseData.TonKhoH2,
            H1ViTri = (applyH1 && ov.ViTri is not null) ? NullIfBlank(ov.ViTri) : baseData.H1ViTri,
            H2ViTri = (applyH2 && ov.ViTri is not null) ? NullIfBlank(ov.ViTri) : baseData.H2ViTri,
            H1NguoiDat = (applyH1 && ov.NguoiDat is not null) ? NullIfBlank(ov.NguoiDat) : baseData.H1NguoiDat,
            H2NguoiDat = (applyH2 && ov.NguoiDat is not null) ? NullIfBlank(ov.NguoiDat) : baseData.H2NguoiDat,
            H1MucDich = (applyH1 && ov.MucDich is not null) ? NullIfBlank(ov.MucDich) : baseData.H1MucDich,
            H2MucDich = (applyH2 && ov.MucDich is not null) ? NullIfBlank(ov.MucDich) : baseData.H2MucDich,
            XuongSuDung = ov.XuongSuDung is not null ? NullIfBlank(ov.XuongSuDung) : baseData.XuongSuDung,
            SpareNguoiDat = ov.NguoiDat is not null ? NullIfBlank(ov.NguoiDat) : baseData.SpareNguoiDat,
            SpareMucDich = ov.MucDich is not null ? NullIfBlank(ov.MucDich) : baseData.SpareMucDich,
            MucDoUuTien = ov.MucDoUuTien is >= 1 and <= 3 ? ov.MucDoUuTien : baseData.MucDoUuTien,
            GhiChu = ov.GhiChu is not null ? NullIfBlank(ov.GhiChu) : baseData.GhiChu,
            WorkshopUsages = workshops
        };
    }

    internal static async Task UpsertSingleMaterialFromPayloadAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction tx,
        string targetMaVatTu,
        PayloadMaterialData data,
        bool insertOnly,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct,
        string? targetPlant = null)
    {
        string code = Truncate(targetMaVatTu.Trim(), 64)!;
        string ten = string.IsNullOrWhiteSpace(data.TenVatTu) ? code : data.TenVatTu.Trim();
        string donVi = Truncate(string.IsNullOrWhiteSpace(data.DonVi) ? "Cái" : data.DonVi.Trim(), 32)!;
        string updatedBy = Truncate(actorUsername, 64) ?? "system";

        string matSql = insertOnly
            ? """
              INSERT INTO materials (ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung, updated_at)
              VALUES (@ma, @stt, @ten, @ddkt, @nsx, @dv, @ttb, NOW());
              """
            : """
              INSERT INTO materials (ma_vat_tu, stt, ten_vat_tu, dac_diem_ky_thuat, nha_san_xuat, don_vi, tong_thiet_bi_su_dung, updated_at)
              VALUES (@ma, @stt, @ten, @ddkt, @nsx, @dv, @ttb, NOW())
              ON CONFLICT (ma_vat_tu) DO UPDATE SET
                  stt = COALESCE(EXCLUDED.stt, materials.stt),
                  ten_vat_tu = COALESCE(NULLIF(EXCLUDED.ten_vat_tu, ''), materials.ten_vat_tu),
                  dac_diem_ky_thuat = COALESCE(NULLIF(EXCLUDED.dac_diem_ky_thuat, ''), materials.dac_diem_ky_thuat),
                  nha_san_xuat = COALESCE(NULLIF(EXCLUDED.nha_san_xuat, ''), materials.nha_san_xuat),
                  don_vi = COALESCE(NULLIF(EXCLUDED.don_vi, ''), materials.don_vi),
                  tong_thiet_bi_su_dung = COALESCE(NULLIF(EXCLUDED.tong_thiet_bi_su_dung, ''), materials.tong_thiet_bi_su_dung),
                  updated_at = NOW();
              """;

        await using (var cmd = new NpgsqlCommand(matSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.Add("stt", NpgsqlDbType.Integer).Value = (object?)data.Stt ?? DBNull.Value;
            cmd.Parameters.AddWithValue("ten", ten);
            cmd.Parameters.Add("ddkt", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.DacDiemKyThuat) ?? DBNull.Value;
            cmd.Parameters.Add("nsx", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.NhaSanXuat) ?? DBNull.Value;
            cmd.Parameters.AddWithValue("dv", donVi);
            cmd.Parameters.Add("ttb", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.TongThietBiSuDung) ?? DBNull.Value;
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // Min/Max
        decimal minVal = Math.Max(0m, decimal.Round(data.MinQty ?? 0m, 4));
        decimal maxVal = Math.Max(minVal, decimal.Round(data.MaxQty ?? minVal, 4));
        const string minMaxSql = """
            INSERT INTO material_min_max (ma_vat_tu, min_qty, max_qty, updated_by_user_id, updated_by, updated_at)
            VALUES (@ma, @min_q, @max_q, @uid, @u, NOW())
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                min_qty = CASE WHEN @has_min THEN EXCLUDED.min_qty ELSE material_min_max.min_qty END,
                max_qty = GREATEST(
                    CASE WHEN @has_min THEN EXCLUDED.min_qty ELSE material_min_max.min_qty END,
                    CASE WHEN @has_max THEN EXCLUDED.max_qty ELSE material_min_max.max_qty END
                ),
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW();
            """;
        await using (var cmd = new NpgsqlCommand(minMaxSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("min_q", minVal);
            cmd.Parameters.AddWithValue("max_q", maxVal);
            cmd.Parameters.AddWithValue("has_min", data.MinQty.HasValue);
            cmd.Parameters.AddWithValue("has_max", data.MaxQty.HasValue);
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("u", updatedBy);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // Warehouse H1
        decimal h1Val = Math.Max(0m, decimal.Round(data.TonKhoH1 ?? 0m, 4));
        const string h1Sql = """
            INSERT INTO warehouse_h1_stock (
                ma_vat_tu, ton_kho_h1, vi_tri, muc_dich, nguoi_dat, nhom, phan_loai, thoi_gian_nhap, updated_by_user_id, updated_by, updated_at
            ) VALUES (
                @ma, @ton, @vi_tri, @muc_dich, @nguoi_dat, @nhom, @phan_loai, @tg_nhap, @uid, @u, NOW()
            )
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h1 = CASE WHEN @has_ton THEN EXCLUDED.ton_kho_h1 ELSE warehouse_h1_stock.ton_kho_h1 END,
                vi_tri = COALESCE(NULLIF(EXCLUDED.vi_tri, ''), warehouse_h1_stock.vi_tri),
                muc_dich = COALESCE(NULLIF(EXCLUDED.muc_dich, ''), warehouse_h1_stock.muc_dich),
                nguoi_dat = COALESCE(NULLIF(EXCLUDED.nguoi_dat, ''), warehouse_h1_stock.nguoi_dat),
                nhom = COALESCE(NULLIF(EXCLUDED.nhom, ''), warehouse_h1_stock.nhom),
                phan_loai = COALESCE(NULLIF(EXCLUDED.phan_loai, ''), warehouse_h1_stock.phan_loai),
                thoi_gian_nhap = COALESCE(EXCLUDED.thoi_gian_nhap, warehouse_h1_stock.thoi_gian_nhap),
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW();
            """;
        await using (var cmd = new NpgsqlCommand(h1Sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", h1Val);
            cmd.Parameters.AddWithValue("has_ton", data.TonKhoH1.HasValue);
            cmd.Parameters.Add("vi_tri", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H1ViTri), 100) ?? DBNull.Value;
            cmd.Parameters.Add("muc_dich", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.H1MucDich) ?? DBNull.Value;
            cmd.Parameters.Add("nguoi_dat", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H1NguoiDat), 100) ?? DBNull.Value;
            cmd.Parameters.Add("nhom", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H1Nhom), 100) ?? DBNull.Value;
            cmd.Parameters.Add("phan_loai", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H1PhanLoai), 50) ?? DBNull.Value;
            cmd.Parameters.Add("tg_nhap", NpgsqlDbType.TimestampTz).Value = (object?)data.H1ThoiGianNhap ?? DBNull.Value;
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("u", updatedBy);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // Warehouse H2
        decimal h2Val = Math.Max(0m, decimal.Round(data.TonKhoH2 ?? 0m, 4));
        const string h2Sql = """
            INSERT INTO warehouse_h2_stock (
                ma_vat_tu, ton_kho_h2, vi_tri, muc_dich, nguoi_dat, nhom, md, phan_loai, thoi_gian_nhap, updated_by_user_id, updated_by, updated_at
            ) VALUES (
                @ma, @ton, @vi_tri, @muc_dich, @nguoi_dat, @nhom, @md, @phan_loai, @tg_nhap, @uid, @u, NOW()
            )
            ON CONFLICT (ma_vat_tu) DO UPDATE SET
                ton_kho_h2 = CASE WHEN @has_ton THEN EXCLUDED.ton_kho_h2 ELSE warehouse_h2_stock.ton_kho_h2 END,
                vi_tri = COALESCE(NULLIF(EXCLUDED.vi_tri, ''), warehouse_h2_stock.vi_tri),
                muc_dich = COALESCE(NULLIF(EXCLUDED.muc_dich, ''), warehouse_h2_stock.muc_dich),
                nguoi_dat = COALESCE(NULLIF(EXCLUDED.nguoi_dat, ''), warehouse_h2_stock.nguoi_dat),
                nhom = COALESCE(NULLIF(EXCLUDED.nhom, ''), warehouse_h2_stock.nhom),
                md = COALESCE(NULLIF(EXCLUDED.md, ''), warehouse_h2_stock.md),
                phan_loai = COALESCE(NULLIF(EXCLUDED.phan_loai, ''), warehouse_h2_stock.phan_loai),
                thoi_gian_nhap = COALESCE(EXCLUDED.thoi_gian_nhap, warehouse_h2_stock.thoi_gian_nhap),
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW();
            """;
        await using (var cmd = new NpgsqlCommand(h2Sql, conn, tx))
        {
            cmd.Parameters.AddWithValue("ma", code);
            cmd.Parameters.AddWithValue("ton", h2Val);
            cmd.Parameters.AddWithValue("has_ton", data.TonKhoH2.HasValue);
            cmd.Parameters.Add("vi_tri", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H2ViTri), 100) ?? DBNull.Value;
            cmd.Parameters.Add("muc_dich", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.H2MucDich) ?? DBNull.Value;
            cmd.Parameters.Add("nguoi_dat", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H2NguoiDat), 100) ?? DBNull.Value;
            cmd.Parameters.Add("nhom", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H2Nhom), 100) ?? DBNull.Value;
            cmd.Parameters.Add("md", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H2Md), 50) ?? DBNull.Value;
            cmd.Parameters.Add("phan_loai", NpgsqlDbType.Varchar).Value = (object?)Truncate(NullIfBlank(data.H2PhanLoai), 50) ?? DBNull.Value;
            cmd.Parameters.Add("tg_nhap", NpgsqlDbType.TimestampTz).Value = (object?)data.H2ThoiGianNhap ?? DBNull.Value;
            cmd.Parameters.AddWithValue("uid", actorUserId);
            cmd.Parameters.AddWithValue("u", updatedBy);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        // Workshop usages
        if (data.WorkshopUsages.Count > 0)
        {
            var validWorkshops = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var wsCmd = new NpgsqlCommand("SELECT workshop_code FROM workshops;", conn, tx))
            await using (var r = await wsCmd.ExecuteReaderAsync(ct))
            {
                while (await r.ReadAsync(ct))
                {
                    validWorkshops.Add(r.GetString(0));
                }
            }

            const string upsertUsageSql = """
                INSERT INTO material_workshop_usage (ma_vat_tu, workshop_code, thiet_bi_su_dung_qty, sl_thuc_te_qty, updated_at)
                VALUES (@ma, @ws, @tb, @tt, NOW())
                ON CONFLICT (ma_vat_tu, workshop_code) DO UPDATE SET
                    thiet_bi_su_dung_qty = EXCLUDED.thiet_bi_su_dung_qty,
                    sl_thuc_te_qty = EXCLUDED.sl_thuc_te_qty,
                    updated_at = NOW();
                """;
            foreach (var (wsKey, (allocated, actual)) in data.WorkshopUsages)
            {
                string wsCode = wsKey.Trim().ToUpperInvariant();
                if (!validWorkshops.Contains(wsCode))
                {
                    continue;
                }
                decimal safeTb = Math.Max(0m, decimal.Round(allocated, 4));
                decimal safeTt = Math.Clamp(decimal.Round(actual, 4), 0m, safeTb);
                await using var uCmd = new NpgsqlCommand(upsertUsageSql, conn, tx);
                uCmd.Parameters.AddWithValue("ma", code);
                uCmd.Parameters.AddWithValue("ws", wsCode);
                uCmd.Parameters.AddWithValue("tb", safeTb);
                uCmd.Parameters.AddWithValue("tt", safeTt);
                await uCmd.ExecuteNonQueryAsync(ct);
            }
        }

        // Material Plant Profiles (Spare H1 / H2) — ensures resolved/assigned materials appear in Spare H1/H2 & PO Below-Min immediately
        string? normalizedPlant = NormalizeTargetPlant(targetPlant);
        var plantsToUpsert = new List<string>(2);
        if (normalizedPlant == "H1")
        {
            plantsToUpsert.Add("H1");
        }
        else if (normalizedPlant == "H2")
        {
            plantsToUpsert.Add("H2");
        }
        else if (normalizedPlant == "BOTH")
        {
            plantsToUpsert.Add("H1");
            plantsToUpsert.Add("H2");
        }
        else
        {
            if (data.TonKhoH1.HasValue || !string.IsNullOrWhiteSpace(data.H1ViTri) || !string.IsNullOrWhiteSpace(data.H1NguoiDat))
            {
                plantsToUpsert.Add("H1");
            }
            if (data.TonKhoH2.HasValue || !string.IsNullOrWhiteSpace(data.H2ViTri) || !string.IsNullOrWhiteSpace(data.H2NguoiDat))
            {
                plantsToUpsert.Add("H2");
            }
            if (plantsToUpsert.Count == 0)
            {
                plantsToUpsert.Add("H1");
            }
        }

        string? profileWs = NullIfBlank(data.XuongSuDung);
        if (profileWs is null && data.WorkshopUsages.Count > 0)
        {
            var activeWs = data.WorkshopUsages
                .Where(kv => kv.Value.Allocated > 0m || kv.Value.Actual > 0m)
                .Select(kv => kv.Key.ToUpperInvariant())
                .OrderBy(x => x)
                .ToList();
            if (activeWs.Count > 0) profileWs = string.Join(", ", activeWs);
        }

        decimal actualChuyen = data.WorkshopUsages.Count > 0
            ? Math.Max(0m, decimal.Round(data.WorkshopUsages.Values.Sum(v => v.Actual), 4))
            : 0m;

        const string upsertProfileSingleSql = """
            INSERT INTO material_plant_profiles (
                ma_vat_tu, plant_code, min_qty, max_qty, sl_thuc_te_chuyen,
                muc_do_uu_tien, xuong_su_dung, nguoi_yeu_cau, muc_dich_su_dung, ghi_chu,
                updated_by_user_id, updated_by, updated_at
            ) VALUES (
                @ma, @plant, @min_q, @max_q, @act_q,
                @prio, @xuong, @nguoi_yc, @muc_dich, @ghi_chu,
                @uid, @u, NOW()
            )
            ON CONFLICT (ma_vat_tu, plant_code) DO UPDATE SET
                min_qty = CASE WHEN @has_min THEN EXCLUDED.min_qty ELSE material_plant_profiles.min_qty END,
                max_qty = GREATEST(
                    CASE WHEN @has_min THEN EXCLUDED.min_qty ELSE material_plant_profiles.min_qty END,
                    CASE WHEN @has_max THEN EXCLUDED.max_qty ELSE material_plant_profiles.max_qty END
                ),
                sl_thuc_te_chuyen = CASE WHEN EXCLUDED.sl_thuc_te_chuyen > 0 THEN EXCLUDED.sl_thuc_te_chuyen ELSE material_plant_profiles.sl_thuc_te_chuyen END,
                muc_do_uu_tien = COALESCE(@prio_override, material_plant_profiles.muc_do_uu_tien),
                xuong_su_dung = COALESCE(NULLIF(EXCLUDED.xuong_su_dung, ''), material_plant_profiles.xuong_su_dung),
                nguoi_yeu_cau = COALESCE(NULLIF(EXCLUDED.nguoi_yeu_cau, ''), material_plant_profiles.nguoi_yeu_cau),
                muc_dich_su_dung = COALESCE(NULLIF(EXCLUDED.muc_dich_su_dung, ''), material_plant_profiles.muc_dich_su_dung),
                ghi_chu = COALESCE(NULLIF(EXCLUDED.ghi_chu, ''), material_plant_profiles.ghi_chu),
                updated_by_user_id = EXCLUDED.updated_by_user_id,
                updated_by = EXCLUDED.updated_by,
                updated_at = NOW();
            """;

        foreach (string plantCode in plantsToUpsert)
        {
            string? nguoiYc = Truncate(
                NullIfBlank(data.SpareNguoiDat)
                ?? (plantCode == "H1" ? NullIfBlank(data.H1NguoiDat) : NullIfBlank(data.H2NguoiDat)), 100);
            string? mucDich = NullIfBlank(data.SpareMucDich)
                ?? (plantCode == "H1" ? NullIfBlank(data.H1MucDich) : NullIfBlank(data.H2MucDich));
            short prioVal = data.MucDoUuTien is >= 1 and <= 3 ? data.MucDoUuTien.Value : (short)2;

            await using var pCmd = new NpgsqlCommand(upsertProfileSingleSql, conn, tx);
            pCmd.Parameters.AddWithValue("ma", code);
            pCmd.Parameters.AddWithValue("plant", plantCode);
            pCmd.Parameters.AddWithValue("min_q", minVal);
            pCmd.Parameters.AddWithValue("max_q", maxVal);
            pCmd.Parameters.AddWithValue("has_min", data.MinQty.HasValue);
            pCmd.Parameters.AddWithValue("has_max", data.MaxQty.HasValue);
            pCmd.Parameters.AddWithValue("act_q", actualChuyen);
            pCmd.Parameters.AddWithValue("prio", prioVal);
            pCmd.Parameters.Add("prio_override", NpgsqlDbType.Smallint).Value =
                data.MucDoUuTien is >= 1 and <= 3 ? data.MucDoUuTien.Value : DBNull.Value;
            pCmd.Parameters.Add("xuong", NpgsqlDbType.Varchar).Value = (object?)Truncate(profileWs, 120) ?? DBNull.Value;
            pCmd.Parameters.Add("nguoi_yc", NpgsqlDbType.Varchar).Value = (object?)nguoiYc ?? DBNull.Value;
            pCmd.Parameters.Add("muc_dich", NpgsqlDbType.Text).Value = (object?)mucDich ?? DBNull.Value;
            pCmd.Parameters.Add("ghi_chu", NpgsqlDbType.Text).Value = (object?)NullIfBlank(data.GhiChu) ?? DBNull.Value;
            pCmd.Parameters.AddWithValue("uid", actorUserId);
            pCmd.Parameters.AddWithValue("u", updatedBy);
            await pCmd.ExecuteNonQueryAsync(ct);
        }
    }

    internal static string SerializeRowPayload(ParsedExcelRow row)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (row.RawPayload is not null)
        {
            foreach (var (k, v) in row.RawPayload)
            {
                dict[k] = v;
            }
        }

        dict["ma_vat_tu"] = row.RawMaVatTu;
        if (row.Stt.HasValue) dict["stt"] = row.Stt.Value;
        if (!string.IsNullOrWhiteSpace(row.TenVatTu)) dict["ten_vat_tu"] = row.TenVatTu;
        if (!string.IsNullOrWhiteSpace(row.DacDiemKyThuat)) dict["dac_diem_ky_thuat"] = row.DacDiemKyThuat;
        if (!string.IsNullOrWhiteSpace(row.NhaSanXuat)) dict["nha_san_xuat"] = row.NhaSanXuat;
        if (!string.IsNullOrWhiteSpace(row.DonVi)) dict["don_vi"] = row.DonVi;
        if (!string.IsNullOrWhiteSpace(row.TongThietBiSuDung)) dict["tong_thiet_bi_su_dung"] = row.TongThietBiSuDung;
        if (row.MinQty.HasValue) dict["min_qty"] = row.MinQty.Value;
        if (row.MaxQty.HasValue) dict["max_qty"] = row.MaxQty.Value;
        if (row.TonKhoH1.HasValue) dict["ton_kho_h1"] = row.TonKhoH1.Value;
        if (row.TonKhoH2.HasValue) dict["ton_kho_h2"] = row.TonKhoH2.Value;
        if (!string.IsNullOrWhiteSpace(row.H1ViTri)) dict["h1_vi_tri"] = row.H1ViTri;
        if (!string.IsNullOrWhiteSpace(row.H1MucDich)) dict["h1_muc_dich"] = row.H1MucDich;
        if (!string.IsNullOrWhiteSpace(row.H1NguoiDat)) dict["h1_nguoi_dat"] = row.H1NguoiDat;
        if (!string.IsNullOrWhiteSpace(row.H1Nhom)) dict["h1_nhom"] = row.H1Nhom;
        if (!string.IsNullOrWhiteSpace(row.H1PhanLoai)) dict["h1_phan_loai"] = row.H1PhanLoai;
        if (row.H1ThoiGianNhap.HasValue) dict["h1_thoi_gian_nhap"] = row.H1ThoiGianNhap.Value;
        if (!string.IsNullOrWhiteSpace(row.H2ViTri)) dict["h2_vi_tri"] = row.H2ViTri;
        if (!string.IsNullOrWhiteSpace(row.H2MucDich)) dict["h2_muc_dich"] = row.H2MucDich;
        if (!string.IsNullOrWhiteSpace(row.H2NguoiDat)) dict["h2_nguoi_dat"] = row.H2NguoiDat;
        if (!string.IsNullOrWhiteSpace(row.H2Nhom)) dict["h2_nhom"] = row.H2Nhom;
        if (!string.IsNullOrWhiteSpace(row.H2Md)) dict["h2_md"] = row.H2Md;
        if (!string.IsNullOrWhiteSpace(row.H2PhanLoai)) dict["h2_phan_loai"] = row.H2PhanLoai;
        if (row.H2ThoiGianNhap.HasValue) dict["h2_thoi_gian_nhap"] = row.H2ThoiGianNhap.Value;

        if (row.WorkshopUsages is { Count: > 0 })
        {
            var wsObj = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            foreach (var (ws, (alloc, act)) in row.WorkshopUsages)
            {
                wsObj[ws] = new { thiet_bi_su_dung_qty = alloc, sl_thuc_te_qty = act };
            }
            dict["workshop_usages"] = wsObj;
        }

        return JsonSerializer.Serialize(dict, JsonOptions);
    }

    internal static PayloadMaterialData ParsePayload(string rawPayloadJson)
    {
        var usages = new Dictionary<string, (decimal Allocated, decimal Actual)>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(rawPayloadJson))
        {
            return new PayloadMaterialData(
                null, null, null, null, null, null, null, null, null, null,
                null, null, null, null, null, null,
                null, null, null, null, null, null, null,
                usages);
        }

        using var doc = JsonDocument.Parse(rawPayloadJson);
        JsonElement root = doc.RootElement;

        string? GetStr(params string[] keys)
        {
            foreach (string key in keys)
            {
                if (TryGetPropertyIgnoreCase(root, key, out JsonElement el))
                {
                    if (el.ValueKind == JsonValueKind.String)
                    {
                        string? s = el.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) return s.Trim();
                    }
                    else if (el.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False)
                    {
                        return el.ToString();
                    }
                }
            }
            return null;
        }

        decimal? GetDec(params string[] keys)
        {
            foreach (string key in keys)
            {
                if (TryGetPropertyIgnoreCase(root, key, out JsonElement el))
                {
                    if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out decimal d))
                    {
                        return d;
                    }
                    if (el.ValueKind == JsonValueKind.String &&
                        decimal.TryParse(el.GetString()?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed))
                    {
                        return parsed;
                    }
                }
            }
            return null;
        }

        int? GetInt(params string[] keys)
        {
            decimal? d = GetDec(keys);
            return d.HasValue ? (int)Math.Truncate(d.Value) : null;
        }

        DateTimeOffset? GetDate(params string[] keys)
        {
            string? raw = GetStr(keys);
            if (!string.IsNullOrWhiteSpace(raw) && DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset dto))
            {
                return dto;
            }
            return null;
        }

        // Parse workshop usages from nested workshop_usages object OR flat tb_*/tt_* fields
        if (TryGetPropertyIgnoreCase(root, "workshop_usages", out JsonElement wsEl) && wsEl.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty prop in wsEl.EnumerateObject())
            {
                if (prop.Value.ValueKind == JsonValueKind.Object)
                {
                    decimal alloc = Math.Max(0m, ReadDecimalProp(prop.Value, "thiet_bi_su_dung_qty", "allocated") ?? 0m);
                    decimal act = Math.Clamp(ReadDecimalProp(prop.Value, "sl_thuc_te_qty", "actual") ?? 0m, 0m, alloc);
                    string wsCode = SparePartsRepository.NormalizeWorkshopCode(prop.Name);
                    if (usages.TryGetValue(wsCode, out var existing))
                    {
                        decimal sumAlloc = existing.Allocated + alloc;
                        decimal sumAct = Math.Clamp(existing.Actual + act, 0m, sumAlloc);
                        usages[wsCode] = (sumAlloc, sumAct);
                    }
                    else
                    {
                        usages[wsCode] = (alloc, act);
                    }
                }
            }
        }

        foreach (string ws in new[] { "BS", "PS", "ASS", "QC", "ME", "ES" })
        {
            string lower = ws.ToLowerInvariant();
            decimal? tb = ws == "ASS"
                ? (GetDec("tb_ass") ?? GetDec("tb_ass_qc"))
                : GetDec($"tb_{lower}");
            decimal? tt = ws == "ASS"
                ? (GetDec("tt_ass") ?? GetDec("tt_ass_qc"))
                : GetDec($"tt_{lower}");
            if ((tb.HasValue || tt.HasValue) && !usages.ContainsKey(ws))
            {
                decimal safeTb = Math.Max(0m, tb ?? 0m);
                decimal safeTt = Math.Clamp(tt ?? 0m, 0m, safeTb);
                usages[ws] = (safeTb, safeTt);
            }
        }

        int? prioInt = GetInt("muc_do_uu_tien", "mucDoUuTien");
        short? prio = prioInt is >= 1 and <= 3 ? (short)prioInt.Value : null;

        return new PayloadMaterialData(
            Stt: GetInt("stt"),
            TenVatTu: GetStr("ten_vat_tu", "tenVatTu"),
            DacDiemKyThuat: GetStr("dac_diem_ky_thuat", "dacDiemKyThuat"),
            NhaSanXuat: GetStr("nha_san_xuat", "nhaSanXuat"),
            DonVi: GetStr("don_vi", "donVi"),
            TongThietBiSuDung: GetStr("tong_thiet_bi_su_dung", "tongThietBiSuDung"),
            MinQty: GetDec("min_qty", "minQty"),
            MaxQty: GetDec("max_qty", "maxQty"),
            TonKhoH1: GetDec("ton_kho_h1", "tonKhoH1"),
            TonKhoH2: GetDec("ton_kho_h2", "tonKhoH2"),
            H1ViTri: GetStr("h1_vi_tri", "vi_tri_h1"),
            H1MucDich: GetStr("h1_muc_dich", "muc_dich_h1"),
            H1NguoiDat: GetStr("h1_nguoi_dat", "nguoi_dat_h1"),
            H1Nhom: GetStr("h1_nhom", "nhom_h1"),
            H1PhanLoai: GetStr("h1_phan_loai", "phan_loai_h1"),
            H1ThoiGianNhap: GetDate("h1_thoi_gian_nhap"),
            H2ViTri: GetStr("h2_vi_tri", "vi_tri_h2"),
            H2MucDich: GetStr("h2_muc_dich", "muc_dich_h2"),
            H2NguoiDat: GetStr("h2_nguoi_dat", "nguoi_dat_h2"),
            H2Nhom: GetStr("h2_nhom", "nhom_h2"),
            H2Md: GetStr("h2_md", "md_h2"),
            H2PhanLoai: GetStr("h2_phan_loai", "phan_loai_h2"),
            H2ThoiGianNhap: GetDate("h2_thoi_gian_nhap"),
            WorkshopUsages: usages,
            XuongSuDung: GetStr("xuong_su_dung", "xuongSuDung"),
            SpareNguoiDat: GetStr("spare_nguoi_dat", "nguoi_dat", "nguoi_yeu_cau"),
            SpareMucDich: GetStr("spare_muc_dich", "muc_dich", "muc_dich_su_dung"),
            MucDoUuTien: prio,
            GhiChu: GetStr("ghi_chu", "ghiChu", "note"));
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.ValueKind == JsonValueKind.Object)
        {
            if (obj.TryGetProperty(name, out value)) return true;
            foreach (JsonProperty p in obj.EnumerateObject())
            {
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = p.Value;
                    return true;
                }
            }
        }
        value = default;
        return false;
    }

    private static decimal? ReadDecimalProp(JsonElement obj, params string[] names)
    {
        foreach (string n in names)
        {
            if (TryGetPropertyIgnoreCase(obj, n, out JsonElement el))
            {
                if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out decimal d)) return d;
                if (el.ValueKind == JsonValueKind.String &&
                    decimal.TryParse(el.GetString()?.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p)) return p;
            }
        }
        return null;
    }

    internal static string? NullIfBlank(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    internal static string? Truncate(string? s, int maxLen)
    {
        if (string.IsNullOrEmpty(s)) return s;
        return s.Length <= maxLen ? s : s[..maxLen];
    }
}

internal sealed record PayloadMaterialData(
    int? Stt,
    string? TenVatTu,
    string? DacDiemKyThuat,
    string? NhaSanXuat,
    string? DonVi,
    string? TongThietBiSuDung,
    decimal? MinQty,
    decimal? MaxQty,
    decimal? TonKhoH1,
    decimal? TonKhoH2,
    string? H1ViTri,
    string? H1MucDich,
    string? H1NguoiDat,
    string? H1Nhom,
    string? H1PhanLoai,
    DateTimeOffset? H1ThoiGianNhap,
    string? H2ViTri,
    string? H2MucDich,
    string? H2NguoiDat,
    string? H2Nhom,
    string? H2Md,
    string? H2PhanLoai,
    DateTimeOffset? H2ThoiGianNhap,
    Dictionary<string, (decimal Allocated, decimal Actual)> WorkshopUsages,
    string? XuongSuDung = null,
    string? SpareNguoiDat = null,
    string? SpareMucDich = null,
    short? MucDoUuTien = null,
    string? GhiChu = null);
