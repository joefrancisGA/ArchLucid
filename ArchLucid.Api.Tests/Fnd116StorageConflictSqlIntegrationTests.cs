using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Models;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Provenance;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Data.SqlClient;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed class Fnd116StorageConflictSqlIntegrationTests(ITestOutputHelper output)
{
    private const string Conflict = "unresolved_evidence_conflict";
    private const string Account =
        "/subscriptions/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/fnd116";
    private static readonly JsonSerializerOptions Json = IntegrationTestBase.CreateApiJsonOptions();

    [SkippableFact]
    public async Task Storage_capture_conflict_is_not_adjudicated_by_finding_merge_and_fresh_control_can_seal()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(160));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        DateTimeOffset capturedAt = DateTimeOffset.UtcNow.AddMinutes(-2);

        output.WriteLine("FND116: upload conflicting observations through the extractor API");
        Capture original = await UploadAsync(client, capturedAt, secondValue: false, ct);
        Assert.Equal(new[] { "false", "true" }, await ReadSqlObservationsAsync(factory, original.SnapshotId, ct));
        await AssertSecureNowCoverageAsync(client, original.SnapshotId, conflict: true, ct);

        string held = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, Json, TestRequestIds.ForScenario("SQL-FND116-CONFLICT"), ct);
        using (HttpResponseMessage execute = await client.PostAsync(
                   IntegrationTestRunLifecycleSupport.ExecuteReviewRelativeUrl(held), null, ct))
        {
            Assert.True(execute.IsSuccessStatusCode || execute.StatusCode == HttpStatusCode.Conflict,
                await execute.Content.ReadAsStringAsync(ct));
        }
        await AssertRunPackagePinAsync(factory, held, original.PackageId, ct);
        await AssertAuthorityHeldAsync(client, factory, held, ct);

        output.WriteLine("FND116: a finding-merge action cannot clear inventory coverage evidence");
        string mergeRoute = $"/v1/governance/runs/{held}/finding-merge-conflicts/not-a-merge-finding/resolve";
        using (HttpResponseMessage rejected = await client.PostAsJsonAsync(
                   mergeRoute, new { action = "AcceptPrimary" }, ct))
            Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
        await AssertAuthorityHeldAsync(client, factory, held, ct);
        using (HttpResponseMessage deniedExport = await client.GetAsync(ExportUrl(held), ct))
            Assert.Equal(HttpStatusCode.NotFound, deniedExport.StatusCode);

        output.WriteLine("FND116: admit a separately pinned, consistent capture as the positive control");
        Capture consistent = await UploadAsync(client, capturedAt.AddMinutes(1), secondValue: true, ct);
        Assert.NotEqual(original.PackageId, consistent.PackageId);
        Assert.NotEqual(original.SnapshotId, consistent.SnapshotId);
        Assert.Equal(new[] { "true", "true" }, await ReadSqlObservationsAsync(factory, consistent.SnapshotId, ct));
        await AssertSecureNowCoverageAsync(client, consistent.SnapshotId, conflict: false, ct);

        string control = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, Json, TestRequestIds.ForScenario("SQL-FND116-CONSISTENT"), ct);
        await AssertRunPackagePinAsync(factory, control, consistent.PackageId, ct);
        await client.PostExecuteAndEnsureArchitectureVersionPinForTestAsync(factory, control, ct);
        using HttpResponseMessage finalize = await client.PostFinalizeForTestAsync(factory, control, cancellationToken: ct);
        CommitRunResponse first = await finalize.ReadJsonForTestAsync<CommitRunResponse>(Json, ct);
        Assert.Equal(control, first.Manifest.RunId);
        Assert.Contains(first.CommittedArtifactInventory, row => row.ArtifactName == "findings-snapshot");

        using HttpResponseMessage export = await client.GetAsync(ExportUrl(control), ct);
        await export.EnsureSuccessForTestAsync();
        using (MemoryStream docx = new(await export.Content.ReadAsByteArrayAsync(ct)))
        using (ZipArchive package = new(docx, ZipArchiveMode.Read))
            Assert.NotNull(package.GetEntry("word/document.xml"));

        // Re-read the persisted seal without an idempotency shortcut. This checks the sealed
        // artifact inventory, not historical engine re-execution or adjudication of the first run.
        using HttpResponseMessage repeated = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(control), null, ct);
        CommitRunResponse verified = await repeated.ReadJsonForTestAsync<CommitRunResponse>(Json, ct);
        verified.Manifest.Should().BeEquivalentTo(first.Manifest);
        verified.CommittedArtifactInventory.Should().BeEquivalentTo(first.CommittedArtifactInventory);

        // A later capture must not erase the observations or the original ZIP.
        Assert.Equal(new[] { "false", "true" }, await ReadSqlObservationsAsync(factory, original.SnapshotId, ct));
        using HttpResponseMessage download = await client.GetAsync($"/v1/azure-extractor/packages/{original.PackageId:D}", ct);
        await download.EnsureSuccessForTestAsync();
        Assert.Equal(original.Bytes, await download.Content.ReadAsByteArrayAsync(ct));
        await AssertCaptureAuditAsync(factory, original.PackageId, ct);
        await AssertSecureNowCoverageAsync(client, original.SnapshotId, conflict: true, ct);
    }

    [SkippableFact]
    public async Task Conflict_held_review_keeps_findings_and_graph_visible_but_denies_word_export()
    {
        Skip.If(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.ApiIntegrationSqlEnvironmentVariable))
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(TestDatabaseEnvironment.PersistenceSqlEnvironmentVariable))
            && !OperatingSystem.IsWindows(), "Requires disposable SQL Server integration infrastructure.");

        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(140));
        CancellationToken ct = budget.Token;
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        Capture original = await UploadAsync(client, DateTimeOffset.UtcNow, secondValue: false, ct);
        Assert.Equal(new[] { "false", "true" }, await ReadSqlObservationsAsync(factory, original.SnapshotId, ct));

        string held = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, Json, TestRequestIds.ForScenario("SQL-FND116-PARTIAL-EXPORT"), ct);
        using HttpResponseMessage execute = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.ExecuteReviewRelativeUrl(held), null, ct);
        Assert.True(execute.IsSuccessStatusCode || execute.StatusCode == HttpStatusCode.Conflict);
        await AssertRunPackagePinAsync(factory, held, original.PackageId, ct);
        await AssertAuthorityHeldAsync(client, factory, held, ct);

        // The real conflict holds the seal without preventing scoped findings and graph reads.
        using HttpResponseMessage findings = await client.GetAsync($"/v1/runs/{held}/findings", ct);
        var visibleFindings = await findings.ReadJsonForTestAsync<RunFindingsListResponse>(Json, ct);
        Assert.NotEmpty(visibleFindings.Items);
        using HttpResponseMessage graph = await client.GetAsync($"/v1/evidence-graph/reviews/{Guid.Parse(held):D}", ct);
        var visibleGraph = await graph.ReadJsonForTestAsync<GraphViewModel>(Json, ct);
        Assert.NotEmpty(visibleGraph.Nodes);

        using (HttpResponseMessage deniedDownload = await client.GetAsync($"/v1/runs/{held}/export/docx", ct))
        {
            Assert.Equal(HttpStatusCode.Conflict, deniedDownload.StatusCode);
            Assert.Contains("Export requires a finalized review", await deniedDownload.Content.ReadAsStringAsync(ct),
                StringComparison.OrdinalIgnoreCase);
        }
    }

    private static async Task AssertAuthorityHeldAsync(HttpClient client, ArchLucidApiFactory factory, string run, CancellationToken ct)
    {
        using HttpResponseMessage response = await client.PostFinalizeForTestAsync(factory, run, cancellationToken: ct);
        string detail = await response.Content.ReadAsStringAsync(ct);
        Assert.True(response.StatusCode == HttpStatusCode.Conflict, detail);
        Assert.Contains("Recorded evidence conflicts remain unresolved", detail, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task AssertSecureNowCoverageAsync(HttpClient client, Guid id, bool conflict, CancellationToken ct)
    {
        string reportUrl = $"/v1/operational-security/paths/report?snapshotId={id:D}&download=true";
        for (int attempt = 0; attempt < 24; attempt++)
        {
            using HttpResponseMessage downloaded = await client.GetAsync(reportUrl, ct);
            var report = await downloaded.ReadJsonForTestAsync<SecurityEvidencePathReportResponse>(Json, ct);
            if (report.AnalysisCoverage?.ResourceCoverage is { } coverage)
            {
                Assert.Equal(id, report.SnapshotId);
                Assert.Equal(id, coverage.EvidenceArtifactId);
                Assert.Equal("attachment", downloaded.Content.Headers.ContentDisposition?.DispositionType);
                Assert.Equal(conflict, report.AnalysisCoverage.ReasonCodes.Contains(Conflict));
                if (conflict)
                    Assert.False(report.AnalysisCoverage.CanAssertAbsence);
                AssertRows(coverage, conflict);
                using HttpResponseMessage response = await client.GetAsync($"/v1/infra-evidence/snapshots/{id:D}/mermaid/preview", ct);
                var diagram = await response.ReadJsonForTestAsync<InfraEvidenceMermaidPreviewResponse>(Json, ct);
                Assert.Equal(id, diagram.SnapshotId);
                Assert.NotNull(diagram.ResourceCoverage);
                AssertRows(diagram.ResourceCoverage, conflict);
                return;
            }
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
        Assert.Fail($"SecureNow did not persist resource coverage for snapshot {id:D}.");
    }

    private static void AssertRows(ResourceAnalysisCoverageDetail coverage, bool conflict)
    {
        var rows = coverage.Rows.Where(row => row.Reason == Conflict).ToArray();
        if (!conflict)
        {
            Assert.Empty(rows);
            return;
        }
        var disputed = Assert.Single(rows);
        Assert.Equal("AllowBlobPublicAccess", disputed.Dimension);
        Assert.Null(disputed.FindingCount);
    }

    private static async Task<string[]> ReadSqlObservationsAsync(ArchLucidApiFactory factory, Guid id, CancellationToken ct)
    {
        await using SqlConnection sql = new(factory.SqlConnectionString);
        await sql.OpenAsync(ct);
        await using SqlCommand select = sql.CreateCommand();
        select.CommandText = """
            SELECT LOWER(p.PropertyValue)
            FROM dbo.AzureInventoryResourceProperties AS p
            INNER JOIN dbo.AzureInventoryResources AS r ON r.ResourceRowId = p.ResourceRowId
                AND r.SnapshotId = p.SnapshotId AND r.TenantId = p.TenantId
            WHERE p.SnapshotId = @snapshot AND p.TenantId = @tenant AND p.IsRedacted = 0
                AND LOWER(p.PropertyKey) = 'allowblobpublicaccess' AND LOWER(r.AzureResourceId) = LOWER(@account)
            ORDER BY LOWER(p.PropertyValue)
            """;
        select.Parameters.AddWithValue("@snapshot", id);
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        select.Parameters.AddWithValue("@account", Account);
        await using SqlDataReader read = await select.ExecuteReaderAsync(ct);
        List<string> values = [];
        while (await read.ReadAsync(ct))
            values.Add(read.GetString(0));
        return values.ToArray();
    }

    private static async Task AssertRunPackagePinAsync(ArchLucidApiFactory factory, string run, Guid package, CancellationToken ct)
    {
        await using SqlConnection sql = new(factory.SqlConnectionString);
        await sql.OpenAsync(ct);
        await using SqlCommand select = sql.CreateCommand();
        select.CommandText = "SELECT PinnedEvidencePackagePinsJson FROM dbo.Runs WHERE RunId = @run AND TenantId = @tenant";
        select.Parameters.AddWithValue("@run", Guid.Parse(run));
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        string? pins = await select.ExecuteScalarAsync(ct) as string;
        Assert.NotNull(pins);
        using JsonDocument document = JsonDocument.Parse(pins);
        Assert.Contains(document.RootElement.EnumerateArray(), p => p.GetProperty("packageId").GetGuid() == package);
    }

    private static async Task AssertCaptureAuditAsync(ArchLucidApiFactory factory, Guid package, CancellationToken ct)
    {
        await using SqlConnection sql = new(factory.SqlConnectionString);
        await sql.OpenAsync(ct);
        await using SqlCommand select = sql.CreateCommand();
        select.CommandText = """
            SELECT COUNT(*) FROM dbo.AuditEvents
            WHERE TenantId = @tenant AND ProjectId = @project AND EventType = @eventType
                AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(DataJson, '$.packageId')) = @package
            """;
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        select.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);
        select.Parameters.AddWithValue("@eventType", AuditEventTypes.AzureExtractorPackageIngestSucceeded);
        select.Parameters.AddWithValue("@package", package);
        Assert.Equal(1, await select.ExecuteScalarAsync(ct));
    }

    private static async Task<Capture> UploadAsync(HttpClient client, DateTimeOffset capturedAt, bool secondValue, CancellationToken ct)
    {
        using MemoryStream stream = new();
        stream.Write(AzureExtractorTestZipBuilder.BuildValidZip(includeManifest: true));
        stream.Position = 0;
        using (ZipArchive archive = new(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            JsonNode manifest;
            using (Stream source = archive.GetEntry("manifest.json")!.Open())
                manifest = JsonNode.Parse(source)!;
            manifest["collectionTimestamp"] = capturedAt.ToUniversalTime().ToString("O");
            Replace("manifest.json", manifest.ToJsonString());
            Replace("resources.json", JsonSerializer.Serialize(new[] { Resource(true), Resource(secondValue) }));

            void Replace(string name, string value)
            {
                archive.GetEntry(name)!.Delete();
                using StreamWriter writer = new(archive.CreateEntry(name).Open());
                writer.Write(value);
            }
        }
        byte[] bytes = stream.ToArray();
        using MultipartFormDataContent form = new();
        using ByteArrayContent zip = new(bytes);
        zip.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
        form.Add(zip, "file", "fnd116-storage-fixture.zip");
        using HttpResponseMessage response = await client.PostAsync("/v1/azure-extractor/upload", form, ct);
        Assert.True(response.StatusCode == HttpStatusCode.Accepted, await response.Content.ReadAsStringAsync(ct));
        using JsonDocument accepted = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return new(accepted.RootElement.GetProperty("packageId").GetGuid(),
            accepted.RootElement.GetProperty("snapshotId").GetGuid(), bytes);
    }

    private static object Resource(bool value) => new
    {
        resourceType = "Microsoft.Storage/storageAccounts", resourceId = Account, name = "fnd116",
        location = "eastus", resourceGroup = "rg", properties = new { allowBlobPublicAccess = value },
    };

    private static string ExportUrl(string run) => $"/v1/architecture/review/{run}/analysis-report/export/docx";

    private sealed record Capture(Guid PackageId, Guid SnapshotId, byte[] Bytes);
}
