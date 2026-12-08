/* FND-186 optional: materialized AI workload identity binding rows per inventory snapshot. */
IF OBJECT_ID(N'dbo.AzureAiWorkloadIdentityBindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AzureAiWorkloadIdentityBindings
    (
        BindingRowId                  UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_AzureAiWorkloadIdentityBindings PRIMARY KEY CLUSTERED,
        SnapshotId                    UNIQUEIDENTIFIER NOT NULL,
        TenantId                      UNIQUEIDENTIFIER NOT NULL,
        WorkloadAzureResourceId       NVARCHAR(1024)    NOT NULL,
        WorkloadAzureResourceIdHash   AS CAST(HASHBYTES('SHA2_256', WorkloadAzureResourceId) AS BINARY(32)) PERSISTED,
        AiWorkloadKind                NVARCHAR(64)      NOT NULL,
        HasIdentityBinding            BIT               NOT NULL,
        IdentityAzureResourceId       NVARCHAR(1024)    NULL,
        BindingProvenance             INT               NULL,
        CONSTRAINT FK_AzureAiWorkloadIdentityBindings_Snapshots
            FOREIGN KEY (SnapshotId) REFERENCES dbo.AzureInventorySnapshots (SnapshotId),
        CONSTRAINT UQ_AzureAiWorkloadIdentityBindings_Tenant_Snapshot_Workload
            UNIQUE (TenantId, SnapshotId, WorkloadAzureResourceIdHash)
    );

    CREATE NONCLUSTERED INDEX IX_AzureAiWorkloadIdentityBindings_Tenant_Snapshot
        ON dbo.AzureAiWorkloadIdentityBindings (TenantId, SnapshotId);
END;
GO