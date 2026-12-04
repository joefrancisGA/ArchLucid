/*
  448: Tenant-authored approved-architecture registry (golden-path / approved-technology library).

  RLS: not applied — tenant/workspace/project triple enforced in repository SQL via ScopeContext.
*/
IF OBJECT_ID(N'dbo.ApprovedArchitectureRegistryEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ApprovedArchitectureRegistryEntries
    (
        EntryId         UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT PK_ApprovedArchitectureRegistryEntries PRIMARY KEY,
        TenantId        UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId     UNIQUEIDENTIFIER NOT NULL,
        ProjectId       UNIQUEIDENTIFIER NOT NULL,
        DisplayName     NVARCHAR(200)    NOT NULL,
        Summary         NVARCHAR(2000)   NULL,
        TechnologyName  NVARCHAR(200)    NOT NULL,
        Status          NVARCHAR(32)     NOT NULL,
        CreatedUtc      DATETIME2(7)     NOT NULL,
        UpdatedUtc      DATETIME2(7)     NOT NULL,
        CONSTRAINT CK_ApprovedArchitectureRegistryEntries_Status CHECK (Status IN (N'Approved', N'Retired'))
    );

    CREATE NONCLUSTERED INDEX IX_ApprovedArchitectureRegistryEntries_Scope
        ON dbo.ApprovedArchitectureRegistryEntries (TenantId, WorkspaceId, ProjectId);
END;
GO
