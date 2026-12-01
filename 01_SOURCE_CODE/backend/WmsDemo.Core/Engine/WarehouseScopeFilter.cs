namespace WmsDemo.Core.Engine;

public static class WarehouseScopeFilter
{
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        return raw.Trim().ToUpperInvariant() switch
        {
            "H1" or "HTMV1" => "H1",
            "H2" or "HTMV2" => "H2",
            "ALL" or "TAT_CA" or "TẤT CẢ" => null,
            _ => null
        };
    }

    /// <summary>
    /// Predicate for materials (m) joined with warehouse_h1_stock (h1) and warehouse_h2_stock (h2).
    /// When H1 is selected: returns materials belonging to H1 OR shared (H1 & H2); excludes H2-only.
    /// When H2 is selected: returns materials belonging to H2 OR shared (H1 & H2); excludes H1-only.
    /// </summary>
    public static string? BuildMaterialScopeSql(string? warehouse, string mAlias = "m", string h1Alias = "h1", string h2Alias = "h2")
    {
        string? normalized = Normalize(warehouse);
        if (normalized == "H1")
        {
            return $"""
                (
                    EXISTS (SELECT 1 FROM material_plant_profiles mpp_s WHERE mpp_s.ma_vat_tu = {mAlias}.ma_vat_tu AND mpp_s.plant_code = 'H1')
                    OR COALESCE({h1Alias}.ton_kho_h1, 0) > 0
                    OR NULLIF(TRIM(COALESCE({h1Alias}.vi_tri, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h1Alias}.muc_dich, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h1Alias}.nguoi_dat, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h1Alias}.nhom, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h1Alias}.phan_loai, '')), '') IS NOT NULL
                )
                """;
        }

        if (normalized == "H2")
        {
            return $"""
                (
                    EXISTS (SELECT 1 FROM material_plant_profiles mpp_s WHERE mpp_s.ma_vat_tu = {mAlias}.ma_vat_tu AND mpp_s.plant_code = 'H2')
                    OR COALESCE({h2Alias}.ton_kho_h2, 0) > 0
                    OR NULLIF(TRIM(COALESCE({h2Alias}.vi_tri, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h2Alias}.muc_dich, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h2Alias}.nguoi_dat, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h2Alias}.nhom, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h2Alias}.md, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({h2Alias}.phan_loai, '')), '') IS NOT NULL
                )
                """;
        }

        return null;
    }

    public static string? BuildTheKhoScopeSql(string? warehouse, string vAlias = "v")
    {
        string? normalized = Normalize(warehouse);
        if (normalized == "H1")
        {
            return $"""
                (
                    EXISTS (SELECT 1 FROM material_plant_profiles mpp_s WHERE mpp_s.ma_vat_tu = {vAlias}.ma_vat_tu AND mpp_s.plant_code = 'H1')
                    OR COALESCE({vAlias}.ton_kho_h1, 0) > 0
                    OR NULLIF(TRIM(COALESCE({vAlias}.h1_vi_tri, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h1_muc_dich, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h1_nguoi_dat, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h1_nhom, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h1_phan_loai, '')), '') IS NOT NULL
                )
                """;
        }

        if (normalized == "H2")
        {
            return $"""
                (
                    EXISTS (SELECT 1 FROM material_plant_profiles mpp_s WHERE mpp_s.ma_vat_tu = {vAlias}.ma_vat_tu AND mpp_s.plant_code = 'H2')
                    OR COALESCE({vAlias}.ton_kho_h2, 0) > 0
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_vi_tri, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_muc_dich, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_nguoi_dat, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_nhom, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_md, '')), '') IS NOT NULL
                    OR NULLIF(TRIM(COALESCE({vAlias}.h2_phan_loai, '')), '') IS NOT NULL
                )
                """;
        }

        return null;
    }

    public static string? BuildStagingQueueScopeSql(string? warehouse, string qAlias, string bAlias = "b")
    {
        string? normalized = Normalize(warehouse);
        if (normalized == "H1")
        {
            return $"""
                (
                    UPPER(COALESCE({bAlias}.file_name, '')) LIKE '%H1%'
                    OR UPPER(COALESCE({bAlias}.source_type, '')) = 'THE_KHO_TONG'
                    OR UPPER(COALESCE({qAlias}.raw_payload->>'plant_code', '')) IN ('H1', 'ALL')
                    OR (COALESCE({qAlias}.raw_payload->>'ton_kho_h1', '') ~ '^[0-9]+(\.[0-9]+)?$' AND ({qAlias}.raw_payload->>'ton_kho_h1')::numeric > 0)
                )
                """;
        }

        if (normalized == "H2")
        {
            return $"""
                (
                    UPPER(COALESCE({bAlias}.file_name, '')) LIKE '%H2%'
                    OR UPPER(COALESCE({bAlias}.source_type, '')) = 'THE_KHO_TONG'
                    OR UPPER(COALESCE({qAlias}.raw_payload->>'plant_code', '')) IN ('H2', 'ALL')
                    OR (COALESCE({qAlias}.raw_payload->>'ton_kho_h2', '') ~ '^[0-9]+(\.[0-9]+)?$' AND ({qAlias}.raw_payload->>'ton_kho_h2')::numeric > 0)
                )
                """;
        }

        return null;
    }
}
