using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Configuration;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedOperationalDnsCoverageSourceTests
{
    [Theory]
    [InlineData("exact")]
    [InlineData("observed")]
    [InlineData("conflict")]
    [InlineData("wrong-project")]
    [InlineData("wrong-version")]
    [InlineData("short-window")]
    [InlineData("expired")]
    [InlineData("coverage-gap")]
    [InlineData("permission-gap")]
    [InlineData("missing-outcome")]
    [InlineData("partial-inventory")]
    [InlineData("wrong-key")]
    [InlineData("reused-key")]
    [InlineData("no-receipt")]
    public async Task Only_a_complete_authenticated_exact_interval_can_establish_scoped_dns_absence(string variant)
    {
        var now = new DateTimeOffset(2026, 12, 5, 16, 0, 0, TimeSpan.Zero);
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(),
            "capture-v1", now.AddMinutes(-3).UtcDateTime);
        const string application = "arm:/subscriptions/example/web/orders";
        const string resolver = "arm:/subscriptions/example/dns/orders";
        var request = OperationalDependencyCoverageRequest.TryCreate(application, "staging", now.AddMinutes(-4), now.AddMinutes(-1),
            "DnsConfiguration,Identity")!;
        var context = new OperationalDnsCoverageContext(scope, snapshot, application, request.Environment, request.FromUtc, request.ToUtc);
        var receipt = new OperationalDnsCoverageReceipt(context, now.AddSeconds(-30), now.AddMinutes(2), true, true, false, "native-check");
        receipt = variant switch
        {
            "observed" => receipt with { DependencyObserved = true },
            "wrong-project" => receipt with { Context = context with { Scope = scope with { ProjectId = Guid.NewGuid() } } },
            "wrong-version" => receipt with { Context = context with { Source = snapshot with { SourceVersion = "capture-v0" } } },
            "short-window" => receipt with { Context = context with { FromUtc = request.FromUtc.AddSeconds(1) } },
            "expired" => receipt with { ExpiresAt = now },
            "coverage-gap" => receipt with { AllResolverPathsChecked = false },
            "permission-gap" => receipt with { PermissionsVerified = false },
            "missing-outcome" => receipt with { DependencyObserved = null },
            _ => receipt,
        };
        var graph = new OperationalDependencyGraph(scope, snapshot,
            [new(application, "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Standard),
             new(resolver, "Resolver", OperationalDependencyNodeKind.Dns, OperationalDependencyCriticality.Standard)],
            variant == "conflict" ? [new(application, resolver, OperationalDependencyKind.DnsConfiguration, new(),
                new(snapshot, "native-resolver-edge", "uses-resolver", ProvenanceKind.ObservedFact, null))] : [],
            discovery: new(variant == "partial-inventory", false, false));

        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var unexpectedSigner = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parent = Directory.CreateTempSubdirectory("fnd118-dns-");
        try
        {
            string section = SignedOperationalDnsCoverageSource.Section;
            string exact = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            string key = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());
            var config = new Dictionary<string, string?>
            {
                [$"{section}:Enabled"] = "true",
                [$"{section}:SpoolRoot"] = parent.FullName,
                [$"{section}:{exact}:Enabled"] = "true",
                [$"{section}:{exact}:KeyId"] = "dns-observer",
                [$"{section}:{exact}:PublicKeyBase64"] = key,
            };
            if (variant == "reused-key")
                config[$"{SignedOperationalRouteEvidenceSource.SectionPath}:{exact}:PublicKeyBase64"] = key;

            if (variant != "no-receipt")
            {
                string folder = Directory.CreateDirectory(Path.Combine(parent.FullName, scope.TenantId.ToString("N"),
                    scope.WorkspaceId.ToString("N"), scope.ProjectId.ToString("N"))).FullName;
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
                    new OperationalDnsCoverageAttestation(SignedOperationalDnsCoverageSource.Purpose, 1, receipt));
                byte[] signature = (variant == "wrong-key" ? unexpectedSigner : signer).SignData(payload, HashAlgorithmName.SHA256,
                    DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
                await File.WriteAllBytesAsync(Path.Combine(folder, snapshot.SnapshotId.ToString("N") + SignedOperationalDnsCoverageSource.Suffix),
                    JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("dns-observer", payload, signature)));
            }

            var source = new SignedOperationalDnsCoverageSource(new ConfigurationBuilder().AddInMemoryCollection(config).Build());
            var reader = new OperationalDnsCoverageReader(source, new Clock(now));
            var report = (await reader.EvaluateAsync(graph, request, CancellationToken.None))!.Assessment!;
            var dns = Assert.Single(report.Classes, row => row.DependencyClass == "DnsConfiguration");
            var identity = Assert.Single(report.Classes, row => row.DependencyClass == "Identity");
            Assert.False(identity.CanAssertScopedAbsence);
            Assert.Empty(identity.Checks);
            if (variant is "exact" or "observed" or "conflict")
            {
                Assert.Equal(variant == "exact", dns.CanAssertScopedAbsence);
                string status = variant switch { "exact" => "no-dependency-observed", "observed" => "observed-within-scope", _ => "conflicting" };
                Assert.Equal(status, dns.Status);
                Assert.StartsWith("signed-dns-coverage:sha256:", Assert.Single(dns.Checks).RecordId);
                Assert.Contains($"DnsConfiguration: {status}", report.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains($"DnsConfiguration: {status}", report.DiagramMermaid, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal("unknown", dns.Status);
                Assert.False(dns.CanAssertScopedAbsence);
                Assert.Empty(dns.Checks);
            }
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    private sealed class Clock(DateTimeOffset instant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant;
    }
}
