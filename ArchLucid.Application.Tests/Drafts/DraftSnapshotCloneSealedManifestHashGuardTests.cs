using ArchLucid.Application.Drafts;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using Moq;

namespace ArchLucid.Application.Tests.Drafts;

[Trait("Category", "Unit")]
public sealed class DraftSnapshotCloneSealedManifestHashGuardTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task Missing_or_invalid_spawned_run_id_conflicts_before_lookup(string? spawnedRunId)
    {
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IManifestHashService> manifestHash = new(MockBehavior.Strict);

        await Assert.ThrowsAsync<ConflictException>(() =>
            DraftSnapshotCloneSealedManifestHashGuard.EnsureSpawnedRunSealedManifestHashOrThrowAsync(
                spawnedRunId, new ScopeContext(), authority.Object, manifestHash.Object, CancellationToken.None));

        authority.VerifyNoOtherCalls();
        manifestHash.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Valid_spawned_run_id_still_requires_a_scoped_manifest()
    {
        Guid runId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        ScopeContext scope = new();
        using CancellationTokenSource cts = new();
        CancellationToken cancellationToken = cts.Token;
        Mock<IAuthorityQueryService> authority = new(MockBehavior.Strict);
        Mock<IManifestHashService> manifestHash = new(MockBehavior.Strict);
        authority
            .Setup(service => service.GetRunDetailForManifestCompareAsync(scope, runId, cancellationToken))
            .ReturnsAsync((RunDetailDto?)null);

        ConflictException error = await Assert.ThrowsAsync<ConflictException>(() =>
            DraftSnapshotCloneSealedManifestHashGuard.EnsureSpawnedRunSealedManifestHashOrThrowAsync(
                $" {runId:D} ", scope, authority.Object, manifestHash.Object, cancellationToken));

        Assert.Contains("committed golden manifest is missing", error.Message, StringComparison.Ordinal);
        authority.Verify(service => service.GetRunDetailForManifestCompareAsync(scope, runId, cancellationToken), Times.Once);
        manifestHash.VerifyNoOtherCalls();
    }
}
