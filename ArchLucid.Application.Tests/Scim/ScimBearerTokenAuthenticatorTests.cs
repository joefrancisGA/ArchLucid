using System.Text;

using ArchLucid.Application.Scim.Tokens;
using ArchLucid.Core.Codecs;
using ArchLucid.Core.Scim;
using ArchLucid.Core.Scim.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Scim;

[Trait("Category", "Unit")]
public sealed class ScimBearerTokenAuthenticatorTests
{
    private static string BuildPlaintextToken(string publicLookupKey, byte[] secretBytes) =>
        $"archlucid_scim.{publicLookupKey}.{Base64UrlCodec.Encode(secretBytes)}";

    [Fact]
    public async Task TryAuthenticateAsync_returns_null_when_secret_segment_contains_interior_whitespace()
    {
        const string publicLookupKey = "lookup-key";
        Mock<IScimTenantTokenRepository> tokens = new();
        tokens
            .Setup(repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScimTokenRow?)null);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync(
            "archlucid_scim.lookup-key.dGVz dGE=",
            CancellationToken.None);

        result.Should().BeNull("interior whitespace must not authenticate as a valid SCIM bearer secret.");
        tokens.Verify(
            repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryAuthenticateAsync_returns_null_when_public_lookup_key_contains_interior_whitespace()
    {
        const string publicLookupKey = "look up-key";
        Mock<IScimTenantTokenRepository> tokens = new();
        tokens
            .Setup(repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScimTokenRow?)null);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync(
            "archlucid_scim.look up-key.dGVzdA==",
            CancellationToken.None);

        result.Should().BeNull("whitespace inside the lookup key segment is not a supported token shape.");
        tokens.Verify(
            repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryAuthenticateAsync_returns_null_and_skips_repository_when_token_prefix_is_invalid()
    {
        Mock<IScimTenantTokenRepository> tokens = new(MockBehavior.Strict);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync("not-archlucid-scim-token", CancellationToken.None);

        result.Should().BeNull();
        tokens.Verify(
            repository => repository.FindActiveByPublicLookupKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task TryAuthenticateAsync_returns_null_when_no_active_row_matches_public_lookup_key()
    {
        const string publicLookupKey = "lookup-key";
        byte[] secretBytes = Encoding.UTF8.GetBytes("tenant-scim-secret");
        Mock<IScimTenantTokenRepository> tokens = new();
        tokens
            .Setup(repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((ScimTokenRow?)null);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync(
            BuildPlaintextToken(publicLookupKey, secretBytes),
            CancellationToken.None);

        result.Should().BeNull();
        tokens.Verify(
            repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryAuthenticateAsync_returns_tenant_and_row_when_secret_verifies()
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid tokenRowId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        const string publicLookupKey = "active-pub-key";
        byte[] secretBytes = Encoding.UTF8.GetBytes("valid-scim-secret");
        byte[] secretHash = ScimArgonSecretHasher.HashSecret(secretBytes, tenantId);
        ScimTokenRow row = new()
        {
            Id = tokenRowId,
            TenantId = tenantId,
            PublicLookupKey = publicLookupKey,
            SecretHash = secretHash,
        };
        Mock<IScimTenantTokenRepository> tokens = new();
        tokens
            .Setup(repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(row);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync(
            BuildPlaintextToken(publicLookupKey, secretBytes),
            CancellationToken.None);

        result.Should().NotBeNull();
        ScimBearerAuthenticationResult nonNullResult = result!;
        nonNullResult.TenantId.Should().Be(tenantId);
        nonNullResult.TokenRowId.Should().Be(tokenRowId);

        tokens.Verify(
            repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task TryAuthenticateAsync_returns_null_when_secret_does_not_match_hash()
    {
        Guid tenantId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        const string publicLookupKey = "pub";
        byte[] correctSecret = Encoding.UTF8.GetBytes("correct");
        byte[] wrongSecret = Encoding.UTF8.GetBytes("wrong-secret");
        byte[] secretHash = ScimArgonSecretHasher.HashSecret(correctSecret, tenantId);
        ScimTokenRow row = new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            PublicLookupKey = publicLookupKey,
            SecretHash = secretHash,
        };
        Mock<IScimTenantTokenRepository> tokens = new();
        tokens
            .Setup(repository => repository.FindActiveByPublicLookupKeyAsync(publicLookupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(row);
        ScimBearerTokenAuthenticator sut = new(tokens.Object);

        ScimBearerAuthenticationResult? result = await sut.TryAuthenticateAsync(
            BuildPlaintextToken(publicLookupKey, wrongSecret),
            CancellationToken.None);

        result.Should().BeNull();
    }
}