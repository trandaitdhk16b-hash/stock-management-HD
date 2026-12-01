using System.Globalization;
using Npgsql;
using NpgsqlTypes;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Data;
using WmsDemo.Infrastructure.Services;

namespace WmsDemo.Infrastructure.Repositories;

public sealed class DailyTasksRepository(IDbConnectionFactory dbFactory)
{
    private static volatile bool _schemaEnsured;

    public async Task EnsureSchemaAsync(CancellationToken ct = default)
    {
        if (_schemaEnsured) return;

        const string ddl = """
            CREATE TABLE IF NOT EXISTS staff_daily_tasks (
                task_id            BIGSERIAL PRIMARY KEY,
                work_date          DATE NOT NULL DEFAULT CURRENT_DATE,
                assigned_user_id   UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
                title              TEXT NOT NULL,
                description        TEXT,
                warehouse_scope    VARCHAR(10) NOT NULL DEFAULT 'ALL',
                workshop_code      VARCHAR(20),
                deadline           TIMESTAMPTZ,
                status             VARCHAR(24) NOT NULL DEFAULT 'IN_PROGRESS',
                result_note        TEXT,
                completed_at       TIMESTAMPTZ,
                is_locked          BOOLEAN NOT NULL DEFAULT TRUE,
                created_by_user_id UUID NOT NULL REFERENCES users(user_id) ON DELETE CASCADE,
                updated_by_user_id UUID REFERENCES users(user_id) ON DELETE SET NULL,
                created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                updated_at         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                CHECK (warehouse_scope IN ('ALL', 'H1', 'H2')),
                CHECK (status IN ('IN_PROGRESS', 'COMPLETED'))
            );
            CREATE INDEX IF NOT EXISTS idx_sdt_user_date ON staff_daily_tasks (assigned_user_id, work_date DESC);
            CREATE INDEX IF NOT EXISTS idx_sdt_date_status ON staff_daily_tasks (work_date DESC, status);
            """;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var cmd = new NpgsqlCommand(ddl, conn);
        await cmd.ExecuteNonQueryAsync(ct);
        _schemaEnsured = true;
    }

    public async Task<(StaffDailyTaskSummaryDto Summary, IReadOnlyList<StaffDailyTaskDto> Items, IReadOnlyList<StaffMemberOptionDto> StaffOptions, IReadOnlyList<StaffTaskPerfStatDto> StaffStats)> GetTasksAsync(
        Guid callerUserId,
        bool isAdmin,
        Guid? filterUserId,
        string? workDate,
        string? warehouse,
        string? scheduleStatus,
        string? q,
        CancellationToken ct = default,
        string? fromDate = null,
        string? toDate = null)
    {
        await EnsureSchemaAsync(ct);

        var where = new List<string>();
        var parameters = new List<(string Name, object Value)>();

        if (!isAdmin)
        {
            where.Add("t.assigned_user_id = @caller_uid");
            parameters.Add(("caller_uid", callerUserId));
        }
        else if (filterUserId.HasValue && filterUserId.Value != Guid.Empty)
        {
            where.Add("t.assigned_user_id = @filter_uid");
            parameters.Add(("filter_uid", filterUserId.Value));
        }

        if (!string.IsNullOrWhiteSpace(workDate) && DateOnly.TryParseExact(workDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedDate))
        {
            where.Add("t.work_date = @work_date");
            parameters.Add(("work_date", parsedDate));
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(fromDate) && DateOnly.TryParseExact(fromDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedFrom))
            {
                where.Add("t.work_date >= @from_date");
                parameters.Add(("from_date", parsedFrom));
            }
            if (!string.IsNullOrWhiteSpace(toDate) && DateOnly.TryParseExact(toDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly parsedTo))
            {
                where.Add("t.work_date <= @to_date");
                parameters.Add(("to_date", parsedTo));
            }
        }

        string? normWh = NormalizeWarehouseScope(warehouse);
        if (normWh is "H1" or "H2")
        {
            where.Add("(t.warehouse_scope = @wh OR t.warehouse_scope = 'ALL')");
            parameters.Add(("wh", normWh));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            where.Add("""
                (
                    t.title ILIKE @q
                    OR COALESCE(t.description, '') ILIKE @q
                    OR COALESCE(t.result_note, '') ILIKE @q
                    OR COALESCE(t.workshop_code, '') ILIKE @q
                    OR au.full_name ILIKE @q
                    OR au.username ILIKE @q
                )
                """);
            parameters.Add(("q", $"%{q.Trim()}%"));
        }

        string whereClause = where.Count > 0 ? $"WHERE {string.Join(" AND ", where)}" : string.Empty;

        string sql = $"""
            SELECT
                t.task_id,
                to_char(t.work_date, 'YYYY-MM-DD') AS work_date_str,
                t.assigned_user_id,
                au.username AS assigned_username,
                au.full_name AS assigned_full_name,
                au.role AS assigned_role,
                t.title,
                t.description,
                t.warehouse_scope,
                t.workshop_code,
                t.deadline,
                t.status,
                t.result_note,
                t.completed_at,
                t.is_locked,
                t.created_by_user_id,
                cu.full_name AS created_by_name,
                t.created_at,
                t.updated_at
            FROM staff_daily_tasks t
            JOIN users au ON au.user_id = t.assigned_user_id
            JOIN users cu ON cu.user_id = t.created_by_user_id
            {whereClause}
            ORDER BY t.work_date DESC, t.updated_at DESC, t.task_id DESC
            LIMIT 300;
            """;

        var allItems = new List<StaffDailyTaskDto>();
        await using var conn = await dbFactory.OpenConnectionAsync(ct);

        await using (var cmd = new NpgsqlCommand(sql, conn))
        {
            foreach (var (name, val) in parameters) cmd.Parameters.AddWithValue(name, val);
            await using var r = await cmd.ExecuteReaderAsync(ct);
            while (await r.ReadAsync(ct))
            {
                allItems.Add(MapTask(r));
            }
        }

        var summary = new StaffDailyTaskSummaryDto(
            Total: allItems.Count,
            OnTimeCount: allItems.Count(t => t.ScheduleStatus == "ON_TIME"),
            CompletedLateCount: allItems.Count(t => t.ScheduleStatus == "COMPLETED_LATE"),
            OverdueCount: allItems.Count(t => t.ScheduleStatus == "OVERDUE"),
            InProgressCount: allItems.Count(t => t.ScheduleStatus == "IN_PROGRESS"));

        IReadOnlyList<StaffDailyTaskDto> filtered = allItems;
        if (!string.IsNullOrWhiteSpace(scheduleStatus) && !string.Equals(scheduleStatus.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            string target = scheduleStatus.Trim().ToUpperInvariant();
            filtered = allItems.Where(t => t.ScheduleStatus == target).ToList();
        }

        var staffOptions = new List<StaffMemberOptionDto>();
        if (isAdmin)
        {
            const string staffSql = """
                SELECT user_id, username, full_name, role, home_plant_code
                FROM users
                WHERE is_active = TRUE
                ORDER BY full_name ASC, username ASC;
                """;
            await using var sCmd = new NpgsqlCommand(staffSql, conn);
            await using var sr = await sCmd.ExecuteReaderAsync(ct);
            while (await sr.ReadAsync(ct))
            {
                staffOptions.Add(new StaffMemberOptionDto(
                    sr.GetGuid(0), sr.GetString(1), sr.GetString(2), sr.GetString(3), sr.GetString(4)));
            }
        }

        var staffStats = isAdmin
            ? allItems
                .GroupBy(t => (t.AssignedUserId, t.AssignedUsername, t.AssignedFullName, t.AssignedRole))
                .Select(g => new StaffTaskPerfStatDto(
                    UserId: g.Key.AssignedUserId,
                    Username: g.Key.AssignedUsername,
                    FullName: g.Key.AssignedFullName,
                    Role: g.Key.AssignedRole,
                    Total: g.Count(),
                    OnTimeCount: g.Count(x => x.ScheduleStatus == "ON_TIME"),
                    CompletedLateCount: g.Count(x => x.ScheduleStatus == "COMPLETED_LATE"),
                    OverdueCount: g.Count(x => x.ScheduleStatus == "OVERDUE"),
                    InProgressCount: g.Count(x => x.ScheduleStatus == "IN_PROGRESS")))
                .OrderByDescending(s => s.OverdueCount)
                .ThenByDescending(s => s.Total)
                .ThenBy(s => s.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<StaffTaskPerfStatDto>();

        return (summary, filtered, staffOptions, staffStats);
    }

    public async Task<StaffDailyTaskDto> CreateTaskAsync(
        CreateDailyTaskRequest req,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct);

        if (string.IsNullOrWhiteSpace(req.Title))
        {
            throw new BusinessRuleException(400, ErrorCodes.ErrValidation, "Bắt buộc nhập nội dung công việc.");
        }

        DateOnly workDate = DateOnly.TryParseExact(req.WorkDate?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly wd)
            ? wd
            : DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);

        Guid targetUserId = isAdmin && req.AssignedUserId.HasValue && req.AssignedUserId.Value != Guid.Empty
            ? req.AssignedUserId.Value
            : callerUserId;

        string whScope = NormalizeWarehouseScope(req.WarehouseScope) ?? "ALL";
        string status = string.Equals(req.Status?.Trim(), "IN_PROGRESS", StringComparison.OrdinalIgnoreCase)
            ? "IN_PROGRESS"
            : "COMPLETED";

        // Staff self-entry: lock immediately upon save so staff cannot alter after submitting.
        // Admin assigning a task to someone else as IN_PROGRESS: leave unlocked so staff can report completion once (then auto-locks).
        bool isLocked = !(isAdmin && targetUserId != callerUserId && status == "IN_PROGRESS");
        DateTimeOffset? completedAt = status == "COMPLETED" ? DateTimeOffset.UtcNow : null;

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string insertSql = """
            INSERT INTO staff_daily_tasks (
                work_date, assigned_user_id, title, description, warehouse_scope, workshop_code,
                deadline, status, result_note, completed_at, is_locked, created_by_user_id, updated_by_user_id
            ) VALUES (
                @work_date, @assigned_uid, @title, @desc, @wh, @ws,
                @deadline, @status, @result, @completed_at, @is_locked, @created_by, @created_by
            )
            RETURNING task_id;
            """;

        long newId;
        await using (var cmd = new NpgsqlCommand(insertSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("work_date", workDate);
            cmd.Parameters.AddWithValue("assigned_uid", targetUserId);
            cmd.Parameters.AddWithValue("title", req.Title.Trim());
            cmd.Parameters.Add("desc", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(req.Description) ?? DBNull.Value;
            cmd.Parameters.AddWithValue("wh", whScope);
            cmd.Parameters.Add("ws", NpgsqlDbType.Varchar).Value = (object?)ImportPipelineRepository.Truncate(ImportPipelineRepository.NullIfBlank(req.WorkshopCode)?.ToUpperInvariant(), 20) ?? DBNull.Value;
            cmd.Parameters.Add("deadline", NpgsqlDbType.TimestampTz).Value = (object?)req.Deadline ?? DBNull.Value;
            cmd.Parameters.AddWithValue("status", status);
            cmd.Parameters.Add("result", NpgsqlDbType.Text).Value = (object?)ImportPipelineRepository.NullIfBlank(req.ResultNote) ?? DBNull.Value;
            cmd.Parameters.Add("completed_at", NpgsqlDbType.TimestampTz).Value = (object?)completedAt ?? DBNull.Value;
            cmd.Parameters.AddWithValue("is_locked", isLocked);
            cmd.Parameters.AddWithValue("created_by", callerUserId);
            newId = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
        }

        StaffDailyTaskDto created = (await LoadByIdAsync(conn, tx, newId, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, whScope, "staff_daily_tasks", newId.ToString(), "CREATE_DAILY_TASK",
            null,
            new
            {
                ngay_lam_viec = created.WorkDate,
                nhan_su = created.AssignedFullName,
                noi_dung = created.Title,
                kho = created.WarehouseScope,
                phan_xuong = created.WorkshopCode,
                han_hoan_thanh = created.Deadline?.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm"),
                trang_thai = created.Status,
                ket_qua = created.ResultNote,
                da_khoa = created.IsLocked
            },
            callerUserId,
            req.ResultNote,
            ct);

        await tx.CommitAsync(ct);
        return created;
    }

    public async Task<StaffDailyTaskDto?> UpdateTaskAsync(
        long taskId,
        UpdateDailyTaskRequest req,
        Guid callerUserId,
        bool isAdmin,
        CancellationToken ct = default)
    {
        await EnsureSchemaAsync(ct);

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        StaffDailyTaskDto? before = await LoadByIdAsync(conn, tx, taskId, ct);
        if (before is null) return null;

        if (!isAdmin)
        {
            if (before.AssignedUserId != callerUserId)
            {
                throw new BusinessRuleException(403, ErrorCodes.ErrForbiddenRole, "Bạn chỉ được cập nhật công việc của chính mình.");
            }
            if (before.IsLocked)
            {
                throw new BusinessRuleException(403, ErrorCodes.ErrForbiddenAdminOnly, "Công việc này đã lưu chốt và khóa — chỉ Quản trị viên mới được phép chỉnh sửa.");
            }
        }

        DateOnly nextDate = DateOnly.TryParseExact(req.WorkDate?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly wd)
            ? wd
            : DateOnly.ParseExact(before.WorkDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        string nextTitle = !string.IsNullOrWhiteSpace(req.Title) ? req.Title.Trim() : before.Title;
        string? nextDesc = req.Description is not null ? ImportPipelineRepository.NullIfBlank(req.Description) : before.Description;
        string nextWh = NormalizeWarehouseScope(req.WarehouseScope) ?? before.WarehouseScope;
        string? nextWs = req.WorkshopCode is not null
            ? ImportPipelineRepository.Truncate(ImportPipelineRepository.NullIfBlank(req.WorkshopCode)?.ToUpperInvariant(), 20)
            : before.WorkshopCode;
        DateTimeOffset? nextDeadline = isAdmin && req.Deadline.HasValue ? req.Deadline : before.Deadline;
        string nextStatus = !string.IsNullOrWhiteSpace(req.Status)
            ? (string.Equals(req.Status.Trim(), "COMPLETED", StringComparison.OrdinalIgnoreCase) ? "COMPLETED" : "IN_PROGRESS")
            : before.Status;
        string? nextResult = req.ResultNote is not null ? ImportPipelineRepository.NullIfBlank(req.ResultNote) : before.ResultNote;

        DateTimeOffset? nextCompletedAt = nextStatus == "COMPLETED"
            ? (before.CompletedAt ?? DateTimeOffset.UtcNow)
            : null;

        // Non-admin saving always locks the record immediately. Admin can explicitly control lock state.
        bool nextLocked = isAdmin ? (req.IsLocked ?? before.IsLocked) : true;

        const string updSql = """
            UPDATE staff_daily_tasks
            SET work_date = @work_date,
                title = @title,
                description = @desc,
                warehouse_scope = @wh,
                workshop_code = @ws,
                deadline = @deadline,
                status = @status,
                result_note = @result,
                completed_at = @completed_at,
                is_locked = @is_locked,
                updated_by_user_id = @actor_uid,
                updated_at = NOW()
            WHERE task_id = @id;
            """;

        await using (var cmd = new NpgsqlCommand(updSql, conn, tx))
        {
            cmd.Parameters.AddWithValue("work_date", nextDate);
            cmd.Parameters.AddWithValue("title", nextTitle);
            cmd.Parameters.Add("desc", NpgsqlDbType.Text).Value = (object?)nextDesc ?? DBNull.Value;
            cmd.Parameters.AddWithValue("wh", nextWh);
            cmd.Parameters.Add("ws", NpgsqlDbType.Varchar).Value = (object?)nextWs ?? DBNull.Value;
            cmd.Parameters.Add("deadline", NpgsqlDbType.TimestampTz).Value = (object?)nextDeadline ?? DBNull.Value;
            cmd.Parameters.AddWithValue("status", nextStatus);
            cmd.Parameters.Add("result", NpgsqlDbType.Text).Value = (object?)nextResult ?? DBNull.Value;
            cmd.Parameters.Add("completed_at", NpgsqlDbType.TimestampTz).Value = (object?)nextCompletedAt ?? DBNull.Value;
            cmd.Parameters.AddWithValue("is_locked", nextLocked);
            cmd.Parameters.AddWithValue("actor_uid", callerUserId);
            cmd.Parameters.AddWithValue("id", taskId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        StaffDailyTaskDto after = (await LoadByIdAsync(conn, tx, taskId, ct))!;

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, after.WarehouseScope, "staff_daily_tasks", taskId.ToString(), "UPDATE_DAILY_TASK",
            new
            {
                ngay_lam_viec = before.WorkDate,
                nhan_su = before.AssignedFullName,
                noi_dung = before.Title,
                kho = before.WarehouseScope,
                phan_xuong = before.WorkshopCode,
                han_hoan_thanh = before.Deadline?.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm"),
                trang_thai = before.Status,
                ket_qua = before.ResultNote,
                da_khoa = before.IsLocked
            },
            new
            {
                ngay_lam_viec = after.WorkDate,
                nhan_su = after.AssignedFullName,
                noi_dung = after.Title,
                kho = after.WarehouseScope,
                phan_xuong = after.WorkshopCode,
                han_hoan_thanh = after.Deadline?.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm"),
                trang_thai = after.Status,
                ket_qua = after.ResultNote,
                da_khoa = after.IsLocked
            },
            callerUserId,
            req.Reason ?? nextResult,
            ct);

        await tx.CommitAsync(ct);
        return after;
    }

    public async Task<bool> DeleteTaskAsync(
        long taskId,
        Guid callerUserId,
        bool isAdmin,
        string? reason,
        CancellationToken ct = default)
    {
        if (!isAdmin)
        {
            throw new BusinessRuleException(403, ErrorCodes.ErrForbiddenAdminOnly, "Chỉ Quản trị viên mới được phép xóa công việc hàng ngày.");
        }

        await EnsureSchemaAsync(ct);

        await using var conn = await dbFactory.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        StaffDailyTaskDto? before = await LoadByIdAsync(conn, tx, taskId, ct);
        if (before is null) return false;

        await using (var cmd = new NpgsqlCommand("DELETE FROM staff_daily_tasks WHERE task_id = @id;", conn, tx))
        {
            cmd.Parameters.AddWithValue("id", taskId);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await AuditLogService.WriteOnConnectionAsync(
            conn, tx, before.WarehouseScope, "staff_daily_tasks", taskId.ToString(), "DELETE_DAILY_TASK",
            new
            {
                ngay_lam_viec = before.WorkDate,
                nhan_su = before.AssignedFullName,
                noi_dung = before.Title,
                kho = before.WarehouseScope,
                phan_xuong = before.WorkshopCode,
                trang_thai = before.Status,
                ket_qua = before.ResultNote,
                da_khoa = before.IsLocked
            },
            null,
            callerUserId,
            string.IsNullOrWhiteSpace(reason) ? "Quản trị viên xóa đầu việc" : reason.Trim(),
            ct);

        await tx.CommitAsync(ct);
        return true;
    }

    private static async Task<StaffDailyTaskDto?> LoadByIdAsync(
        NpgsqlConnection conn,
        NpgsqlTransaction? tx,
        long taskId,
        CancellationToken ct)
    {
        const string sql = """
            SELECT
                t.task_id,
                to_char(t.work_date, 'YYYY-MM-DD') AS work_date_str,
                t.assigned_user_id,
                au.username AS assigned_username,
                au.full_name AS assigned_full_name,
                au.role AS assigned_role,
                t.title,
                t.description,
                t.warehouse_scope,
                t.workshop_code,
                t.deadline,
                t.status,
                t.result_note,
                t.completed_at,
                t.is_locked,
                t.created_by_user_id,
                cu.full_name AS created_by_name,
                t.created_at,
                t.updated_at
            FROM staff_daily_tasks t
            JOIN users au ON au.user_id = t.assigned_user_id
            JOIN users cu ON cu.user_id = t.created_by_user_id
            WHERE t.task_id = @id
            LIMIT 1;
            """;

        await using var cmd = new NpgsqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("id", taskId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? MapTask(r) : null;
    }

    internal static string ComputeScheduleStatus(
        string status,
        DateTimeOffset? deadline,
        DateTimeOffset? completedAt,
        DateTimeOffset nowUtc)
    {
        if (string.Equals(status, "COMPLETED", StringComparison.OrdinalIgnoreCase))
        {
            if (deadline.HasValue && completedAt.HasValue && completedAt.Value > deadline.Value)
                return "COMPLETED_LATE";
            return "ON_TIME";
        }

        if (deadline.HasValue && nowUtc > deadline.Value)
            return "OVERDUE";

        return "IN_PROGRESS";
    }

    private static StaffDailyTaskDto MapTask(NpgsqlDataReader r)
    {
        DateTimeOffset? deadline = r.IsDBNull(10) ? null : r.GetFieldValue<DateTimeOffset>(10);
        string status = r.GetString(11);
        DateTimeOffset? completedAt = r.IsDBNull(13) ? null : r.GetFieldValue<DateTimeOffset>(13);

        string scheduleStatus = ComputeScheduleStatus(status, deadline, completedAt, DateTimeOffset.UtcNow);

        return new StaffDailyTaskDto(
            TaskId: r.GetInt64(0),
            WorkDate: r.GetString(1),
            AssignedUserId: r.GetGuid(2),
            AssignedUsername: r.GetString(3),
            AssignedFullName: r.GetString(4),
            AssignedRole: r.GetString(5),
            Title: r.GetString(6),
            Description: r.IsDBNull(7) ? null : r.GetString(7),
            WarehouseScope: r.GetString(8),
            WorkshopCode: r.IsDBNull(9) ? null : r.GetString(9),
            Deadline: deadline,
            Status: status,
            ScheduleStatus: scheduleStatus,
            ResultNote: r.IsDBNull(12) ? null : r.GetString(12),
            CompletedAt: completedAt,
            IsLocked: r.GetBoolean(14),
            CreatedByUserId: r.GetGuid(15),
            CreatedByName: r.GetString(16),
            CreatedAt: r.GetFieldValue<DateTimeOffset>(17),
            UpdatedAt: r.GetFieldValue<DateTimeOffset>(18));
    }

    private static string? NormalizeWarehouseScope(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return raw.Trim().ToUpperInvariant() switch
        {
            "H1" or "HTMV1" => "H1",
            "H2" or "HTMV2" => "H2",
            "ALL" or "BOTH" => "ALL",
            _ => null
        };
    }
}
