using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Queries;

using Moq;

namespace ArchLucid.Api.Tests.Security;

/// <summary>
/// FND-122 mounted read path: instance query composes <see cref="SignedRemediationTimingAdvisoryReader"/> without implying dossier recovery alone is sufficient.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RemediationInstanceTimingAdvisoryMountTests
{
    private const string Recommendation = "Apply the reviewed change in the approved maintenance window.";

    [Fact]
    public async Task Instance_detail_reads_signed_rehearsal_through_the_timing_advisory_reader()
    {
        using SignedRemediationTimingAdvisoryReaderTests.Fixture spool = new();
        var rehearsal = await spool.RehearseAsync();
        spool.Publish(rehearsal);

        Guid instanceId = rehearsal.InstanceId;
        Guid targetId = rehearsal.TargetId;
        var project = spool.Project;
        var scope = new ScopeContext
        {
            TenantId = project.TenantId,
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId,
        };
        var instance = new RemediationInstanceRecord
        {
            InstanceId = instanceId,
            TenantId = project.TenantId,
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId,
            FindingId = Guid.NewGuid(),
            PatternId = Guid.NewGuid(),
            PatternVersionId = rehearsal.PatternVersionId,
            CloudResourceId = targetId,
            Status = RemediationInstanceStatus.Classified,
            PathNarrativeJson = RemediationPathNarrativeJson.Serialize(new RemediationPathNarrative
            {
                RecommendedChange = Recommendation,
            }),
        };

        var repository = new Mock<IRemediationInstanceRepository>();
        repository.Setup(r => r.TryGetByIdInScopeAsync(project, instanceId, It.IsAny<CancellationToken>())).ReturnsAsync(instance);
        repository.Setup(r => r.ListEvidenceByInstanceInScopeAsync(project, instanceId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Mock<IOperationalSecurityFindingRepository> findings = new();
        findings.Setup(r => r.ListByIdsInScopeAsync(project, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IVerifiedRemediationControlAssociationRepository> associations = new();
        associations.Setup(r => r.ListByInstanceAsync(project, instanceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var service = new RemediationInstanceQueryService(
            new ProjectScopedRemediationInstanceRepositoryAdapter(repository.Object),
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(findings.Object),
            new Mock<IRemediationPatternMatchRepository>().Object,
            new Mock<IAuditManualEvidenceRepository>().Object,
            new Mock<IAuthorityQueryService>().Object,
            new Mock<IManifestHashService>().Object,
            associations.Object,
            spool.Reader);

        var detail = await service.TryGetInstanceAsync(scope, instanceId, CancellationToken.None);
        Assert.NotNull(detail);
        Assert.NotNull(detail.TimingAdvisory);
        Assert.True(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.Equal("Current", detail.TimingAdvisory.Rollback);
    }

    [Fact]
    public async Task Instance_detail_omits_timing_advisory_when_rehearsal_is_absent()
    {
        using SignedRemediationTimingAdvisoryReaderTests.Fixture spool = new();
        var rehearsal = await spool.RehearseAsync();
        Guid instanceId = rehearsal.InstanceId;
        var project = spool.Project;

        var scope = new ScopeContext
        {
            TenantId = project.TenantId,
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId,
        };
        var instance = new RemediationInstanceRecord
        {
            InstanceId = instanceId,
            TenantId = project.TenantId,
            WorkspaceId = project.WorkspaceId,
            ProjectId = project.ProjectId,
            FindingId = Guid.NewGuid(),
            PatternId = Guid.NewGuid(),
            PatternVersionId = rehearsal.PatternVersionId,
            CloudResourceId = rehearsal.TargetId,
            Status = RemediationInstanceStatus.Classified,
            PathNarrativeJson = RemediationPathNarrativeJson.Serialize(new RemediationPathNarrative
            {
                RecommendedChange = Recommendation,
            }),
        };

        var repository = new Mock<IRemediationInstanceRepository>();
        repository.Setup(r => r.TryGetByIdInScopeAsync(project, instanceId, It.IsAny<CancellationToken>())).ReturnsAsync(instance);
        repository.Setup(r => r.ListEvidenceByInstanceInScopeAsync(project, instanceId, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        Mock<IOperationalSecurityFindingRepository> findings = new();
        findings.Setup(r => r.ListByIdsInScopeAsync(project, It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        Mock<IVerifiedRemediationControlAssociationRepository> associations = new();
        associations.Setup(r => r.ListByInstanceAsync(project, instanceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var service = new RemediationInstanceQueryService(
            new ProjectScopedRemediationInstanceRepositoryAdapter(repository.Object),
            new ProjectScopedOperationalSecurityFindingRepositoryAdapter(findings.Object),
            new Mock<IRemediationPatternMatchRepository>().Object,
            new Mock<IAuditManualEvidenceRepository>().Object,
            new Mock<IAuthorityQueryService>().Object,
            new Mock<IManifestHashService>().Object,
            associations.Object,
            spool.Reader);

        var detail = await service.TryGetInstanceAsync(scope, instanceId, CancellationToken.None);
        Assert.NotNull(detail);
        Assert.NotNull(detail.TimingAdvisory);
        Assert.Equal("Unverified", detail.TimingAdvisory.Rollback);
        Assert.False(detail.TimingAdvisory.TimingAndRollbackReady);
        Assert.True(OperationalPlanTimingRollbackHonesty.RecoveryReceiptEstablishedButExecutionNotReady(
            true, detail.TimingAdvisory.TimingAndRollbackReady));
    }
}