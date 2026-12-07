using ArchLucid.Application.Integration;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Integration;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunIntegrationEventManifestHashResolverTests
{
    private static readonly Guid RunId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        WorkspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222"),
        ProjectId = Guid.Parse("33333333-3333-3333-3333-333333333333"),
    };

    [Fact]
    public void ResolvePipelineManifestHashForIntegrationEvent_returns_precomputed_hash_without_authority_query()
    {
        ManifestDocument manifest = new()
        {
            ManifestId = Guid.NewGuid(),
            ManifestHash = "sha256:pipeline-precomputed",
        };

        Mock<IManifestHashService> hashService = new();

        string hash = RunIntegrationEventManifestHashResolver.ResolvePipelineManifestHashForIntegrationEvent(
            manifest,
            hashService.Object);

        hash.Should().Be("sha256:pipeline-precomputed");
        hashService.Verify(x => x.ComputeHash(It.IsAny<ManifestDocument>()), Times.Never);
    }

    [Fact]
    public void ResolvePipelineManifestHashForIntegrationEvent_computes_when_hash_missing()
    {
        ManifestDocument manifest = new() { ManifestId = Guid.NewGuid() };

        Mock<IManifestHashService> hashService = new();
        hashService.Setup(x => x.ComputeHash(manifest)).Returns("sha256:computed");

        string hash = RunIntegrationEventManifestHashResolver.ResolvePipelineManifestHashForIntegrationEvent(
            manifest,
            hashService.Object);

        hash.Should().Be("sha256:computed");
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashAsync_empty_run_returns_null_without_authority_query()
    {
        Mock<IAuthorityQueryService> authority = new();
        Mock<IManifestHashService> hashService = new();

        string? hash = await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashAsync(
            Guid.Empty,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        hash.Should().BeNull();
        authority.Verify(
            x => x.GetRunDetailForManifestCompareAsync(
                It.IsAny<ScopeContext>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashAsync_returns_verified_golden_hash()
    {
        const string sealedHash = "sha256:sealed-ok";
        ManifestDocument golden = new()
        {
            ManifestId = Guid.NewGuid(),
            ManifestHash = sealedHash,
        };

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = golden });

        Mock<IManifestHashService> hashService = new();
        hashService.Setup(x => x.ComputeHash(golden)).Returns(sealedHash);

        string? hash = await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        hash.Should().Be(sealedHash);
        authority.Verify(
            x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashAsync_throws_when_golden_manifest_missing()
    {
        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);

        Mock<IManifestHashService> hashService = new();

        Func<Task> act = async () => await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashOrNullAsync_swallows_conflict_and_returns_null()
    {
        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunDetailDto?)null);

        Mock<IManifestHashService> hashService = new();

        string? hash = await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashOrNullAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        hash.Should().BeNull();
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashWhenCommittedOrNullAsync_returns_null_before_golden_commit()
    {
        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = null });

        Mock<IManifestHashService> hashService = new();

        string? hash = await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashWhenCommittedOrNullAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        hash.Should().BeNull();
        hashService.Verify(x => x.ComputeHash(It.IsAny<ManifestDocument>()), Times.Never);
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashWhenCommittedOrNullAsync_verifies_when_golden_present()
    {
        const string sealedHash = "sha256:committed";
        ManifestDocument golden = new()
        {
            ManifestId = Guid.NewGuid(),
            ManifestHash = sealedHash,
        };

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = golden });

        Mock<IManifestHashService> hashService = new();
        hashService.Setup(x => x.ComputeHash(golden)).Returns(sealedHash);

        string? hash = await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashWhenCommittedOrNullAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        hash.Should().Be(sealedHash);
    }

    [Fact]
    public async Task TryResolveVerifiedManifestHashAsync_throws_when_hash_mismatch()
    {
        ManifestDocument golden = new()
        {
            ManifestId = Guid.NewGuid(),
            ManifestHash = "sha256:stored",
        };

        Mock<IAuthorityQueryService> authority = new();
        authority
            .Setup(x => x.GetRunDetailForManifestCompareAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunDetailDto { GoldenManifest = golden });

        Mock<IManifestHashService> hashService = new();
        hashService.Setup(x => x.ComputeHash(golden)).Returns("sha256:recomputed-different");

        Func<Task> act = async () => await RunIntegrationEventManifestHashResolver.TryResolveVerifiedManifestHashAsync(
            RunId,
            Scope,
            authority.Object,
            hashService.Object,
            CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*does not match recomputed hash*");
    }
}
