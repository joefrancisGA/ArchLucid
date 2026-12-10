using ArchLucid.Application.Common;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;
using ArchLucid.Core.Persistence.ApplicationPorts.HistoricalRevalidation;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.HistoricalRevalidation;

using Moq;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

using Xunit;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HistoricalProductDefectRegistryTests
{
    private static readonly string Digest = new('a', 64);
    private static readonly string Image = "sha256:" + new string('b', 64);

    [Fact]
    public async Task Confirm_requires_an_image_and_then_rejects_another_image()
    {
        InMemoryHistoricalProductDefectStore store = new();
        HistoricalProductDefectRegistry registry = Registry(store);
        Guid id = Guid.NewGuid();
        Assert.Equal(HistoricalProductDefectWriteOutcome.Created, await registry.CreateDraftAsync(
            id, HistoricalLineage.ComponentKind.Component, "shared", ["1.0.0"], [Digest], Severity.High, "1.0.1", Digest, CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.ImageRequired, await registry.ConfirmAsync(id, CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.Updated, await registry.AddImageAsync(id, ImageBinding(), CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.Confirmed, await registry.ConfirmAsync(id, CancellationToken.None));
        Assert.Equal(HistoricalProductDefectWriteOutcome.AlreadyConfirmed, await registry.AddImageAsync(id, ImageBinding() with { Product = "SecureNow" }, CancellationToken.None));
    }

    [Fact]
    public async Task Authority_admits_only_a_confirmed_defect_for_the_current_operator()
    {
        InMemoryHistoricalProductDefectStore store = new();
        HistoricalProductDefectRegistry registry = Registry(store);
        Guid id = Guid.NewGuid();
        await registry.CreateDraftAsync(
            id, HistoricalLineage.ComponentKind.Component, "shared", ["1.0.0"], [], Severity.Critical, "1.0.1", Digest, CancellationToken.None);
        HistoricalProductDefectCampaignAuthority authority = new(store, Actor(), new InMemoryAssessmentCorrectionSupersessionStore());
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.Null(await authority.AuthorizeAsync(project, id, CancellationToken.None));
        await registry.AddImageAsync(id, ImageBinding(), CancellationToken.None);
        await registry.ConfirmAsync(id, CancellationToken.None);
        IHistoricalCampaignAuthority.AdmissionEvidence? evidence = await authority.AuthorizeAsync(project, id, CancellationToken.None);
        Assert.NotNull(evidence);
        Assert.Equal("operator-1", evidence.ActorId);
        Assert.Equal(id, evidence.Defect.Id);
        Assert.Equal("1.0.1", evidence.Defect.CorrectedVersion);
    }

    [Theory]
    [InlineData(Severity.Critical, true, true)]
    [InlineData(Severity.High, false, true)]
    [InlineData(Severity.Medium, false, false)]
    public async Task Authority_maps_defect_severity_to_campaign_priority(
        Severity severity,
        bool criticalExposure,
        bool customerDecisionAffected)
    {
        HistoricalProductDefectCampaignAuthority authority = new(
            new InMemoryHistoricalProductDefectStore(), Actor(), new InMemoryAssessmentCorrectionSupersessionStore());
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Defect defect = new(
            Guid.NewGuid(),
            new(HistoricalLineage.ComponentKind.Component, "shared", ["1.0.0"], []),
            severity,
            "1.0.1",
            Digest);

        Priority? priority = await authority.ReadPriorityAsync(
            project, defect, HistoricalImpactProjection.Product.Authority, Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(priority);
        Assert.Equal(criticalExposure, priority.CriticalExposure);
        Assert.Equal(customerDecisionAffected, priority.CustomerDecisionAffected);
    }

    [Fact]
    public async Task Authority_does_not_retain_corrected_output_until_retention_authority_exists()
    {
        HistoricalProductDefectCampaignAuthority authority = new(
            new InMemoryHistoricalProductDefectStore(), Actor(), new InMemoryAssessmentCorrectionSupersessionStore());
        ProjectScopeKey project = ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Guid? retained = await authority.RetainCorrectedOutputAsync(
            project, null!, null!, null!, null!, Digest, CancellationToken.None);
        Assert.Null(retained);
    }

    private static HistoricalProductDefectRegistry Registry(IHistoricalProductDefectStore store) =>
        new(store, Actor(), TimeProvider.System);

    private static IActorContext Actor()
    {
        Mock<IActorContext> actor = new();
        actor.Setup(item => item.GetActorId()).Returns("operator-1");
        return actor.Object;
    }

    private static HistoricalProductDefectImageBinding ImageBinding() => new(
        "ArchLucid", "RecordedTyped", Image, "engine", "runtime", "dependency", "config", "schema", "canonical");
}
