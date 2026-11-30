using System.Security.Cryptography;
using System.Text.Json;
using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class ProvisionedMaliciousDependencyCatalogSourceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 0, 0, 0, TimeSpan.Zero);
    private static readonly RuntimeObservationRequest Request = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "resource", "generation", "ci");

    [Fact]
    public async Task Accepts_pinned_current_catalog_and_derives_provenance()
    {
        VerifiedDependencyCatalog catalog = Catalog();
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(catalog);
        string digest = Convert.ToHexString(SHA256.HashData(bytes));
        var source = new ProvisionedMaliciousDependencyCatalogSource(Config(bytes, digest), new Authority(true), new Clock());
        VerifiedDependencyCatalog? result = await source.ReadAsync(Request, default);
        Assert.NotNull(result);
        Assert.Equal("malicious-dependency-catalog:sha256:" + digest, result.EvidenceId);
        Assert.Single(result.Entries);
    }

    private static VerifiedDependencyCatalog Catalog() => new("embedded", Now.AddHours(-1), Now.AddHours(1),
        [new("npm", "left-pad", "1.2.3", "GHSA-SAMPLE", new Uri("https://github.com/advisories/GHSA-sample"),
            Now.AddHours(-2), Now.AddHours(1))],
        ["npm"]);

    private static IConfiguration Config(byte[] payload, string digest)
    {
        string prefix = "SecureNow:RuntimeTelemetry:Scopes:" + RuntimeTelemetryProvisioning.ScopeKey(Request) +
                        ":MaliciousDependencyCatalog";
        return new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SecureNow:RuntimeTelemetry:Enabled"] = "true",
            [prefix + ":PayloadBase64"] = Convert.ToBase64String(payload),
            [prefix + ":VerifiedSha256"] = digest,
        }).Build();
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Authority(bool allow) : IRuntimeTelemetryReadAuthority
    {
        public Task<bool> CanReadAsync(RuntimeObservationRequest request, CancellationToken ct) =>
            Task.FromResult(allow);
    }
}
