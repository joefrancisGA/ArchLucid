using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models;
using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Caching;
using ArchLucid.Persistence.Coordination.Replay;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

/// <summary>Authority evidence contract. Does not read or write the legacy simulator baseline.</summary>
[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
[Collection("ArchLucidEnvMutation")]
public sealed class AuthorityGoldenCohortEvidenceTests(ITestOutputHelper output)
{
    private const string Engine = "azure-inventory-security-baseline";
    private const string FindingType = "AzureInventorySecurityBaseline";
    private const string Account =
        "/subscriptions/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/cohortstorage";
    private static readonly JsonSerializerOptions Json = IntegrationTestBase.CreateApiJsonOptions();
    private static readonly ScopeContext Scope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    [SkippableFact]
    public async Task Pinned_typed_inventory_produces_a_scoped_cited_finding_and_verified_seal()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        Guid packageId = await UploadInventoryAsync(client, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, client, "typed", ct);
        PinnedEvidencePackageRow pin = Assert.Single(ReadPins(header), row => row.Provider == "azure-extractor");
        Assert.Equal(packageId, pin.PackageId);
        Assert.NotNull(pin.CollectionUtc);

        Finding finding = Assert.Single(snapshot.Findings, row => row.EngineType == Engine && row.FindingType == FindingType);
        Assert.Equal("Security", finding.Category);
        Assert.IsType<RequirementFindingPayload>(finding.Payload);
        FindingsSnapshot persisted = await ReadPersistedSnapshotJsonAsync(factory, header, snapshot.FindingsSnapshotId, ct);
        Finding cited = Assert.Single(persisted.Findings, row => row.FindingId == finding.FindingId);
        Assert.Contains(Account, cited.EvidenceRefs, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain(snapshot.EngineFailures, failure => failure.EngineType == Engine);
        Assert.DoesNotContain(snapshot.InsightDensityCuration?.HeldCheckLedgerEntries ?? [],
            held => held.EngineTypes.Contains(Engine));

        await AssertVerifiedSealAsync(client, header, ct);
    }

    [SkippableFact]
    public async Task New_inventory_without_public_ip_does_not_rewrite_sealed_review_artifacts()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        Guid oldPackage = await UploadInventoryAsync(client, ct, includePublicIp: true);
        var (original, _) = await CreateAndReadSnapshotAsync(factory, client, "public-ip-initial", ct);
        Assert.Equal(oldPackage, Assert.Single(ReadPins(original), item => item.Provider == "azure-extractor").PackageId);
        CommitRunResponse initialSeal = await AssertVerifiedSealAsync(client, original, ct);
        byte[] initialTrace = await ReadTraceFromExportAsync();

        Guid newPackage = await UploadInventoryAsync(client, ct, newerCapture: true);
        Assert.NotEqual(oldPackage, newPackage);
        var (fresh, _) = await CreateAndReadSnapshotAsync(factory, client, "public-ip-removed", ct);
        Assert.Equal(newPackage, Assert.Single(ReadPins(fresh), item => item.Provider == "azure-extractor").PackageId);
        Assert.NotEqual(original.RunId, fresh.RunId);

        CommitRunResponse replayedSeal = await AssertVerifiedSealAsync(client, original, ct);
        Assert.Equal(initialSeal.CommittedArtifactInventory.Select(item => (item.ArtifactName, item.ContentHashSha256)),
            replayedSeal.CommittedArtifactInventory.Select(item => (item.ArtifactName, item.ContentHashSha256)));
        byte[] replayedTrace = await ReadTraceFromExportAsync();
        Assert.Equal(initialTrace, replayedTrace);
        Assert.Equal(SHA256.HashData(initialTrace), SHA256.HashData(replayedTrace));

        using HttpResponseMessage replay = await client.PostAsJsonAsync("/v1/authority/replay",
            new { runId = original.RunId, mode = ReplayMode.ReconstructOnly }, Json, ct);
        ReplayResponse summary = await replay.ReadJsonForTestAsync<ReplayResponse>(Json, ct);
        Assert.Equal(original.RunId, summary.RunId);
        Assert.True(summary.Validation.ManifestHashMatches);
        Assert.False(summary.HasRebuildOutput);

        async Task<byte[]> ReadTraceFromExportAsync()
        {
            using HttpResponseMessage export = await client.GetAsync(
                $"/v1/architecture/review/{original.RunId:D}/review-trail/export", ct);
            await export.EnsureSuccessForTestAsync();
            using var buffer = new MemoryStream(await export.Content.ReadAsByteArrayAsync(ct), writable: false);
            using var zip = new ZipArchive(buffer, ZipArchiveMode.Read);
            var entry = Assert.IsType<ZipArchiveEntry>(zip.GetEntry("decision-traces.json"));
            await using Stream trace = entry.Open();
            using var destination = new MemoryStream();
            await trace.CopyToAsync(destination, ct);
            Assert.True(destination.Length > 0);
            return destination.ToArray();
        }
    }

    [SkippableFact]
    public async Task Missing_optional_inventory_holds_the_named_check_without_inventing_a_finding()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, client, "optional", ct);
        Assert.DoesNotContain(ReadPins(header), pin => pin.Provider == "azure-extractor");
        Assert.DoesNotContain(snapshot.Findings, finding => finding.EngineType == Engine || finding.FindingType == FindingType);
        Assert.DoesNotContain(snapshot.EngineFailures, failure => failure.EngineType == Engine);
        Assert.Contains(snapshot.InsightDensityCuration?.HeldCheckLedgerEntries ?? [],
            held => held.InputCode == HeldCheckInputCode.AzureInventoryZip && held.EngineTypes.Contains(Engine));

        await AssertVerifiedSealAsync(client, header, ct);
    }

    [SkippableFact]
    public async Task Same_tenant_other_project_cannot_read_replay_or_export_a_warm_snapshot()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(3));
        CancellationToken ct = budget.Token;
        FocusedBoundaryTestEvidence.Stage(output, "scope-host-start");
        await using WarmCacheSqlApiFactory factory = new();
        using HttpClient owner = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        FocusedBoundaryTestEvidence.Stage(output, "scope-seed-evidence");
        await UploadInventoryAsync(owner, ct);

        (RunRecord header, FindingsSnapshot snapshot) = await CreateAndReadSnapshotAsync(factory, owner, "warm-isolation", ct);
        Finding protectedFinding = Assert.Single(snapshot.Findings, row => row.EngineType == Engine && row.FindingType == FindingType);
        string readUrl = $"/v1/architecture/review/{header.RunId:D}/findings";
        string exportUrl = $"/v1/architecture/review/{header.RunId:D}/review-trail/export";
        string careerZipUrl = $"/v1/artifacts/reviews/{header.RunId:D}/export";
        const string replayUrl = "/v1/authority/replay";
        var replayRequest = new { runId = header.RunId, mode = ReplayMode.ReconstructOnly };

        using (HttpResponseMessage read = await owner.GetAsync(readUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-read", HttpStatusCode.OK, read);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-read-payload");
            RunFindingsListResponse visible = await read.ReadJsonForTestAsync<RunFindingsListResponse>(Json, ct);
            Assert.Contains(visible.Items, item => item.FindingId == protectedFinding.FindingId);
        }
        using (HttpResponseMessage replay = await owner.PostAsJsonAsync(replayUrl, replayRequest, Json, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-replay", HttpStatusCode.OK, replay);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-replay-payload");
            ReplayResponse visible = await replay.ReadJsonForTestAsync<ReplayResponse>(Json, ct);
            Assert.Equal(header.RunId, visible.RunId);
            Assert.True(visible.Validation.FindingsPresent);
            Assert.True(visible.Validation.ManifestHashMatches);
            Assert.False(visible.HasRebuildOutput);
        }
        using (HttpResponseMessage export = await owner.GetAsync(exportUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-export", HttpStatusCode.OK, export);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-export-payload");
            Assert.Equal("application/zip", export.Content.Headers.ContentType?.MediaType);

            byte[] zipBytes = await export.Content.ReadAsByteArrayAsync(ct);
            await using var zipStream = new MemoryStream(zipBytes, writable: false);
            using ZipArchive bundle = new(zipStream, ZipArchiveMode.Read);

            ZipArchiveEntry summary = Assert.IsType<ZipArchiveEntry>(bundle.GetEntry("run-summary.json"));
            await using Stream summaryBytes = summary.Open();
            using JsonDocument summaryJson = await JsonDocument.ParseAsync(summaryBytes, cancellationToken: ct);
            Assert.Equal(header.RunId, Guid.Parse(summaryJson.RootElement.GetProperty("runId").GetString()!));
            Assert.True(summaryJson.RootElement.GetProperty("isCommitted").GetBoolean());
            Assert.NotNull(bundle.GetEntry("decision-traces.json"));
        }
        // This direct-intake fixture has no asserted career trail. The review trail can be exported,
        // but the separate career ZIP must remain blocked and must not disclose bytes.
        using (HttpResponseMessage archive = await owner.GetAsync(careerZipUrl, ct))
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-owner-career-zip-held", HttpStatusCode.Conflict, archive);
            FocusedBoundaryTestEvidence.Stage(output, "scope-owner-career-zip-problem");
            Assert.Equal("application/problem+json", archive.Content.Headers.ContentType?.MediaType);
            using JsonDocument problem = JsonDocument.Parse(await archive.Content.ReadAsStringAsync(ct));
            Assert.Equal(ProblemTypes.CareerArtifactBlocked, problem.RootElement.GetProperty("type").GetString());
            Assert.Equal("asserted_trail_empty", problem.RootElement.GetProperty("blockReasonCode").GetString());
        }

        FocusedBoundaryTestEvidence.Stage(output, "scope-seed-other-project");
        Guid otherProject = Guid.NewGuid();
        await AddProjectInSameWorkspaceAsync(factory.SqlConnectionString, otherProject, ct);
        using HttpClient other = Security.IntegrationTestTenantIsolationClients.CreateScopedClient(
            factory, Scope.TenantId, Scope.WorkspaceId, otherProject);

        // A positive control proves this project can use the same HTTP surface, rather than being
        // rejected by authentication or a nonexistent project before reaching the ownership check.
        using HttpResponseMessage otherCreate = await other.PostArchitectureRequestForTestAsync(CreateRequest("other-project"), ct);
        FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-other-create", HttpStatusCode.Created, otherCreate);
        FocusedBoundaryTestEvidence.Stage(output, "scope-other-run-ownership");
        CreateRunResponseDto ownRun = await otherCreate.ReadJsonForTestAsync<CreateRunResponseDto>(Json, ct);
        ScopeContext otherScope = new() { TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ProjectId = otherProject };
        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        var otherHeader = Assert.IsType<RunRecord>(await runs.GetByIdAsync(otherScope, Guid.Parse(ownRun.Run.RunId), ct));
        Assert.Equal(otherProject, otherHeader.ScopeProjectId);
        using HttpResponseMessage otherOwnRead = await other.GetAsync($"/v1/architecture/review/{otherHeader.RunId:D}/findings", ct);
        FocusedBoundaryTestEvidence.ExpectStatus(output, "scope-other-own-read", HttpStatusCode.OK, otherOwnRead);

        // The normal scoped SQL repository read in CreateAndReadSnapshotAsync primed the real cache.
        FocusedBoundaryTestEvidence.Stage(output, "scope-owner-warm-cache");
        IHotPathReadCache cache = services.ServiceProvider.GetRequiredService<IHotPathReadCache>();
        FindingsSnapshot? warm = await cache.GetOrCreateAsync<FindingsSnapshot>(
            HotPathCacheKeys.FindingsSnapshot(Scope, snapshot.FindingsSnapshotId),
            _ => throw new InvalidOperationException("The owner findings snapshot was not cached."), ct);
        Assert.Equal(snapshot.FindingsSnapshotId, Assert.IsType<FindingsSnapshot>(warm).FindingsSnapshotId);

        using (HttpResponseMessage deniedRead = await other.GetAsync(readUrl, ct))
            await VerifyDenialAsync("scope-other-read-denied", deniedRead);
        using (HttpResponseMessage deniedReplay = await other.PostAsJsonAsync(replayUrl, replayRequest, Json, ct))
            await VerifyDenialAsync("scope-other-replay-denied", deniedReplay);
        using (HttpResponseMessage deniedExport = await other.GetAsync(exportUrl, ct))
            await VerifyDenialAsync("scope-other-export-denied", deniedExport);
        using (HttpResponseMessage deniedCareerZip = await other.GetAsync(careerZipUrl, ct))
            await VerifyDenialAsync("scope-other-career-zip-denied", deniedCareerZip);

        async Task VerifyDenialAsync(string stage, HttpResponseMessage denied)
        {
            FocusedBoundaryTestEvidence.ExpectStatus(output, stage, HttpStatusCode.NotFound, denied);
            FocusedBoundaryTestEvidence.Stage(output, stage + "-payload");
            string detail = await denied.Content.ReadAsStringAsync(ct);
            Assert.DoesNotContain(protectedFinding.FindingId, detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(snapshot.FindingsSnapshotId.ToString("D"), detail, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Account, detail, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task AddProjectInSameWorkspaceAsync(string connectionString, Guid projectId, CancellationToken ct)
    {
        await using SqlConnection connection = new(connectionString);
        await connection.OpenAsync(ct);
        await using SqlCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO dbo.Projects (Id, TenantId, WorkspaceId, Name, CreatedUtc, IsDeleted)
            VALUES (@projectId, @tenantId, @workspaceId, N'Warm-cache isolation control', SYSUTCDATETIME(), 0)
            """;
        command.Parameters.AddWithValue("@projectId", projectId);
        command.Parameters.AddWithValue("@tenantId", Scope.TenantId);
        command.Parameters.AddWithValue("@workspaceId", Scope.WorkspaceId);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
    }

    private sealed class WarmCacheSqlApiFactory() : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        protected override void ApplySqlCatalogCustomSettings(Dictionary<string, string?> settings)
        {
            base.ApplySqlCatalogCustomSettings(settings);
            settings["Hosting:Role"] = "Api";
            settings["HotPathCache:Enabled"] = "true";
            settings["HotPathCache:Provider"] = "Memory";
            settings["HotPathCache:AbsoluteExpirationSeconds"] = "300";
        }
    }

    [SkippableFact]
    public async Task Missing_policy_required_inventory_fails_before_a_manifest_can_be_sealed()
    {
        RequireSql();
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);

        await RequireInventoryInPolicyAsync(client, ct);
        ArchitectureRequest request = CreateRequest("required");
        using HttpResponseMessage rejected = await client.PostArchitectureRequestForTestAsync(request, ct);

        string detail = await rejected.Content.ReadAsStringAsync(ct);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("authority pipeline halts before decisioning", detail, StringComparison.OrdinalIgnoreCase);

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord header = Assert.Single(await runs.ListByProjectAsync(Scope, request.SystemName, 10, ct),
            run => run.ArchitectureRequestId == request.RequestId);
        // The stage transaction rolled back. An admitted run may remain, but not its evidence or seal.
        Assert.Null(header.FindingsSnapshotId);
        Assert.Null(header.GoldenManifestId);
        Assert.Null(header.ArtifactBundleId);
    }

    private static void RequireSql() =>
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

    private static ArchitectureRequest CreateRequest(string suffix) => new()
    {
        RequestId = $"authority-evidence-{suffix}",
        SystemName = $"AuthorityEvidence-{suffix}",
        Description = "Review the synthetic Azure storage workload in this isolated evidence contract fixture.",
        Environment = "prod",
        CloudProvider = ArchLucid.Contracts.Common.CloudProvider.Azure,
        IntakeTransparencyTrail = new(),
    };

    private static async Task<(RunRecord Run, FindingsSnapshot Snapshot)> CreateAndReadSnapshotAsync(
        ArchLucidApiFactory factory, HttpClient client, string suffix, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.PostArchitectureRequestForTestAsync(CreateRequest(suffix), ct);
        CreateRunResponseDto created = await response.ReadJsonForTestAsync<CreateRunResponseDto>(Json, ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Guid runId = Guid.Parse(created.Run.RunId);

        using IServiceScope services = factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord header = Assert.IsType<RunRecord>(await runs.GetByIdAsync(Scope, runId, ct));
        Guid snapshotId = Assert.IsType<Guid>(header.FindingsSnapshotId);
        IFindingsSnapshotRepository findings = services.ServiceProvider.GetRequiredService<IFindingsSnapshotRepository>();
        FindingsSnapshot snapshot = Assert.IsType<FindingsSnapshot>(await findings.GetByIdAsync(Scope, snapshotId, ct));
        Assert.Equal(runId, snapshot.RunId);
        Assert.Equal(snapshotId, snapshot.FindingsSnapshotId);
        Assert.Equal(header.GraphSnapshotId, snapshot.GraphSnapshotId);
        Assert.Equal(FindingsSnapshotGenerationStatus.Complete, snapshot.GenerationStatus);
        Assert.False(snapshot.CoverageOutputUnavailable);

        return (header, snapshot);
    }

    private static async Task<FindingsSnapshot> ReadPersistedSnapshotJsonAsync(
        ArchLucidApiFactory factory, RunRecord run, Guid snapshotId, CancellationToken ct)
    {
        // SQL's relational snapshot reader omits per-finding raw refs. Verify the refs in the
        // full snapshot copy written in the same transaction, bound to the already scoped run.
        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);
        await using SqlCommand read = connection.CreateCommand();
        read.CommandText = """
            SELECT s.FindingsJson
            FROM dbo.FindingsSnapshots AS s
            INNER JOIN dbo.Runs AS r ON r.RunId = s.RunId AND r.FindingsSnapshotId = s.FindingsSnapshotId
            WHERE r.RunId = @runId AND s.FindingsSnapshotId = @snapshotId
                AND r.TenantId = @tenantId AND r.WorkspaceId = @workspaceId AND r.ScopeProjectId = @projectId
            """;
        read.Parameters.AddWithValue("@runId", run.RunId);
        read.Parameters.AddWithValue("@snapshotId", snapshotId);
        read.Parameters.AddWithValue("@tenantId", Scope.TenantId);
        read.Parameters.AddWithValue("@workspaceId", Scope.WorkspaceId);
        read.Parameters.AddWithValue("@projectId", Scope.ProjectId);
        string json = Assert.IsType<string>(await read.ExecuteScalarAsync(ct));
        FindingsSnapshot snapshot = JsonEntitySerializer.Deserialize<FindingsSnapshot>(json);
        Assert.Equal(run.RunId, snapshot.RunId);
        Assert.Equal(snapshotId, snapshot.FindingsSnapshotId);
        return snapshot;
    }

    private static PinnedEvidencePackageRow[] ReadPins(RunRecord header)
    {
        Assert.Equal(32, header.PinnedEvidencePackagePinsHashSha256?.Length);
        Assert.NotNull(header.PinnedEvidencePackagePinsJson);
        return JsonSerializer.Deserialize<PinnedEvidencePackageRow[]>(header.PinnedEvidencePackagePinsJson, Json)!;
    }

    private static async Task<CommitRunResponse> AssertVerifiedSealAsync(HttpClient client, RunRecord header, CancellationToken ct)
    {
        Assert.NotNull(header.GoldenManifestId);
        Assert.NotNull(header.DecisionTraceId);

        // Read back the existing seal without a helper that refreshes pins or an idempotency key.
        using HttpResponseMessage response = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(header.RunId.ToString("N")), null, ct);
        CommitRunResponse commit = await response.ReadJsonForTestAsync<CommitRunResponse>(Json, ct);
        Assert.Equal(header.RunId, Guid.Parse(commit.Manifest.RunId));
        Assert.Contains(commit.CommittedArtifactInventory, row => row.ArtifactName == "findings-snapshot");
        Assert.Contains(commit.CommittedArtifactInventory, row => row.ArtifactName == "decision-trace");
        return commit;
    }

    private static async Task RequireInventoryInPolicyAsync(HttpClient client, CancellationToken ct)
    {
        using HttpResponseMessage created = await client.PostAsJsonAsync("/v1/policy-packs", new
        {
            name = "Authority cohort required inventory",
            description = "Synthetic test policy",
            packType = "ProjectCustom",
            initialContentJson = """{"requiredEngineTypes":["azure-inventory-security-baseline"]}""",
        }, Json, ct);
        PolicyPack pack = await created.ReadJsonForTestAsync<PolicyPack>(Json, ct);
        using HttpResponseMessage assigned = await client.PostAsJsonAsync($"/v1/policy-packs/{pack.PolicyPackId:D}/assign",
            new { version = "1.0.0", isPinned = true }, Json, ct);
        PolicyPackAssignment assignment = await assigned.ReadJsonForTestAsync<PolicyPackAssignment>(Json, ct);
        Assert.True(assignment.IsEnabled);
        Assert.Equal(pack.PolicyPackId, assignment.PolicyPackId);
        Assert.Equal("1.0.0", assignment.PolicyPackVersion);
    }

    private static async Task<Guid> UploadInventoryAsync(HttpClient client, CancellationToken ct,
        bool includePublicIp = false, bool newerCapture = false)
    {
        using MemoryStream stream = new();
        stream.Write(AzureExtractorTestZipBuilder.BuildValidZip(includeManifest: true));
        stream.Position = 0;
        using (ZipArchive archive = new(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            ZipArchiveEntry manifestEntry = archive.GetEntry("manifest.json")!;
            JsonNode manifest;
            using (Stream source = manifestEntry.Open())
                manifest = JsonNode.Parse(source)!;
            manifest["collectionTimestamp"] = DateTimeOffset.UtcNow.AddMinutes(newerCapture ? -1 : -2).ToString("O");

            ReplaceEntry(archive, "manifest.json", manifest.ToJsonString());
            List<object> resources =
            [
                new
                {
                    resourceType = "Microsoft.Storage/storageAccounts", resourceId = Account,
                    name = "cohortstorage", location = "eastus", resourceGroup = "rg",
                    properties = new { allowBlobPublicAccess = true },
                },
            ];
            if (includePublicIp)
            {
                resources.Add(new
                {
                    resourceType = "Microsoft.Network/publicIPAddresses",
                    resourceId = Account[..Account.IndexOf("/providers/", StringComparison.Ordinal)]
                        + "/providers/Microsoft.Network/publicIPAddresses/old-address",
                    name = "old-address", location = "eastus", resourceGroup = "rg",
                    properties = new { publicIPAllocationMethod = "Static" },
                });
            }
            ReplaceEntry(archive, "resources.json", JsonSerializer.Serialize(resources));
        }

        using MultipartFormDataContent form = new();
        using ByteArrayContent zip = new(stream.ToArray());
        zip.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(zip, "file", "authority-cohort-inventory.zip");
        using HttpResponseMessage response = await client.PostAsync("/v1/azure-extractor/upload", form, ct);
        await response.EnsureSuccessForTestAsync();
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using JsonDocument accepted = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return accepted.RootElement.GetProperty("packageId").GetGuid();
    }

    private static void ReplaceEntry(ZipArchive archive, string name, string contents)
    {
        archive.GetEntry(name)!.Delete();
        using StreamWriter writer = new(archive.CreateEntry(name).Open());
        writer.Write(contents);
    }
}
