namespace ArchLucid.Persistence.Data.Infrastructure;

/// <summary>Curated system-catalog sentinels aligned with <c>ArchLucid.System.sql</c>.</summary>
public static class SystemSchemaSentinelManifest
{
    public static IReadOnlyList<SchemaSentinelExpectation> Expectations { get; } =
    [
        new SchemaSentinelExpectation
        {
            TableName = "Tenants",
            Columns =
            [
                new SchemaSentinelColumn { ColumnName = "Id", SqlDataType = "uniqueidentifier" },
                new SchemaSentinelColumn { ColumnName = "Slug", SqlDataType = "nvarchar" },
            ],
            IndexNames = ["UQ_Tenants_Slug"],
        },
        new SchemaSentinelExpectation
        {
            TableName = "TenantDatabaseBindings",
            Columns =
            [
                new SchemaSentinelColumn { ColumnName = "TenantId", SqlDataType = "uniqueidentifier" },
                new SchemaSentinelColumn { ColumnName = "SqlLogicalDatabaseName", SqlDataType = "nvarchar" },
            ],
            IndexNames = ["IX_TenantDatabaseBindings_ProvisioningState"],
        },
        new SchemaSentinelExpectation
        {
            TableName = "WarmTenantCatalogStandby",
            Columns =
            [
                new SchemaSentinelColumn { ColumnName = "StandbyId", SqlDataType = "uniqueidentifier" },
                new SchemaSentinelColumn { ColumnName = "SqlLogicalDatabaseName", SqlDataType = "nvarchar" },
            ],
            IndexNames = ["UQ_WarmTenantCatalogStandby_DbName", "IX_WarmTenantCatalogStandby_Unclaimed"],
        },
        new SchemaSentinelExpectation
        {
            TableName = "ProviderQualityState",
            Columns =
            [
                new SchemaSentinelColumn { ColumnName = "DeploymentKey", SqlDataType = "char" },
                new SchemaSentinelColumn { ColumnName = "StateJson", SqlDataType = "nvarchar" },
            ],
            IndexNames = ["PK_ProviderQualityState"],
        },
        new SchemaSentinelExpectation
        {
            TableName = "HistoricalProductDefects",
            Columns =
            [
                new SchemaSentinelColumn { ColumnName = "DefectId", SqlDataType = "uniqueidentifier" },
                new SchemaSentinelColumn { ColumnName = "Status", SqlDataType = "nvarchar" },
            ],
            IndexNames = ["PK_HistoricalProductDefects"],
        },
    ];
}
