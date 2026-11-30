using System.Text.RegularExpressions;
using WmsDemo.Core.Domain;
using WmsDemo.Infrastructure.Repositories;

namespace WmsDemo.Tests;

public class SchemaMigrationTests
{
    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "02_DATABASE", "migrations", "001_init_07db_core.sql")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Could not locate 02_DATABASE/migrations/001_init_07db_core.sql from test directory.");
    }

    [Fact]
    public void MigrationSql_MustContainAll14TablesTwoViewsTriggersAndPerformanceIndexes()
    {
        string sql = File.ReadAllText(Path.Combine(FindRepoRoot(), "02_DATABASE", "migrations", "001_init_07db_core.sql"));

        string[] requiredTables =
        [
            "plants", "users", "devices", "audit_logs",
            "workshops", "materials", "material_workshop_usage",
            "material_min_max", "warehouse_h1_stock", "warehouse_h2_stock",
            "orders", "import_batches", "duplicate_material_queue", "pending_code_materials"
        ];

        foreach (string table in requiredTables)
        {
            Assert.Contains($"CREATE TABLE IF NOT EXISTS {table}", sql, StringComparison.OrdinalIgnoreCase);
        }

        // Legacy duplicate_code_staging must be dropped, not created
        Assert.DoesNotContain("CREATE TABLE IF NOT EXISTS duplicate_code_staging", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DROP TABLE IF EXISTS duplicate_code_staging", sql, StringComparison.OrdinalIgnoreCase);

        // Views
        Assert.Contains("CREATE OR REPLACE VIEW v_spare_parts_overview", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("CREATE OR REPLACE VIEW v_the_kho_tong", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("suggested_order_qty", sql, StringComparison.OrdinalIgnoreCase);

        // Role ENGINEER support
        Assert.Contains("'ENGINEER'", sql);

        // Warehouse H1 & H2 content columns (NOI DUNG H1/H2)
        Assert.Contains("vi_tri VARCHAR(100)", sql);
        Assert.Contains("phan_loai VARCHAR(50)", sql);
        Assert.Contains("md VARCHAR(50)", sql);
        Assert.Contains("muc_dich TEXT", sql);
        Assert.Contains("nguoi_dat VARCHAR(100)", sql);
        Assert.Contains("nhom VARCHAR(100)", sql);
        Assert.Contains("thoi_gian_nhap TIMESTAMPTZ", sql);
        Assert.Contains("last_order_id BIGINT", sql);

        // Core constraints & triggers
        Assert.Contains("CONSTRAINT chk_actual_lte_allocated CHECK (sl_thuc_te_qty <= thiet_bi_su_dung_qty)", sql);
        Assert.Contains("CHECK (max_qty >= min_qty)", sql);
        Assert.Contains("CHECK (ton_kho_h1 >= 0)", sql);
        Assert.Contains("CHECK (ton_kho_h2 >= 0)", sql);
        Assert.Contains("CONSTRAINT chk_ngay_can_only_engineer", sql);
        Assert.Contains("CONSTRAINT chk_ngay_nhan_sync_status", sql);
        Assert.Contains("CONSTRAINT chk_dmq_resolved_fields", sql);
        Assert.Contains("CONSTRAINT chk_pcm_assigned_sync", sql);
        Assert.Contains("trg_orders_sync_ngay_nhan", sql);
        Assert.Contains("trg_orders_sync_to_warehouse", sql);
        Assert.Contains("trg_audit_logs_no_update", sql);
        Assert.Contains("entity_id TEXT NOT NULL", sql);

        // Performance indexes (10,000–20,000+ materials)
        Assert.Contains("idx_mwu_ma_vat_tu_covering", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_materials_stt", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_dmq_batch_status_norm", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("idx_pcm_batch_status_issue", sql, StringComparison.OrdinalIgnoreCase);

        // 6 Order statuses
        foreach (string status in new[] { "'DA_LEN_DON'", "'DA_TIEP_NHAN'", "'DA_DAT_HANG'", "'CHO_GIAO_HANG'", "'DA_NHAN_HANG'", "'HUY'" })
        {
            Assert.Contains(status, sql);
        }
    }

    [Fact]
    public void MigrationSql_MustUseNumeric18_4Throughout()
    {
        string sql = File.ReadAllText(Path.Combine(FindRepoRoot(), "02_DATABASE", "migrations", "001_init_07db_core.sql"));

        Assert.Contains("thiet_bi_su_dung_qty NUMERIC(18,4)", sql);
        Assert.Contains("sl_thuc_te_qty NUMERIC(18,4)", sql);
        Assert.Contains("min_qty NUMERIC(18,4)", sql);
        Assert.Contains("max_qty NUMERIC(18,4)", sql);
        Assert.Contains("ton_kho_h1 NUMERIC(18,4)", sql);
        Assert.Contains("ton_kho_h2 NUMERIC(18,4)", sql);
        Assert.Contains("current_stock_snapshot NUMERIC(18,4)", sql);
        Assert.Contains("min_qty_snapshot NUMERIC(18,4)", sql);
        Assert.Contains("sl_can_dat NUMERIC(18,4)", sql);

        // Must not use NUMERIC(12, 2)
        Assert.DoesNotMatch(new Regex(@"NUMERIC\s*\(\s*12\s*,\s*2\s*\)", RegexOptions.IgnoreCase), sql);
    }

    [Fact]
    public void DuplicateMaterialQueue_MustNotHaveUniqueConstraintOnNormalizedMaVatTu()
    {
        string sql = File.ReadAllText(Path.Combine(FindRepoRoot(), "02_DATABASE", "migrations", "001_init_07db_core.sql"));

        Match tableMatch = Regex.Match(
            sql,
            @"CREATE\s+TABLE\s+IF\s+NOT\s+EXISTS\s+duplicate_material_queue\s*\((.*?)\);",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);

        Assert.True(tableMatch.Success, "duplicate_material_queue table definition not found.");
        string tableBody = tableMatch.Groups[1].Value;

        Assert.DoesNotMatch(new Regex(@"\bUNIQUE\b", RegexOptions.IgnoreCase), tableBody);
        Assert.DoesNotMatch(
            new Regex(@"CREATE\s+UNIQUE\s+INDEX[^;]*duplicate_material_queue", RegexOptions.IgnoreCase | RegexOptions.Singleline),
            sql);
        Assert.Matches(
            new Regex(@"CREATE\s+INDEX\s+IF\s+NOT\s+EXISTS\s+\w+\s+ON\s+duplicate_material_queue\s*\(\s*normalized_ma_vat_tu\s*\)", RegexOptions.IgnoreCase),
            sql);
    }

    [Fact]
    public void SeedSql_MustContainDemoUsersWorkshopsMaterialsOrdersImportBatchDuplicatesAndPendingCodes()
    {
        string seedSql = File.ReadAllText(Path.Combine(FindRepoRoot(), "02_DATABASE", "seed_demo", "002_seed_07db_demo.sql"));

        // 5 BCrypt demo users including ENGINEER
        Assert.Contains("'admin_demo'", seedSql);
        Assert.Contains("'manager_h1'", seedSql);
        Assert.Contains("'manager_h2'", seedSql);
        Assert.Contains("'staff_h2'", seedSql);
        Assert.Contains("'engineer_demo'", seedSql);
        Assert.Contains("'ENGINEER'", seedSql);
        Assert.Contains("DEMO-DEV-PENDING-01", seedSql);

        // 5 independent workshops (BS, PS, ASS, QC, ME)
        foreach (string ws in new[] { "'BS'", "'PS'", "'ASS'", "'QC'", "'ME'" })
        {
            Assert.Contains(ws, seedSql);
        }

        // Decimal NUMERIC(18,4) samples (kept on measurable 'Mét' items)
        Assert.Contains("15.5000", seedSql);
        Assert.Contains("4.2500", seedSql);

        // Orders: both order types & standard statuses including DA_NHAN_HANG
        Assert.Contains("INSERT INTO orders", seedSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'BELOW_MIN'", seedSql);
        Assert.Contains("'ENGINEER_REQUEST'", seedSql);
        Assert.Contains("'DA_LEN_DON'", seedSql);
        Assert.Contains("'DA_TIEP_NHAN'", seedSql);
        Assert.Contains("'DA_DAT_HANG'", seedSql);
        Assert.Contains("'CHO_GIAO_HANG'", seedSql);
        Assert.Contains("'DA_NHAN_HANG'", seedSql);

        // Import batches + Duplicate material queue + Pending code materials
        Assert.Contains("INSERT INTO import_batches", seedSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO duplicate_material_queue", seedSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INSERT INTO pending_code_materials", seedSql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'DUPLICATE_IN_FILE'", seedSql);
        Assert.Contains("'CONFLICT_WITH_DB'", seedSql);
        Assert.Contains("'PLACEHOLDER_CODE'", seedSql);
        Assert.Contains("'EMPTY_CODE'", seedSql);
        Assert.Contains("'AMBIGUOUS_CODE'", seedSql);
    }

    [Fact]
    public void MigrationSql_MustContainAll7UserForeignKeysWithOnDeleteSetNullAndOrderUserIndex()
    {
        string sql = File.ReadAllText(Path.Combine(FindRepoRoot(), "02_DATABASE", "migrations", "001_init_07db_core.sql"));

        (string Table, string Column)[] expectedUserFks =
        [
            ("material_min_max", "updated_by_user_id"),
            ("warehouse_h1_stock", "updated_by_user_id"),
            ("warehouse_h2_stock", "updated_by_user_id"),
            ("orders", "nguoi_dat_user_id"),
            ("import_batches", "imported_by_user_id"),
            ("duplicate_material_queue", "resolved_by_user_id"),
            ("pending_code_materials", "assigned_by_user_id")
        ];

        foreach (var (table, column) in expectedUserFks)
        {
            Match tableMatch = Regex.Match(
                sql,
                $@"CREATE\s+TABLE\s+IF\s+NOT\s+EXISTS\s+{Regex.Escape(table)}\s*\((.*?)\);",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);

            Assert.True(tableMatch.Success, $"Table definition for '{table}' not found.");
            string tableBody = tableMatch.Groups[1].Value;

            bool hasInlineFk = Regex.IsMatch(
                tableBody,
                $@"\b{Regex.Escape(column)}\s+UUID\b[^\r\n,]*REFERENCES\s+users\s*\(\s*user_id\s*\)\s+ON\s+DELETE\s+SET\s+NULL",
                RegexOptions.IgnoreCase);

            bool hasAlterFk = Regex.IsMatch(
                sql,
                $@"ALTER\s+TABLE\s+{Regex.Escape(table)}\b[^;]*FOREIGN\s+KEY\s*\(\s*{Regex.Escape(column)}\s*\)\s+REFERENCES\s+users\s*\(\s*user_id\s*\)\s+ON\s+DELETE\s+SET\s+NULL",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);

            Assert.True(
                hasInlineFk || hasAlterFk,
                $"Expected '{table}.{column}' to have FK -> users(user_id) ON DELETE SET NULL.");
        }

        Assert.Matches(
            new Regex(@"CREATE\s+INDEX\s+IF\s+NOT\s+EXISTS\s+idx_orders_nguoi_dat_user\s+ON\s+orders\s*\(\s*nguoi_dat_user_id\s*\)", RegexOptions.IgnoreCase),
            sql);
    }

    [Fact]
    public void DefaultPermissionsForRole_MustMatch07DatabaseUdMatrix()
    {
        Assert.Equal("VIEW_OVERVIEW", Permissions.ViewOverview);
        Assert.Equal("MANAGE_MATERIALS", Permissions.ManageMaterials);
        Assert.Equal("EDIT_WAREHOUSE_H1", Permissions.EditWarehouseH1);
        Assert.Equal("EDIT_WAREHOUSE_H2", Permissions.EditWarehouseH2);
        Assert.Equal("MANAGE_ORDERS", Permissions.ManageOrders);
        Assert.Equal("CREATE_ORDER", Permissions.CreateOrder);
        Assert.Equal("CREATE_ENGINEER_ORDER", Permissions.CreateEngineerOrder);
        Assert.Equal("VIEW_ORDERS", Permissions.ViewOrders);
        Assert.Equal("RESOLVE_DUPLICATES", Permissions.ResolveDuplicates);
        Assert.Equal("ASSIGN_PENDING_CODES", Permissions.AssignPendingCodes);
        Assert.Equal("MANAGE_ADMIN", Permissions.ManageAdmin);

        Assert.Equal(
            ["VIEW_OVERVIEW", "MANAGE_MATERIALS", "EDIT_WAREHOUSE_H1", "EDIT_WAREHOUSE_H2", "MANAGE_ORDERS", "RESOLVE_DUPLICATES", "ASSIGN_PENDING_CODES", "MANAGE_ADMIN"],
            AdminRepository.DefaultPermissionsForRole("ADMIN", "ALL"));

        Assert.Equal(
            ["VIEW_OVERVIEW", "MANAGE_MATERIALS", "EDIT_WAREHOUSE_H1", "MANAGE_ORDERS", "RESOLVE_DUPLICATES", "ASSIGN_PENDING_CODES"],
            AdminRepository.DefaultPermissionsForRole("MANAGER", "HTMV1"));

        Assert.Equal(
            ["VIEW_OVERVIEW", "MANAGE_MATERIALS", "EDIT_WAREHOUSE_H2", "MANAGE_ORDERS", "RESOLVE_DUPLICATES", "ASSIGN_PENDING_CODES"],
            AdminRepository.DefaultPermissionsForRole("MANAGER", "HTMV2"));

        Assert.Equal(
            ["VIEW_OVERVIEW", "EDIT_WAREHOUSE_H1", "CREATE_ORDER", "ASSIGN_PENDING_CODES"],
            AdminRepository.DefaultPermissionsForRole("STAFF", "HTMV1"));

        Assert.Equal(
            ["VIEW_OVERVIEW", "EDIT_WAREHOUSE_H2", "CREATE_ORDER", "ASSIGN_PENDING_CODES"],
            AdminRepository.DefaultPermissionsForRole("STAFF", "HTMV2"));

        Assert.Equal(
            ["VIEW_OVERVIEW", "CREATE_ENGINEER_ORDER", "VIEW_ORDERS"],
            AdminRepository.DefaultPermissionsForRole("ENGINEER", "ALL"));
    }
}
