using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Moq;

namespace ArchLucid.Persistence.Tests.Orchestration.AnalysisRecovery;

[Trait("Category", "Unit")]
public sealed class InMemorySecureNowAnalysisRecoveryJobsTests
{
    private const string Version = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public async Task Admit_is_idempotent_and_records_a_matching_outcome()
    {
        (InMemorySecureNowAnalysisRecoveryJobs sut, ProjectScopeKey project, Guid snapshot, DateTime now) = CreateSut();
        SecureNowAnalysisRecoveryJob first = await sut.AdmitAsync(
            project, snapshot, "sub", fullRecompute: false, Version, now, now.AddMinutes(5), CancellationToken.None);
        SecureNowAnalysisRecoveryJob duplicate = await sut.AdmitAsync(
            project, snapshot, "changed", fullRecompute: true, "other", now, now.AddHours(1), CancellationToken.None);
        Assert.Equal(first.DeadlineUtc, duplicate.DeadlineUtc);
        Assert.Equal(Version, duplicate.InputVersion);
        Assert.Null(duplicate.Outcome);
        IReadOnlyList<SecureNowAnalysisRecoveryJob> pending = await sut.ListPendingAsync(project.TenantId, CancellationToken.None);
        Assert.Contains(pending, job => job.SnapshotId == snapshot);
        await sut.RecordOutcomeAsync(new SecureNowAnalysisRecoveryJob
        {
            TenantId = project.TenantId,
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId,
            SnapshotId = snapshot,
            InputVersion = "stale"
        }, "succeeded", CancellationToken.None);
        Assert.Null((await sut.TryGetAsync(project, snapshot, CancellationToken.None))!.Outcome);
        await sut.RecordOutcomeAsync(first, "succeeded", CancellationToken.None);
        Assert.Equal("succeeded", (await sut.TryGetAsync(project, snapshot, CancellationToken.None))!.Outcome);
    }

    [Fact]
    public async Task Reconcile_is_empty_for_in_memory_and_rejects_a_project_scope()
    {
        (InMemorySecureNowAnalysisRecoveryJobs sut, ProjectScopeKey project, Guid snapshot, DateTime now) = CreateSut();
        _ = snapshot;
        _ = now;
        SecureNowAnalysisRecoveryAdmission admission = new(Version, FullRecompute: false, RunTimeoutSeconds: 30);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ReconcileInventoryAdmissionsAsync(project.TenantId, admission, CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sut.ListPendingAsync(Guid.NewGuid(), CancellationToken.None));
        CancellationToken canceled = new(canceled: true);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sut.TryGetAsync(project, Guid.NewGuid(), canceled));
        await Assert.ThrowsAsync<ArgumentException>(() => sut.AdmitAsync(
            project, Guid.Empty, null, false, Version, now, now.AddMinutes(1), CancellationToken.None));
    }

    [Fact]
    public async Task Tenant_worker_reconcile_returns_no_inventory_admissions()
    {
        ScopeContext worker = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.Empty, ProjectId = Guid.Empty };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(worker);
        InMemorySecureNowAnalysisRecoveryJobs sut = new(scopes.Object);
        IReadOnlyList<SecureNowAnalysisRecoveryJob> recovered = await sut.ReconcileInventoryAdmissionsAsync(
            worker.TenantId, new SecureNowAnalysisRecoveryAdmission(Version, false, 30), CancellationToken.None);
        Assert.Empty(recovered);
    }

    private static (InMemorySecureNowAnalysisRecoveryJobs Sut, ProjectScopeKey Project, Guid Snapshot, DateTime Now)
        CreateSut()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid()
        };
        Mock<IScopeContextProvider> scopes = new();
        scopes.Setup(provider => provider.GetCurrentScope()).Returns(scope);

        return (new InMemorySecureNowAnalysisRecoveryJobs(scopes.Object), ProjectScopeKey.From(scope), Guid.NewGuid(),
            DateTime.UtcNow);
    }
}
