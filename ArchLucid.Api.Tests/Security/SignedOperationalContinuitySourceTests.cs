using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Configuration;

using DependencyNode = ArchLucid.Application.OperationalDependencies.OperationalDependencyNode;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedOperationalContinuitySourceTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("wrong-purpose")]
    [InlineData("wrong-signature")]
    [InlineData("wrong-scope")]
    [InlineData("expired")]
    [InlineData("disabled")]
    [InlineData("reused-key")]
    public async Task Only_the_provisioned_pinned_scenario_is_shown_without_reclassifying_original_coverage(string variant)
    {
        DateTimeOffset now = new(2026, 12, 3, 12, 5, 0, TimeSpan.Zero);
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "1",
            now.AddMinutes(-4).UtcDateTime);
        var graph = new OperationalDependencyGraph(scope, snapshot,
            [
                new DependencyNode("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
                new DependencyNode("identity", "Identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard),
            ],
            [new OperationalDependencyEdge("orders", "identity", OperationalDependencyKind.Identity, new(),
                new OperationalDependencyEvidence(snapshot, "native-identity", "uses-identity", ProvenanceKind.ObservedFact, null))]);
        var request = OperationalDependencyCoverageRequest.TryCreate("orders", "staging", now.AddMinutes(-5), now, null)!;
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        var context = new OperationalContinuityContext(scope, snapshot, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
        var action = new OperationalContinuityChange(OperationalContinuityChangeKind.IdentityGrant, "orders", "native-identity", "grant-only");
        var receipt = new OperationalContinuityReceipt(variant == "wrong-scope"
                ? context with { Scope = scope with { ProjectId = Guid.NewGuid() } } : context,
            now.AddMinutes(-2), variant == "expired" ? now : now.AddMinutes(2), true,
            [
                new("orders", OperationalAvailability.Available, "orders-observation"),
                new("identity", OperationalAvailability.Available, "identity-observation"),
            ],
            [new("orders", "requires-grant",
                [new("native-identity", "orders", "identity", OperationalContinuityChangeKind.IdentityGrant, "grant-only", false)],
                true, false, false, "grant-observation")],
            new OperationalContinuityObjective(0, 300, "staged-slo"));
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using ECDsa unrelated = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string directory = Directory.CreateTempSubdirectory("fnd119-continuity-").FullName;
        try
        {
            string section = SignedOperationalContinuitySource.Section;
            string exact = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            string key = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo());
            Dictionary<string, string?> settings = new()
            {
                [$"{section}:Enabled"] = "true", [$"{section}:SpoolRoot"] = directory,
                [$"{section}:{exact}:Enabled"] = variant == "disabled" ? "false" : "true",
                [$"{section}:{exact}:KeyId"] = "continuity-stage", [$"{section}:{exact}:PublicKeyBase64"] = key,
            };
            if (variant == "reused-key")
                settings[$"{SignedOperationalRouteEvidenceSource.SectionPath}:{exact}:PublicKeyBase64"] = key;

            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new OperationalContinuityAttestation(
                variant == "wrong-purpose" ? SignedOperationalRouteSetSource.Purpose : SignedOperationalContinuitySource.Purpose,
                1, now.AddMinutes(-1), new OperationalContinuityScenarioPackage(receipt, [action])));
            byte[] signature = (variant == "wrong-signature" ? unrelated : signer).SignData(payload,
                HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("continuity-stage", payload, signature));
            string folder = Path.Combine(directory, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"), scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, snapshot.SnapshotId.ToString("N") + ".continuity.json");
            await File.WriteAllBytesAsync(path, bytes);

            var clock = new TestClock(now);
            var source = new SignedOperationalContinuitySource(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(), clock);
            var preview = new OperationalContinuityPreviewReader(source, clock);
            var result = await preview.AppendAsync(graph, request, assessment, CancellationToken.None);
            Assert.Same(assessment.Classes, result.Classes);
            if (variant == "valid")
            {
                Assert.StartsWith(assessment.DiagramMermaid, result.DiagramMermaid);
                Assert.Contains("new-modeled-outage", result.DiagramMermaid, StringComparison.Ordinal);
                Assert.Contains("new-modeled-outage", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains("recovery-time-unverified", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains("signed-continuity:sha256:", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.DoesNotContain("orders-observation", result.ReportMarkdown, StringComparison.Ordinal);
            }
            else
            {
                Assert.Same(assessment, result);
            }

            Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class TestClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
