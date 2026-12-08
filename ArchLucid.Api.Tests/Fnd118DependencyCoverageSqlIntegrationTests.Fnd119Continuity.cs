using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Api.Controllers.Admin;
using ArchLucid.Api.Security;
using ArchLucid.Application.InfraEvidence.OperationalImpact;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.AzureExtractor;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.KnowledgeGraph;
using ArchLucid.TestSupport;

using Microsoft.Extensions.DependencyInjection;

using OperationalSafetyPolicy = ArchLucid.Application.OperationalDependencies.OperationalSafetyPolicy;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
public sealed partial class Fnd118DependencyCoverageSqlIntegrationTests
{
    private const string ContinuitySubnet = Arm + "Microsoft.Network/virtualNetworks/fnd119-vnet/subnets/workload";
    private const string ContinuityIdentity = Arm + "Microsoft.ManagedIdentity/userAssignedIdentities/fnd119-reader";
    private const string ContinuityIdentityEdge = "fixture-native-identity";
    private const string ContinuityBackupIdentity = Arm + "Microsoft.ManagedIdentity/userAssignedIdentities/fnd119-backup";
    private const string ContinuityBackupEdge = "fixture-native-backup";
    private const string ContinuityKey = "fnd119-http-fixture";
    private const string ContinuityHeading = "Modeled operational continuity (not observed)";
    private const string ContinuityReportHeading = "# Operational continuity preview";

    [SkippableFact]
    public async Task Both_products_render_only_matching_signed_continuity_evidence_through_authenticated_http()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(160));
        CancellationToken ct = budget.Token;
        using ECDsa signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        DirectoryInfo spool = Directory.CreateTempSubdirectory("fnd119-mounted-continuity-");
        try
        {
            string section = SignedOperationalContinuitySource.Section;
            string scoped = $"{section}:Scopes:{Default.TenantId:N}:{Default.WorkspaceId:N}:{Default.ProjectId:N}";
            await using CoverageFactory factory = new(new Dictionary<string, string?>
            {
                [$"{section}:Enabled"] = "true",
                [$"{section}:SpoolRoot"] = spool.FullName,
                [$"{scoped}:Enabled"] = "true",
                [$"{scoped}:KeyId"] = ContinuityKey,
                [$"{scoped}:PublicKeyBase64"] = Convert.ToBase64String(signer.ExportSubjectPublicKeyInfo()),
            });
            await factory.InitializeAsync();
            using var storage = factory.Services.CreateScope();
            var services = storage.ServiceProvider;
            var sibling = Default with { ProjectId = Guid.NewGuid() };
            await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, Default, ct);
            await GreenfieldIntegrationTenantScope.EnsureScopeAsync(factory.SqlConnectionString, sibling, ct);
            Guid actorId = Guid.NewGuid();
            Guid architectureId = await SeedRestrictedArchitectureAsync(factory, services, actorId, ct);
            Guid graphId = Guid.Empty;
            Guid runId = await AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(services, ct, pinTemporalSnapshotChain: true,
                configureGraph: (run, graph) =>
                {
                    run.ArchitectureId = architectureId;
                    graphId = graph.GraphSnapshotId;
                    var service = Node(Label, "Microsoft.Web/sites", Site);
                    service.Properties["operational.criticality"] = "Critical";
                    graph.Nodes = [service, Node("fnd119-reader", "Microsoft.ManagedIdentity/userAssignedIdentities", ContinuityIdentity)];
                    graph.Edges =
                    [
                        new GraphEdge { EdgeId = ContinuityIdentityEdge, FromNodeId = Label, ToNodeId = "fnd119-reader",
                            EdgeType = GraphEdgeTypes.UsesIdentity, ProvenanceKind = ProvenanceKind.ObservedFact.ToString() },
                    ];
                });
            DateTimeOffset now = TimeProvider.System.GetUtcNow();
            Guid snapshotId = await SeedInventoryAsync(services, Default, now.AddMinutes(-5), partial: false, ct, networkAttachment: true);
            string architectureRoute = $"/v1/runs/{runId:D}/operational-dependency-coverage";
            string inventoryRoute = InventoryRoute(snapshotId);
            using HttpClient owner = CreateReader(factory, Default, ArchLucidRoles.Admin, actorId);
            string selection = "?serviceId=" + Uri.EscapeDataString(ArmNode(Site)) + "&environment=staging&fromUtc="
                + Timestamp(now.AddHours(-1)) + "&toUtc=" + Timestamp(now.AddMinutes(10));

            output.WriteLine("FND119: Architecture signed identity-grant scenario and mounted evidence controls");
            await VerifyMountedContinuityAsync(owner, architectureRoute + selection, spool, signer, graphId,
                OperationalDependencySource.ArchitectureGraph, OperationalContinuityChangeKind.IdentityGrant,
                ContinuityIdentity, ContinuityIdentityEdge, GraphEdgeTypes.UsesIdentity, "Identity", ct);
            output.WriteLine("FND119: SecureNow signed network dependency scenario and mounted evidence controls");
            await VerifyMountedContinuityAsync(owner, inventoryRoute + selection, spool, signer, snapshotId,
                OperationalDependencySource.AzureInventory, OperationalContinuityChangeKind.SharedNetworkDependency,
                ContinuitySubnet, expectedRecordId: null, AzureInventoryRelationshipAssociationTypes.AppServiceToSubnet,
                "NetworkAttachment", ct);

            output.WriteLine("FND120: mounted policy with unknown staffing and a nonwaivable rollback obligation");
            await VerifyMountedPolicyConstraintsAsync(owner, architectureRoute + selection, ArmNode(Site), ct);
            await VerifyMountedPolicyConstraintsAsync(owner, inventoryRoute + selection, ArmNode(Site), ct);

            output.WriteLine("FND119: a redundant grant survives one loss, not a combined loss");
            await VerifyMountedRedundancyAsync(services, owner, spool, signer, architectureId, selection, ct);

            output.WriteLine("FND119: mounted scope and share denials with valid receipts present");
            using HttpClient siblingAdmin = CreateReader(factory, sibling, ArchLucidRoles.Admin);
            await AssertContinuityDeniedAsync(siblingAdmin, architectureRoute + selection, HttpStatusCode.NotFound, ct);
            await AssertContinuityDeniedAsync(siblingAdmin, inventoryRoute + selection, HttpStatusCode.NotFound, ct);
            using HttpClient unsharedReader = CreateReader(factory, Default, ArchLucidRoles.Reader);
            await AssertContinuityDeniedAsync(unsharedReader, architectureRoute + selection, HttpStatusCode.NotFound, ct);
            using HttpClient anonymous = factory.CreateClient();
            await AssertContinuityDeniedAsync(anonymous, architectureRoute + selection, HttpStatusCode.Unauthorized, ct);
            await AssertContinuityDeniedAsync(anonymous, inventoryRoute + selection, HttpStatusCode.Unauthorized, ct);
        }
        finally
        {
            spool.Delete(recursive: true);
        }
    }

    private static async Task VerifyMountedContinuityAsync(HttpClient owner, string url, DirectoryInfo spool, ECDsa signer,
        Guid pin, OperationalDependencySource sourceKind, OperationalContinuityChangeKind changeKind,
        string dependencyResource, string? expectedRecordId, string nativeRelationship, string dependencyClass, CancellationToken ct)
    {
        // The first response sits outside the signature oracle. Check its relation against the independently seeded topology.
        var baseline = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.NotNull(baseline);
        var source = Assert.Single(baseline.Sources);
        Assert.Equal(pin, source.SnapshotId);
        Assert.Equal(sourceKind.ToString(), source.Source);
        Assert.False(string.IsNullOrWhiteSpace(source.Version));
        DateTimeOffset recorded = Assert.IsType<DateTimeOffset>(source.RecordedUtc);
        var edge = Assert.Single(baseline.Relationships);
        Assert.Equal(ArmNode(Site), baseline.ServiceId);
        Assert.Equal(baseline.ServiceId, edge.DependentId);
        Assert.Equal(ArmNode(dependencyResource), edge.DependencyId);
        Assert.Equal(dependencyClass, edge.DependencyClass);
        Assert.Equal("verified", edge.Status);
        Assert.Equal(pin, edge.Evidence.SnapshotId);
        Assert.Equal(nativeRelationship, edge.Evidence.NativeRelationship);

        if (expectedRecordId is not null)
            Assert.Equal(expectedRecordId, edge.Evidence.RecordId);
        Assert.DoesNotContain(ContinuityHeading, baseline.DiagramMermaid, StringComparison.Ordinal);
        Assert.DoesNotContain(ContinuityReportHeading, baseline.ReportMarkdown, StringComparison.Ordinal);

        var sourcePin = new OperationalDependencySnapshot(sourceKind, pin, source.Version, recorded.UtcDateTime);
        var scope = new OperationalDependencyScope(Default.TenantId, Default.WorkspaceId, Default.ProjectId);
        var context = new OperationalContinuityContext(scope, sourcePin, baseline.ServiceId, baseline.Environment, baseline.FromUtc, baseline.ToUtc);
        string control = changeKind == OperationalContinuityChangeKind.IdentityGrant ? "fixture-grant" : "fixture-network-attachment";
        var change = new OperationalContinuityChange(changeKind, edge.DependentId, edge.Evidence.RecordId, control);
        DateTimeOffset issued = TimeProvider.System.GetUtcNow();
        var receipt = new OperationalContinuityReceipt(context, issued, issued.AddMinutes(4), true,
            [
                new(edge.DependentId, OperationalAvailability.Available, "fixture-source-observation"),
                new(edge.DependencyId, OperationalAvailability.Available, "fixture-dependency-observation"),
            ],
            [new(edge.DependentId, "fixture-availability-group",
                [new(edge.Evidence.RecordId, edge.DependentId, edge.DependencyId, changeKind, control, false)],
                true, false, false, "fixture-dependency-group")],
            new OperationalContinuityObjective(0, 300, "fixture-service-objective"));

        string path = ContinuitySpoolPath(spool, scope, pin);
        byte[] valid = await PublishAsync(SignedOperationalContinuitySource.Purpose, receipt);
        var positive = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.NotNull(positive);
        Assert.StartsWith(baseline.DiagramMermaid, positive.DiagramMermaid);
        Assert.StartsWith(baseline.ReportMarkdown.TrimEnd(), positive.ReportMarkdown);
        Assert.Contains(ContinuityHeading, positive.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains(ContinuityReportHeading, positive.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("new-modeled-outage", positive.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("new-modeled-outage", positive.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("recovery-time-unverified", positive.ReportMarkdown, StringComparison.Ordinal);
        var validEnvelope = Assert.IsType<OperationalRouteEvidenceEnvelope>(JsonSerializer.Deserialize<OperationalRouteEvidenceEnvelope>(valid));
        string signedDigest = Convert.ToHexStringLower(SHA256.HashData(validEnvelope.Payload));
        Assert.Contains($"signed-continuity:sha256:{signedDigest}/node/0", positive.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("fixture-source-observation", positive.ReportMarkdown, StringComparison.Ordinal);
        Assert.Equal(JsonSerializer.Serialize(baseline, Json),
            JsonSerializer.Serialize(positive with { DiagramMermaid = baseline.DiagramMermaid, ReportMarkdown = baseline.ReportMarkdown }, Json));
        Assert.Equal(valid, await File.ReadAllBytesAsync(path, ct));

        // A matching signed receipt with unaccounted alternatives is not equivalent to an excluded alternative.
        byte[] uncertain = await PublishAsync(SignedOperationalContinuitySource.Purpose, receipt with
        {
            CompleteForModeledScope = false,
            Groups = [Assert.Single(receipt.Groups) with { AlternativesAccountedFor = false }],
        });
        var incomplete = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.NotNull(incomplete);
        Assert.Contains(ContinuityHeading, incomplete.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains($"{baseline.ServiceLabel}: unknown", incomplete.DiagramMermaid, StringComparison.Ordinal);
        Assert.Contains("modeled-topology-incomplete", incomplete.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("new-modeled-outage", incomplete.ReportMarkdown, StringComparison.Ordinal);
        Assert.Equal(uncertain, await File.ReadAllBytesAsync(path, ct));

        (string Purpose, OperationalContinuityReceipt Receipt)[] controls =
        [
            (SignedOperationalContinuitySource.Purpose, receipt with { ExpiresAt = issued }),
            (SignedOperationalRouteSetSource.Purpose, receipt),
            (SignedOperationalContinuitySource.Purpose, receipt with
                { Context = context with { Scope = scope with { ProjectId = Guid.NewGuid() } } }),
            (SignedOperationalContinuitySource.Purpose, receipt with
                { Context = context with { Source = sourcePin with { SnapshotId = Guid.NewGuid() } } }),
            (SignedOperationalContinuitySource.Purpose, receipt with
                { Context = context with { Source = sourcePin with { SourceVersion = "unrelated-fixture-version" } } }),
            (SignedOperationalContinuitySource.Purpose, receipt with { Context = context with { FromUtc = context.FromUtc.AddSeconds(1) } }),
        ];

        foreach (var (purpose, unrelatedReceipt) in controls)
        {
            byte[] bytes = await PublishAsync(purpose, unrelatedReceipt);
            var negative = (await ReadAsync(owner, url, ct)).Assessment;
            Assert.Equal(JsonSerializer.Serialize(baseline, Json), JsonSerializer.Serialize(negative, Json));
            Assert.Equal(bytes, await File.ReadAllBytesAsync(path, ct));
        }

        File.Delete(path);
        var absent = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.Equal(JsonSerializer.Serialize(baseline, Json), JsonSerializer.Serialize(absent, Json));
        await File.WriteAllBytesAsync(path, valid, ct);

        Task<byte[]> PublishAsync(string purpose, OperationalContinuityReceipt observation) =>
            WriteContinuityAsync(path, signer, purpose, issued, observation, [change], ct);
    }

    private static async Task VerifyMountedRedundancyAsync(IServiceProvider services, HttpClient owner, DirectoryInfo spool,
        ECDsa signer, Guid architectureId, string selection, CancellationToken ct)
    {
        Guid pin = Guid.Empty;
        Guid run = await AdvisoryIntegrationSeed.SeedDefaultScopeAuthorityRunAsync(services, ct, pinTemporalSnapshotChain: true,
            configureGraph: (header, graph) =>
            {
                header.ArchitectureId = architectureId;
                pin = graph.GraphSnapshotId;
                var site = Node(Label, "Microsoft.Web/sites", Site);
                site.Properties["operational.criticality"] = "Critical";
                graph.Nodes = [site, Node("primary", "Microsoft.ManagedIdentity/userAssignedIdentities", ContinuityIdentity),
                    Node("backup", "Microsoft.ManagedIdentity/userAssignedIdentities", ContinuityBackupIdentity)];
                graph.Edges = [Grant(ContinuityIdentityEdge, "primary"), Grant(ContinuityBackupEdge, "backup")];
            });
        string url = $"/v1/runs/{run:D}/operational-dependency-coverage" + selection;
        var baseline = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.NotNull(baseline);
        var source = Assert.Single(baseline.Sources);
        Assert.Equal(pin, source.SnapshotId);
        Assert.Equal(OperationalDependencySource.ArchitectureGraph.ToString(), source.Source);
        var recorded = Assert.IsType<DateTimeOffset>(source.RecordedUtc);
        Assert.Equal(ArmNode(Site), baseline.ServiceId);
        Assert.Equal(2, baseline.Relationships.Count);
        Assert.All(baseline.Relationships, edge =>
        {
            Assert.Equal(baseline.ServiceId, edge.DependentId);
            Assert.Equal("Identity", edge.DependencyClass);
            Assert.Equal("verified", edge.Status);
            Assert.Equal(pin, edge.Evidence.SnapshotId);
        });
        Assert.Equal(ArmNode(ContinuityIdentity),
            Assert.Single(baseline.Relationships, edge => edge.Evidence.RecordId == ContinuityIdentityEdge).DependencyId);
        Assert.Equal(ArmNode(ContinuityBackupIdentity),
            Assert.Single(baseline.Relationships, edge => edge.Evidence.RecordId == ContinuityBackupEdge).DependencyId);
        Assert.DoesNotContain(ContinuityHeading, baseline.DiagramMermaid, StringComparison.Ordinal);

        string service = baseline.ServiceId;
        var scope = new OperationalDependencyScope(Default.TenantId, Default.WorkspaceId, Default.ProjectId);
        var snapshot = new OperationalDependencySnapshot(OperationalDependencySource.ArchitectureGraph, pin, source.Version, recorded.UtcDateTime);
        var context = new OperationalContinuityContext(scope, snapshot, service, baseline.Environment, baseline.FromUtc, baseline.ToUtc);
        const OperationalContinuityChangeKind kind = OperationalContinuityChangeKind.IdentityGrant;
        const string primary = "fixture-primary-grant", backup = "fixture-backup-grant";
        OperationalContinuityChange[] changes =
        [
            new(kind, service, ContinuityIdentityEdge, primary),
            new(kind, service, ContinuityBackupEdge, backup),
        ];
        DateTimeOffset issued = TimeProvider.System.GetUtcNow();
        var receipt = new OperationalContinuityReceipt(context, issued, issued.AddMinutes(4), true,
            [
                new(service, OperationalAvailability.Available, "fixture-client-baseline"),
                new(ArmNode(ContinuityIdentity), OperationalAvailability.Available, "fixture-primary-baseline"),
                new(ArmNode(ContinuityBackupIdentity), OperationalAvailability.Available, "fixture-backup-baseline"),
            ],
            [new(service, "fixture-alternative-client-grants",
                [
                    new(ContinuityIdentityEdge, service, ArmNode(ContinuityIdentity), kind, primary, false),
                    new(ContinuityBackupEdge, service, ArmNode(ContinuityBackupIdentity), kind, backup, false),
                ],
                AlternativesAccountedFor: true, FailoverExercised: true, CapacityVerified: true, "fixture-qualified-failover")],
            new OperationalContinuityObjective(0, 300, "fixture-no-critical-outage"));
        string path = ContinuitySpoolPath(spool, scope, pin);
        byte[] bytes = await WriteContinuityAsync(path, signer, SignedOperationalContinuitySource.Purpose, issued, receipt, changes, ct);

        var caution = (await ReadAsync(owner, url, ct)).Assessment;
        Assert.NotNull(caution);
        Assert.StartsWith(baseline.DiagramMermaid, caution.DiagramMermaid);
        Assert.StartsWith(baseline.ReportMarkdown.TrimEnd(), caution.ReportMarkdown);
        Assert.Contains(ContinuityHeading, caution.DiagramMermaid, StringComparison.Ordinal);
        Assert.Equal(2, caution.DiagramMermaid.Split($"{Label}: available-in-modeled-scope", StringSplitOptions.None).Length - 1);
        Assert.Equal(1, caution.DiagramMermaid.Split($"{Label}: new-modeled-outage", StringSplitOptions.None).Length - 1);
        Assert.Collection(caution.ReportMarkdown.Split("\n## ", StringSplitOptions.None)
                .Where(section => section.StartsWith("IdentityGrant", StringComparison.Ordinal)),
            section => AssertSingleLoss(section, primary, backup),
            section => AssertSingleLoss(section, backup, primary),
            section =>
            {
                Assert.StartsWith("IdentityGrant + IdentityGrant", section);
                Assert.Contains($"- Control {primary} /", section, StringComparison.Ordinal);
                Assert.Contains($"- Control {backup} /", section, StringComparison.Ordinal);
                Assert.Contains("New critical outages among modeled services: 1–1.", section, StringComparison.Ordinal);
                Assert.Contains($"- {Label}: available → unavailable (new-modeled-outage).", section, StringComparison.Ordinal);
            });
        Assert.Equal(JsonSerializer.Serialize(baseline, Json),
            JsonSerializer.Serialize(caution with { DiagramMermaid = baseline.DiagramMermaid, ReportMarkdown = baseline.ReportMarkdown }, Json));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path, ct));

        static GraphEdge Grant(string id, string target) => new()
        {
            EdgeId = id, FromNodeId = Label, ToNodeId = target,
            EdgeType = GraphEdgeTypes.UsesIdentity, ProvenanceKind = ProvenanceKind.ObservedFact.ToString(),
        };

        static void AssertSingleLoss(string section, string removed, string remaining)
        {
            Assert.Contains($"- Control {removed} /", section, StringComparison.Ordinal);
            Assert.DoesNotContain($"- Control {remaining} /", section, StringComparison.Ordinal);
            Assert.Contains("New critical outages among modeled services: 0–0.", section, StringComparison.Ordinal);
            Assert.Contains($"- {Label}: available → available (available-in-modeled-scope).", section, StringComparison.Ordinal);
            Assert.DoesNotContain("new-modeled-outage", section, StringComparison.Ordinal);
        }
    }

    private static string ContinuitySpoolPath(DirectoryInfo spool, OperationalDependencyScope scope, Guid pin)
    {
        string folder = Path.Combine(spool.FullName, scope.TenantId.ToString("N"), scope.WorkspaceId.ToString("N"), scope.ProjectId.ToString("N"));
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, pin.ToString("N") + ".continuity.json");
    }

    private static async Task<byte[]> WriteContinuityAsync(string path, ECDsa signer, string purpose, DateTimeOffset issued,
        OperationalContinuityReceipt receipt, IReadOnlyList<OperationalContinuityChange> changes, CancellationToken ct)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new OperationalContinuityAttestation(
            purpose, 1, issued, new OperationalContinuityScenarioPackage(receipt, changes)));
        byte[] signature = signer.SignData(payload, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        byte[] envelope = JsonSerializer.SerializeToUtf8Bytes(new OperationalRouteEvidenceEnvelope(ContinuityKey, payload, signature));
        await File.WriteAllBytesAsync(path, envelope, ct);
        return envelope;
    }

    private static async Task VerifyMountedPolicyConstraintsAsync(HttpClient admin, string coverageUrl, string serviceId,
        CancellationToken ct)
    {
        const string settingsUrl = "/v1/admin/settings/operational-safety";
        string exactSettingsUrl = settingsUrl + "?serviceId=" + Uri.EscapeDataString(serviceId);
        // Independent policy windows, not times borrowed from the observation receipt.
        DateTimeOffset start = new(2030, 1, 15, 9, 0, 0, TimeSpan.Zero);
        await ReplaceAsync(settingsUrl, new OperationalSafetyPolicy(
            CriticalService: true,
            MaximumCriticalOutages: 20,
            MaintenanceWindows: [new(start, start.AddHours(1))],
            MinimumAvailableOperators: 2));
        await ReplaceAsync(exactSettingsUrl, new OperationalSafetyPolicy(RequireRollbackEvidence: false));

        var first = await ReadPolicyAsync();
        var unknown = (await ReadAsync(admin, coverageUrl, ct)).Assessment;
        Assert.NotNull(unknown);
        Assert.Contains($"Effective policy pin: `{first.Pin}`", unknown.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("within modeled constraints", unknown.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("Scenario 1 — insufficient evidence", unknown.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("staffing (constraint): Unknown. planning-evidence-not-established", unknown.ReportMarkdown,
            StringComparison.Ordinal);
        Assert.Contains("change-window (constraint): Unknown. planned-change-window-not-established",
            unknown.ReportMarkdown, StringComparison.Ordinal);
        const string nonwaivable =
            "verified-rollback (constraint): Unknown. nonwaivable-for-modeled-disruption-or-unaccounted-impact";
        Assert.Contains(nonwaivable, unknown.ReportMarkdown, StringComparison.Ordinal);

        // Both windows are valid alone, but their intersection is empty. No scheduling evidence
        // can make this policy feasible, and the false service preference cannot waive rollback.
        await ReplaceAsync(exactSettingsUrl, new OperationalSafetyPolicy(
            MaintenanceWindows: [new(start.AddHours(2), start.AddHours(3))], RequireRollbackEvidence: false));
        var second = await ReadPolicyAsync();
        Assert.Equal(first.ProjectRevision, second.ProjectRevision);
        Assert.NotEqual(first.ServiceRevision, second.ServiceRevision);
        Assert.NotEqual(first.Pin, second.Pin);
        var infeasible = (await ReadAsync(admin, coverageUrl, ct)).Assessment;
        Assert.NotNull(infeasible);
        Assert.Contains($"Effective policy pin: `{second.Pin}`", infeasible.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain(first.Pin, infeasible.ReportMarkdown, StringComparison.Ordinal);
        Assert.DoesNotContain("within modeled constraints", infeasible.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("Scenario 1 — infeasible under pinned policy", infeasible.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains("change-window (constraint): Violated. no-maintenance-window-outside-change-freezes",
            infeasible.ReportMarkdown, StringComparison.Ordinal);
        Assert.Contains(nonwaivable, infeasible.ReportMarkdown, StringComparison.Ordinal);

        async Task<PinnedOperationalSafetyPolicy> ReadPolicyAsync()
        {
            using HttpResponseMessage current = await admin.GetAsync(exactSettingsUrl, ct);
            await current.EnsureSuccessForTestAsync();
            var view = await current.ReadJsonForTestAsync<OperationalSafetySettingsView>(Json, ct);
            Assert.Equal(serviceId, view.Effective.ServiceId);
            Assert.NotNull(view.Effective.ProjectRevision);
            Assert.NotNull(view.Effective.ServiceRevision);
            Assert.Equal(view.Effective.ServiceRevision.Value.ToString("N"), view.ExpectedRevision);
            return view.Effective;
        }

        async Task ReplaceAsync(string url, OperationalSafetyPolicy policy)
        {
            using HttpResponseMessage current = await admin.GetAsync(url, ct);
            await current.EnsureSuccessForTestAsync();
            var view = await current.ReadJsonForTestAsync<OperationalSafetySettingsView>(Json, ct);
            using HttpResponseMessage saved = await admin.PutAsJsonAsync(url,
                new OperationalSafetySettingsUpdate(view.ExpectedRevision, policy), ct);
            await saved.EnsureSuccessForTestAsync();
        }
    }

    private static async Task AssertContinuityDeniedAsync(HttpClient client, string url, HttpStatusCode status, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.GetAsync(url, ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        Assert.Equal(status, response.StatusCode);
        Assert.DoesNotContain(ContinuityReportHeading, body, StringComparison.Ordinal);
        Assert.DoesNotContain("signed-continuity:sha256:", body, StringComparison.Ordinal);
    }

    private static string ArmNode(string resourceId) => "arm:" + resourceId.ToLowerInvariant();
}
