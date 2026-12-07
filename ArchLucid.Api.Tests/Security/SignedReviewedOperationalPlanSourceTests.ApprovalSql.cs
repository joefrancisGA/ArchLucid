using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.TestSupport;

using Dapper;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests.Security;

[Collection("ArchLucidEnvMutation")]
[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed class Fnd122SignedApprovalSqlTests
{
    [SkippableFact]
    public async Task Signed_approval_persists_one_receipt_but_withdrawal_after_committed_intent_persists_none()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        await using GreenfieldSqlApiFactory catalog = new();
        await catalog.InitializeAsync();
        using var storage = catalog.Services.CreateScope();
        var auditRows = storage.ServiceProvider.GetRequiredService<IAuditRepository>();
        var instances = storage.ServiceProvider.GetRequiredService<IProjectScopedRemediationInstanceRepository>();
        await SignedReviewedOperationalPlanSourceTests.RunApprovalScenarioAsync("current", instances, auditRows, SeedAsync);
        await SignedReviewedOperationalPlanSourceTests.RunApprovalScenarioAsync("withdrawn-after-audit", instances, auditRows, SeedAsync);
        await SignedReviewedOperationalPlanSourceTests.RunApprovalScenarioAsync("expired-after-audit", instances, auditRows, SeedAsync);
        await SignedReviewedOperationalPlanSourceTests.RunApprovalScenarioAsync("expired-before-review", instances, auditRows, SeedAsync);
        await SignedReviewedOperationalPlanSourceTests.RunApprovalScenarioAsync("plan-owner", instances, auditRows, SeedAsync);

        Task SeedAsync(RemediationInstanceRecord row) => SeedSqlApprovalAsync(catalog.SqlConnectionString, row);
    }

    private static async Task SeedSqlApprovalAsync(string connectionString, RemediationInstanceRecord row)
    {
        await GreenfieldIntegrationTenantScope.EnsureScopeAsync(connectionString,
            new(row.TenantId, row.WorkspaceId, row.ProjectId));
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync();
        // Seed an already-preflighted fixture as the disposable catalog owner. The
        // application create procedure accepts Classified only, by design.
        await connection.ExecuteAsync(
            """
            INSERT INTO dbo.OperationalSecurityFindings
                (FindingId, TenantId, WorkspaceId, ProjectId, Provider, SourceSystem, SourceFindingId,
                 CloudResourceId, Title, FirstObservedUtc, LastObservedUtc, Status, PayloadHashSha256, CreatedUtc, UpdatedUtc)
            VALUES (@FindingId, @TenantId, @WorkspaceId, @ProjectId, @Provider, N'fnd122', @SourceFindingId,
                    @CloudResourceId, N'FND-122 fixture', @CreatedUtc, @CreatedUtc, @OpenStatus, @PayloadHash, @CreatedUtc, @CreatedUtc);
            INSERT INTO dbo.RemediationPatterns
                (PatternId, TenantId, PatternKey, DisplayName, CreatedByActorKey, CreatedUtc, UpdatedUtc)
            VALUES (@PatternId, @TenantId, @PatternKey, N'FND-122 fixture', N'author', @CreatedUtc, @CreatedUtc);
            INSERT INTO dbo.RemediationPatternVersions
                (VersionId, PatternId, TenantId, Version, Status, ControlObjective, ContentJson, AutomationLevel,
                 AuthorActorKey, ApprovedByActorKey, ApprovedUtc, CreatedUtc, UpdatedUtc)
            VALUES (@PatternVersionId, @PatternId, @TenantId, @FrozenPatternVersion, @VersionStatus, N'Fixture', N'{}',
                    @AutomationLevel, N'author', N'pattern-approver', @CreatedUtc, @CreatedUtc, @CreatedUtc);
            INSERT INTO dbo.RemediationInstances
                (InstanceId, TenantId, WorkspaceId, ProjectId, FindingId, PatternId, PatternVersionId, PatternKey, FrozenPatternVersion,
                 AutomationLevel, Status, CloudResourceId, PreflightSnapshotId, PreflightResultJson, CreatedByActorKey, CreatedUtc, UpdatedUtc)
            VALUES (@InstanceId, @TenantId, @WorkspaceId, @ProjectId, @FindingId, @PatternId, @PatternVersionId, @PatternKey, @FrozenPatternVersion,
                    @AutomationLevel, @InstanceStatus, @CloudResourceId, @PreflightSnapshotId, @PreflightResultJson, @CreatedByActorKey,
                    @CreatedUtc, @UpdatedUtc);
            """,
            new
            {
                row.FindingId, row.TenantId, row.WorkspaceId, row.ProjectId, row.CloudResourceId, row.CreatedUtc,
                row.PatternId, row.PatternKey, row.PatternVersionId, row.FrozenPatternVersion,
                row.InstanceId, row.PreflightSnapshotId, row.PreflightResultJson, row.CreatedByActorKey, row.UpdatedUtc,
                InstanceStatus = (int)row.Status,
                Provider = (int)ArchLucid.Contracts.Common.CloudProvider.Azure, SourceFindingId = row.FindingId.ToString("N"),
                OpenStatus = (int)OperationalSecurityFindingStatus.Open, PayloadHash = new byte[32],
                VersionStatus = (int)RemediationPatternStatus.Approved, AutomationLevel = (int)row.AutomationLevel,
            });
    }
}
