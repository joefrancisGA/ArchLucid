using ArchLucid.Core.Manifest;
using ArchLucid.Persistence.Coordination.Replay;

using FluentAssertions;

using Moq;

namespace ArchLucid.Persistence.Tests.Coordination.Replay;

[Trait("Category", "Unit")]
public sealed class AuthorityReplaySealedManifestHashGuardTests
{
    [Fact]
    public void EnsureRunSealedManifestHashOrThrow_rejects_missing_manifest()
    {
        Mock<IManifestHashService> hashService = new(MockBehavior.Strict);

        Action act = () => AuthorityReplaySealedManifestHashGuard.EnsureRunSealedManifestHashOrThrow(
            null, "run-1", hashService.Object);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*golden manifest is missing*");
    }

    [Fact]
    public void EnsureRunSealedManifestHashOrThrow_rejects_hash_mismatch()
    {
        ManifestDocument manifest = new()
        {
            ManifestHash = "sealed-hash",
        };
        Mock<IManifestHashService> hashService = new();
        hashService.Setup(service => service.ComputeHash(manifest)).Returns("computed-hash");

        Action act = () => AuthorityReplaySealedManifestHashGuard.EnsureRunSealedManifestHashOrThrow(
            manifest, "run-1", hashService.Object);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*hash does not verify*");
    }

    [Fact]
    public void EnsureRunSealedManifestHashOrThrow_accepts_matching_hash_case_insensitive()
    {
        ManifestDocument manifest = new()
        {
            ManifestHash = "Sealed-Hash",
        };
        Mock<IManifestHashService> hashService = new();
        hashService.Setup(service => service.ComputeHash(manifest)).Returns("sealed-hash");

        Action act = () => AuthorityReplaySealedManifestHashGuard.EnsureRunSealedManifestHashOrThrow(
            manifest, "run-1", hashService.Object);

        act.Should().NotThrow();
    }
}
