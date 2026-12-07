using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

using DependencyNode = ArchLucid.Application.OperationalDependencies.OperationalDependencyNode;

namespace ArchLucid.Api.Tests.Security;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class SignedOperationalContinuitySourceTests
{
    [Theory]
    [InlineData("valid")]
    [InlineData("verified-alternate")]
    [InlineData("both-grants-removed")]
    [InlineData("shared-network-survives")]
    [InlineData("shared-network-both-removed")]
    [InlineData("unverified-alternate-capacity")]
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
        bool removeBoth = variant is "both-grants-removed" or "shared-network-both-removed";
        bool sharedNetwork = variant is "shared-network-survives" or "shared-network-both-removed";
        bool hasAlternate = removeBoth || sharedNetwork || variant is "verified-alternate" or "unverified-alternate-capacity";
        List<DependencyNode> nodes =
        [
            new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical),
        ];
        List<OperationalDependencyEdge> edges = [];
        List<OperationalContinuityNodeObservation> observations =
        [
            new("orders", OperationalAvailability.Available, "orders-observation"),
        ];
        List<OperationalContinuityBinding> bindings = [];
        if (sharedNetwork)
        {
            nodes.Add(new("subnet-primary", "Primary subnet", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard));
            nodes.Add(new("subnet-backup", "Backup subnet", OperationalDependencyNodeKind.Network, OperationalDependencyCriticality.Standard));
            edges.Add(new("orders", "subnet-primary", OperationalDependencyKind.NetworkAttachment, new(),
                new(snapshot, "native-network-primary", "subnet-attachment", ProvenanceKind.ObservedFact, null)));
            edges.Add(new("orders", "subnet-backup", OperationalDependencyKind.NetworkAttachment, new(),
                new(snapshot, "native-network-backup", "subnet-attachment", ProvenanceKind.ObservedFact, null)));
            observations.Add(new("subnet-primary", OperationalAvailability.Available, "primary-subnet-observation"));
            observations.Add(new("subnet-backup", OperationalAvailability.Available, "backup-subnet-observation"));
            bindings.Add(new("native-network-primary", "orders", "subnet-primary",
                OperationalContinuityChangeKind.SharedNetworkDependency, "attach-primary", false));
            bindings.Add(new("native-network-backup", "orders", "subnet-backup",
                OperationalContinuityChangeKind.SharedNetworkDependency, "attach-backup", false));
        }
        else
        {
            nodes.Add(new("identity", "Identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard));
            edges.Add(new("orders", "identity", OperationalDependencyKind.Identity, new(),
                new(snapshot, "native-identity", "uses-identity", ProvenanceKind.ObservedFact, null)));
            observations.Add(new("identity", OperationalAvailability.Available, "identity-observation"));
            bindings.Add(new("native-identity", "orders", "identity", OperationalContinuityChangeKind.IdentityGrant, "grant-only", false));
            if (hasAlternate)
            {
                nodes.Add(new("identity-backup", "Backup identity", OperationalDependencyNodeKind.Identity, OperationalDependencyCriticality.Standard));
                edges.Add(new("orders", "identity-backup", OperationalDependencyKind.Identity, new(),
                    new(snapshot, "native-identity-backup", "uses-identity", ProvenanceKind.ObservedFact, null)));
                observations.Add(new("identity-backup", OperationalAvailability.Available, "backup-observation"));
                bindings.Add(new("native-identity-backup", "orders", "identity-backup",
                    OperationalContinuityChangeKind.IdentityGrant, "grant-backup", false));
            }
        }

        var graph = new OperationalDependencyGraph(scope, snapshot, nodes, edges);
        var request = OperationalDependencyCoverageRequest.TryCreate("orders", "staging", now.AddMinutes(-5), now, null)!;
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        var context = new OperationalContinuityContext(scope, snapshot, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
        OperationalContinuityChange primaryAction = sharedNetwork
            ? new(OperationalContinuityChangeKind.SharedNetworkDependency, "orders", "native-network-primary", "attach-primary")
            : new(OperationalContinuityChangeKind.IdentityGrant, "orders", "native-identity", "grant-only");
        OperationalContinuityChange[] changes = removeBoth
            ? sharedNetwork
                ? [primaryAction, new(OperationalContinuityChangeKind.SharedNetworkDependency, "orders", "native-network-backup", "attach-backup")]
                : [primaryAction, new(OperationalContinuityChangeKind.IdentityGrant, "orders", "native-identity-backup", "grant-backup")]
            : [primaryAction];
        var receipt = new OperationalContinuityReceipt(variant == "wrong-scope"
                ? context with { Scope = scope with { ProjectId = Guid.NewGuid() } } : context,
            now.AddMinutes(-2), variant == "expired" ? now : now.AddMinutes(2), true,
            observations,
            [new("orders", sharedNetwork ? "requires-network" : "requires-grant", bindings, AlternativesAccountedFor: true,
                FailoverExercised: hasAlternate, CapacityVerified: removeBoth || variant is "verified-alternate" or "shared-network-survives", "binding-observation")],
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
                1, now.AddMinutes(-1), new OperationalContinuityScenarioPackage(receipt, changes)));
            byte[] signature = (variant == "wrong-signature" ? unrelated : signer).SignData(payload,
                HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("continuity-stage", payload, signature));
            string folder = Path.Combine(directory, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"), scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, snapshot.SnapshotId.ToString("N") + ".continuity.json");
            await File.WriteAllBytesAsync(path, bytes);

            var clock = new TestClock(now);
            var source = new SignedOperationalContinuitySource(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
                clock,
                NullLogger<SignedOperationalContinuitySource>.Instance);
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
            else if (removeBoth)
            {
                Assert.Same(assessment.Relationships, result.Relationships);
                Assert.StartsWith(assessment.DiagramMermaid, result.DiagramMermaid);
                Assert.StartsWith(assessment.ReportMarkdown, result.ReportMarkdown);
                Assert.Contains("Modeled operational continuity (not observed)", result.DiagramMermaid, StringComparison.Ordinal);
                Assert.Equal(2, result.DiagramMermaid.Split("Orders: available-in-modeled-scope", StringSplitOptions.None).Length - 1);
                Assert.Equal(1, result.DiagramMermaid.Split("Orders: new-modeled-outage", StringSplitOptions.None).Length - 1);
                string combinedHeading = sharedNetwork
                    ? "## SharedNetworkDependency + SharedNetworkDependency"
                    : "## IdentityGrant + IdentityGrant";
                int combinedStart = result.ReportMarkdown.IndexOf(combinedHeading, StringComparison.Ordinal);
                Assert.True(combinedStart > 0);
                Assert.DoesNotContain("new-modeled-outage", result.ReportMarkdown[..combinedStart], StringComparison.Ordinal);
                string combined = result.ReportMarkdown[combinedStart..];
                if (sharedNetwork)
                {
                    Assert.Contains("- Control attach-primary / evidence native-network-primary", combined, StringComparison.Ordinal);
                    Assert.Contains("- Control attach-backup / evidence native-network-backup", combined, StringComparison.Ordinal);
                }
                else
                {
                    Assert.Contains("- Control grant-only / evidence native-identity", combined, StringComparison.Ordinal);
                    Assert.Contains("- Control grant-backup / evidence native-identity-backup", combined, StringComparison.Ordinal);
                }

                Assert.Contains("Orders: available → unavailable (new-modeled-outage)", combined, StringComparison.Ordinal);
                Assert.Contains("New critical outages among modeled services: 1–1.", combined, StringComparison.Ordinal);
                Assert.Contains("signed-continuity:sha256:", combined, StringComparison.Ordinal);
            }
            else if (variant == "shared-network-survives")
            {
                Assert.Same(assessment.Relationships, result.Relationships);
                Assert.StartsWith(assessment.DiagramMermaid, result.DiagramMermaid);
                Assert.Contains("Modeled operational continuity (not observed)", result.DiagramMermaid, StringComparison.Ordinal);
                Assert.Contains("Orders: available-in-modeled-scope", result.DiagramMermaid, StringComparison.Ordinal);
                Assert.Contains("- Control attach-primary / evidence native-network-primary", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.DoesNotContain("- Control attach-backup", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.DoesNotContain("new-modeled-outage", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains("signed-continuity:sha256:", result.ReportMarkdown, StringComparison.Ordinal);
            }
            else if (hasAlternate)
            {
                Assert.Same(assessment.Relationships, result.Relationships);
                Assert.StartsWith(assessment.DiagramMermaid, result.DiagramMermaid);
                Assert.Contains("Modeled operational continuity (not observed)", result.DiagramMermaid, StringComparison.Ordinal);
                Assert.Contains("signed-continuity:sha256:", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.Contains("- Control grant-only / evidence native-identity", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.DoesNotContain("- Control grant-backup", result.ReportMarkdown, StringComparison.Ordinal);
                Assert.DoesNotContain("new-modeled-outage", result.ReportMarkdown, StringComparison.Ordinal);

                if (variant == "verified-alternate")
                {
                    Assert.Contains("Orders: available-in-modeled-scope", result.DiagramMermaid, StringComparison.Ordinal);
                    Assert.Contains("Orders: available → available (available-in-modeled-scope)", result.ReportMarkdown, StringComparison.Ordinal);
                    Assert.Contains("New critical outages among modeled services: 0–0.", result.ReportMarkdown, StringComparison.Ordinal);
                    Assert.Contains("Outage objective: within-modeled-outage-limit.", result.ReportMarkdown, StringComparison.Ordinal);
                }
                else
                {
                    Assert.Contains("Orders: unknown", result.DiagramMermaid, StringComparison.Ordinal);
                    Assert.Contains("Outage objective: unknown.", result.ReportMarkdown, StringComparison.Ordinal);
                    Assert.Contains("failover-or-capacity-not-verified", result.ReportMarkdown, StringComparison.Ordinal);
                    Assert.DoesNotContain("available-in-modeled-scope", result.ReportMarkdown, StringComparison.Ordinal);
                }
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

    [Theory]
    [InlineData("signed-planning-facts")]
    [InlineData("package-only-planning-facts")]
    [InlineData("attestation-root-only-planning-facts")]
    [InlineData("planning-facts-package-mismatch")]
    [InlineData("planning-facts-malformed-window")]
    public async Task Provisioned_continuity_rejects_or_applies_independently_signed_planning_facts(string variant)
    {
        DateTimeOffset now = new(2026, 12, 3, 12, 5, 0, TimeSpan.Zero);
        var scope = new OperationalDependencyScope(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var snapshot = new OperationalDependencySnapshot(OperationalDependencySource.AzureInventory, Guid.NewGuid(), "1",
            now.AddMinutes(-4).UtcDateTime);
        var graph = new OperationalDependencyGraph(scope, snapshot,
            [new("orders", "Orders", OperationalDependencyNodeKind.Application, OperationalDependencyCriticality.Critical)],
            []);
        var request = OperationalDependencyCoverageRequest.TryCreate("orders", "staging", now.AddMinutes(-5), now, null)!;
        var assessment = OperationalDependencyCoverageEvaluator.Evaluate(graph, request, CancellationToken.None)!.Assessment!;
        var context = new OperationalContinuityContext(scope, snapshot, request.ServiceId, request.Environment, request.FromUtc, request.ToUtc);
        var receipt = new OperationalContinuityReceipt(context, now.AddMinutes(-2), now.AddMinutes(2), true,
            [new("orders", OperationalAvailability.Available, "orders-observation")],
            [new("orders", "requires-grant", [], true, false, false, "grant-only")], null);
        var changes = new[] { new OperationalContinuityChange(OperationalContinuityChangeKind.IdentityGrant, "orders", "native-identity", "grant-only") };
        var window = new OperationalPolicyWindow(now.AddHours(2), now.AddHours(4));
        OperationalSafetyPlanningFacts facts = new(window, 60, 9999, OperationalRiskBand.Low, 2, true);
        OperationalSafetyPlanningFacts mismatch = facts with { EstimatedDowntimeSeconds = 61 };
        OperationalSafetyPlanningFacts malformed = facts with
        {
            ProposedWindow = new(now.AddHours(2).ToOffset(TimeSpan.FromHours(1)), now.AddHours(4)),
        };
        OperationalSafetyPlanningFacts? packageFacts = variant switch
        {
            "attestation-root-only-planning-facts" => null,
            "planning-facts-package-mismatch" => mismatch,
            _ => facts,
        };
        var package = new OperationalContinuityScenarioPackage(receipt, changes, packageFacts);
        OperationalSafetyPlanningFacts? attestationFacts = variant switch
        {
            "package-only-planning-facts" => null,
            "planning-facts-package-mismatch" => facts,
            "planning-facts-malformed-window" => malformed,
            _ => facts,
        };

        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string directory = Directory.CreateTempSubdirectory("fnd120-planning-facts-").FullName;
        try
        {
            string section = SignedOperationalContinuitySource.Section;
            string exact = $"Scopes:{scope.TenantId:N}:{scope.WorkspaceId:N}:{scope.ProjectId:N}";
            var settings = new Dictionary<string, string?>
            {
                [$"{section}:Enabled"] = "true", [$"{section}:SpoolRoot"] = directory,
                [$"{section}:{exact}:Enabled"] = "true",
                [$"{section}:{exact}:KeyId"] = "continuity-stage",
                [$"{section}:{exact}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            };
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new OperationalContinuityAttestation(
                SignedOperationalContinuitySource.Purpose, 1, now.AddMinutes(-1), package, attestationFacts));
            byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope("continuity-stage", payload, signature));
            string folder = Path.Combine(directory, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"), scope.ProjectId.ToString("N"));
            Directory.CreateDirectory(folder);
            await File.WriteAllBytesAsync(Path.Combine(folder, snapshot.SnapshotId.ToString("N") + ".continuity.json"), bytes);

            var clock = new TestClock(now);
            var source = new SignedOperationalContinuitySource(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
                clock,
                NullLogger<SignedOperationalContinuitySource>.Instance);
            var packageResult = await source.ReadAsync(context, CancellationToken.None);
            if (variant is "signed-planning-facts" or "package-only-planning-facts"
                or "attestation-root-only-planning-facts")
            {
                Assert.NotNull(packageResult);
                Assert.Equal(facts, packageResult.PlanningFacts);
                return;
            }

            Assert.Null(packageResult);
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
