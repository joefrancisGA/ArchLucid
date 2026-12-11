using ArchLucid.Application.Findings.FindingVerification;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
using ArchLucid.ArtifactSynthesis.Models;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailCriticalPageBundleReadServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task TryBuildAsync_returns_null_when_buyer_projection_missing()
    {
        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailForBuyerSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);

        RunDetailCriticalPageBundleReadService sut = BuildSut(query: query.Object);

        RunDetailCriticalPageBundleReadModel? result =
            await sut.TryBuildAsync(Scope, RunId, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task TryBuildFromBuyerSummaryProjectionAsync_does_not_reload_buyer_projection()
    {
        RunDetailDto detail = new() { Run = new RunRecord { RunId = RunId } };

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunSummaryDto { RunId = RunId });

        Mock<IAuthorityRunDetailReadService> read = new(MockBehavior.Strict);
        read.Setup(r => r.ToBuyerSummaryResponseAsync(detail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BuyerRunDetailSummaryDto
            {
                Run = new BuyerRunDetailRunDto { RunId = RunId },
            });

        Mock<IFindingVerificationReportQueryService> verification = new(MockBehavior.Strict);
        verification.Setup(v => v.ListArtifactDescriptorsByRunAsync(
                Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArtifactDescriptor>());

        RunDetailCriticalPageBundleReadService sut = BuildSut(
            query: query.Object,
            read: read.Object,
            verification: verification.Object);

        RunDetailCriticalPageBundleReadModel result = await sut.TryBuildFromBuyerSummaryProjectionAsync(
            Scope, RunId, detail, CancellationToken.None);

        result.BuyerSummary.Run.RunId.Should().Be(RunId);
        query.Verify(
            q => q.GetRunDetailForBuyerSummaryAsync(
                It.IsAny<ScopeContext>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryBuildAsync_assembles_buyer_summary_and_fanout_without_manifest()
    {
        RunDetailDto detail = new() { Run = new RunRecord { RunId = RunId } };

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunDetailForBuyerSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(detail);
        query.Setup(q => q.GetRunSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunSummaryDto { RunId = RunId });

        Mock<IAuthorityRunDetailReadService> read = new(MockBehavior.Strict);
        read.Setup(r => r.ToBuyerSummaryResponseAsync(detail, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BuyerRunDetailSummaryDto
            {
                Run = new BuyerRunDetailRunDto { RunId = RunId },
            });

        Mock<IFindingVerificationReportQueryService> verification = new(MockBehavior.Strict);
        verification.Setup(v => v.ListArtifactDescriptorsByRunAsync(
                Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ArtifactDescriptor>());

        RunDetailCriticalPageBundleReadService sut = BuildSut(
            query: query.Object,
            read: read.Object,
            verification: verification.Object);

        RunDetailCriticalPageBundleReadModel? result =
            await sut.TryBuildAsync(Scope, RunId, CancellationToken.None);

        result.Should().NotBeNull();
        result!.BuyerSummary.Run.RunId.Should().Be(RunId);
        result.ProgressSummary.Should().NotBeNull();
        result.ManifestId.Should().BeNull();
        read.VerifyAll();
    }

    private static RunDetailCriticalPageBundleReadService BuildSut(
        IAuthorityQueryService? query = null,
        IAuthorityRunDetailReadService? read = null,
        IArtifactQueryService? artifacts = null,
        IFindingVerificationReportQueryService? verification = null,
        IManifestHashService? hash = null)
    {
        return new RunDetailCriticalPageBundleReadService(
            query ?? Mock.Of<IAuthorityQueryService>(),
            read ?? Mock.Of<IAuthorityRunDetailReadService>(),
            artifacts ?? Mock.Of<IArtifactQueryService>(),
            verification ?? Mock.Of<IFindingVerificationReportQueryService>(),
            hash ?? Mock.Of<IManifestHashService>());
    }
}