using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Models;
using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Findings.Payloads;
using ArchLucid.Contracts.Governance.PolicyPacks;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Serialization;
using ArchLucid.TestSupport;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

/// <summary>Authority evidence contract. Does not read or write the legacy simulator baseline.</summary>
[Trait("Category", "Integration")]
[Trait("Suite", "GoldenCohort")]
[Collection("ArchLucidEnvMutation")]
public sealed class AuthorityGoldenCohortEvidenceTests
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

    private static async Task AssertVerifiedSealAsync(HttpClient client, RunRecord header, CancellationToken ct)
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

    private static async Task<Guid> UploadInventoryAsync(HttpClient client, CancellationToken ct)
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
            manifest["collectionTimestamp"] = DateTimeOffset.UtcNow.AddMinutes(-2).ToString("O");

            ReplaceEntry(archive, "manifest.json", manifest.ToJsonString());
            ReplaceEntry(archive, "resources.json", JsonSerializer.Serialize(new[]
            {
                new
                {
                    resourceType = "Microsoft.Storage/storageAccounts", resourceId = Account,
                    name = "cohortstorage", location = "eastus", resourceGroup = "rg",
                    properties = new { allowBlobPublicAccess = true },
                },
            }));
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
