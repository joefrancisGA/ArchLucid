using ArchLucid.Application.Common;
using ArchLucid.Application.Replay.Historical.Campaigns;
using ArchLucid.Application.Replay.Historical;
using ArchLucid.Application.Replay.Historical.Execution;
using ArchLucid.Core.Analysis.HistoricalImpact;
using ArchLucid.Core.Analysis.HistoricalRevalidation;
using ArchLucid.Persistence.HistoricalRevalidation;

using static ArchLucid.Core.Analysis.HistoricalRevalidation.HistoricalCampaign;

using Xunit;

namespace ArchLucid.Application.Tests.Replay.Campaigns;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class HistoricalProductDefectReplayImageCatalogTests
{
    private static readonly string Digest = new('a', 64);
    private static readonly string Image = "sha256:" + new string('b', 64);

    [Fact]
    public async Task Catalog_lists_only_confirmed_defect_image_bindings()
    {
        InMemoryHistoricalProductDefectStore store = new();
        HistoricalProductDefectRegistry registry = new(store, Actor(), TimeProvider.System);
        HistoricalProductDefectReplayImageCatalog catalog = new(store);
        Guid draftId = Guid.NewGuid();
        Guid confirmedId = Guid.NewGuid();

        await registry.CreateDraftAsync(
            draftId, HistoricalLineage.ComponentKind.Component, "shared", ["1.0.0"], [Digest], Severity.High, "1.0.1", Digest, CancellationToken.None);
        await registry.AddImageAsync(draftId, ImageBinding(), CancellationToken.None);

        await registry.CreateDraftAsync(
            confirmedId, HistoricalLineage.ComponentKind.Component, "shared", ["1.0.0"], [Digest], Severity.Critical, "1.0.2", Digest, CancellationToken.None);
        await registry.AddImageAsync(confirmedId, ImageBinding() with { Product = "SecureNow" }, CancellationToken.None);
        await registry.ConfirmAsync(confirmedId, CancellationToken.None);

        IReadOnlyList<RecordedReplayImage> approved = await catalog.ListApprovedAsync(CancellationToken.None);
        RecordedReplayImage row = Assert.Single(approved);

        Assert.Equal(HistoricalReplayProduct.SecureNow, row.Product);
        Assert.Equal(Image, row.ImageId);
    }

    private static IActorContext Actor()
    {
        Moq.Mock<IActorContext> actor = new();
        actor.Setup(item => item.GetActorId()).Returns("operator-1");
        return actor.Object;
    }

    private static HistoricalProductDefectImageBinding ImageBinding() => new(
        "ArchLucid", "RecordedTyped", Image, "engine", "runtime", "dependency", "config", "schema", "canonical");
}