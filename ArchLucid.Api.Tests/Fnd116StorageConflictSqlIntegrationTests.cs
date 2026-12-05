using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

using ArchLucid.Api.Models;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        await using ArchLucidApiFactory factory = new Fnd116SqlApiFactory();
        using HttpClient bootstrap = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        // The bootstrap client refreshes pins around lifecycle calls. Exercise the
        // actual API without that handler so a missing create-time pin cannot be repaired.
        using HttpClient client = factory.CreateClient();
        IntegrationTestSqlClientBootstrap.WireDefaultSqlIntegrationScopeHeaders(client);
        var options = factory.Services.GetRequiredService<IOptionsMonitor<AnalysisStageExecutionOptions>>().CurrentValue;
        Assert.True(options.EnableDurableSecureNowRecovery);
        Assert.True(options.EnableDependencyAwareAnalysisReuse);
        DateTimeOffset capturedAt = DateTimeOffset.UtcNow.AddMinutes(-2);

        output.WriteLine("FND116: upload conflicting observations through the extractor API");
        Capture original = await UploadAsync(client, capturedAt, secondValue: false, ct);
        Assert.Equal(new[] { "false", "true" }, await ReadSqlObservationsAsync(factory, original.SnapshotId, ct));
        await AssertSecureNowCoverageAsync(client, original.SnapshotId, conflict: true, ct);

        // Inline create commits its pinned run header before analysis. The conflicting
        // observations stop decisioning, so creation returns a problem instead of a run DTO.
        string conflictRequestId = TestRequestIds.ForScenario("SQL-FND116-CONFLICT");
        using (HttpResponseMessage rejected = await client.PostArchitectureRequestForTestAsync(conflictRequestId, ct))
        {
            string detail = await rejected.Content.ReadAsStringAsync(ct);
            Assert.True(rejected.StatusCode == HttpStatusCode.BadRequest, detail);
            Assert.Contains(AuthorityAnalysisCoverage.EvidenceConflictMessage, detail, StringComparison.Ordinal);
        }

        string held = await ReadUnsealedRunIdAsync(factory, conflictRequestId, ct);
        await AssertRunPackagePinAsync(factory, held, original.PackageId, ct);

        output.WriteLine("FND116: a finding-merge action cannot clear inventory coverage evidence");
        string mergeRoute = $"/v1/governance/runs/{held}/finding-merge-conflicts/not-a-merge-finding/resolve";
        using (HttpResponseMessage rejected = await client.PostAsJsonAsync(
                   mergeRoute, new { action = "AcceptPrimary" }, ct))
            Assert.True(rejected.StatusCode == HttpStatusCode.Conflict, await rejected.Content.ReadAsStringAsync(ct));
        using (HttpResponseMessage deniedFinalize = await client.PostAsync(
                   IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(held), null, ct))
            Assert.True(deniedFinalize.StatusCode == HttpStatusCode.Conflict, await deniedFinalize.Content.ReadAsStringAsync(ct));
        Assert.Equal(held, await ReadUnsealedRunIdAsync(factory, conflictRequestId, ct));
        using (HttpResponseMessage deniedExport = await client.PostAsync(ExportUrl(held), null, ct))
        {
            string detail = await deniedExport.Content.ReadAsStringAsync(ct);
            Assert.True(deniedExport.StatusCode == HttpStatusCode.Conflict, detail);
            Assert.Contains("committed golden manifest is missing", detail, StringComparison.OrdinalIgnoreCase);
        }

        output.WriteLine("FND116: admit a separately pinned, consistent capture as the positive control");
        Capture consistent = await UploadAsync(client, capturedAt.AddMinutes(1), secondValue: true, ct);
        Assert.NotEqual(original.PackageId, consistent.PackageId);
        Assert.NotEqual(original.SnapshotId, consistent.SnapshotId);
        Assert.Equal(new[] { "true", "true" }, await ReadSqlObservationsAsync(factory, consistent.SnapshotId, ct));
        await AssertSecureNowCoverageAsync(client, consistent.SnapshotId, conflict: false, ct);

        string control = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, Json, TestRequestIds.ForScenario("SQL-FND116-CONSISTENT"), ct);
        await AssertRunPackagePinAsync(factory, control, consistent.PackageId, ct);
        // Inline create already owns the seal. Read it through finalize without
        // re-running legacy agents or refreshing immutable create-time pins.
        using HttpResponseMessage finalize = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(control), null, ct);
        CommitRunResponse first = await finalize.ReadJsonForTestAsync<CommitRunResponse>(Json, ct);
        Assert.Equal(Guid.Parse(control), Guid.Parse(first.Manifest.RunId));
        Assert.Contains(first.CommittedArtifactInventory, row => row.ArtifactName == "findings-snapshot");

        using HttpResponseMessage export = await client.PostAsync(ExportUrl(control), null, ct);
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

    private static async Task<string> ReadUnsealedRunIdAsync(
        ArchLucidApiFactory factory, string requestId, CancellationToken ct)
    {
        await using SqlConnection sql = new(factory.SqlConnectionString);
        await sql.OpenAsync(ct);
        await using SqlCommand select = sql.CreateCommand();
        select.CommandText = """
            SELECT RunId, GoldenManifestId FROM dbo.Runs
            WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ScopeProjectId = @project
                AND ArchitectureRequestId = @requestId
            """;
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        select.Parameters.AddWithValue("@workspace", ScopeIds.DefaultWorkspace);
        select.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);
        select.Parameters.AddWithValue("@requestId", requestId);
        await using SqlDataReader read = await select.ExecuteReaderAsync(ct);
        Assert.True(await read.ReadAsync(ct), "Inline create did not persist its pinned run header.");
        string run = read.GetGuid(0).ToString("N");
        Assert.True(read.IsDBNull(1), "The conflicting run acquired a manifest seal.");
        Assert.False(await read.ReadAsync(ct), "Expected one run for the scoped architecture request.");
        return run;
    }

    private static async Task AssertSecureNowCoverageAsync(HttpClient client, Guid id, bool conflict, CancellationToken ct)
    {
        string reportUrl = $"/v1/operational-security/paths/report?snapshotId={id:D}";
        string? lastCoverageState = null;
        for (int attempt = 0; attempt < 24; attempt++)
        {
            using HttpResponseMessage downloaded = await client.GetAsync(reportUrl + "&download=true", ct);
            await downloaded.EnsureSuccessForTestAsync();
            using JsonDocument downloadBody = JsonDocument.Parse(await downloaded.Content.ReadAsByteArrayAsync(ct));
            var report = Assert.IsType<SecurityEvidencePathReportResponse>(
                downloadBody.RootElement.Deserialize<SecurityEvidencePathReportResponse>(Json));
            if (report.AnalysisCoverage is { } summary)
                lastCoverageState = $"{summary.State} ({string.Join(", ", summary.ReasonCodes)})";
            if (report.AnalysisCoverage?.ResourceCoverage is { } coverage)
            {
                Assert.Equal(id, report.SnapshotId);
                Assert.Equal(id, coverage.EvidenceArtifactId);
                Assert.Equal("attachment", downloaded.Content.Headers.ContentDisposition?.DispositionType);
                Assert.Equal(conflict, report.AnalysisCoverage.ReasonCodes.Contains(Conflict));
                if (conflict)
                    Assert.False(report.AnalysisCoverage.CanAssertAbsence);
                var exported = AssertRows(coverage, conflict);

                // The interactive path report and its downloaded JSON must keep the same
                // conclusion and exact row for this capture. Inspect the wire absence flag
                // as well, since deserializing it into the read-only DTO recomputes it.
                using HttpResponseMessage interactive = await client.GetAsync(reportUrl, ct);
                await interactive.EnsureSuccessForTestAsync();
                Assert.Null(interactive.Content.Headers.ContentDisposition);
                using JsonDocument body = JsonDocument.Parse(await interactive.Content.ReadAsByteArrayAsync(ct));
                var viewed = Assert.IsType<SecurityEvidencePathReportResponse>(
                    body.RootElement.Deserialize<SecurityEvidencePathReportResponse>(Json));
                Assert.Equal(id, viewed.SnapshotId);
                Assert.NotNull(viewed.AnalysisCoverage?.ResourceCoverage);
                Assert.Equal(id, viewed.AnalysisCoverage.ResourceCoverage.EvidenceArtifactId);
                Assert.Equal(report.AnalysisCoverage.State, viewed.AnalysisCoverage.State);
                Assert.Equal(conflict, viewed.AnalysisCoverage.ReasonCodes.Contains(Conflict));
                if (conflict)
                {
                    Assert.False(body.RootElement.GetProperty("analysisCoverage").GetProperty("canAssertAbsence").GetBoolean());
                    Assert.False(downloadBody.RootElement.GetProperty("analysisCoverage").GetProperty("canAssertAbsence").GetBoolean());
                }
                Assert.Equal(exported, AssertRows(viewed.AnalysisCoverage.ResourceCoverage, conflict));

                using HttpResponseMessage response = await client.GetAsync($"/v1/infra-evidence/snapshots/{id:D}/mermaid/preview", ct);
                var diagram = await response.ReadJsonForTestAsync<InfraEvidenceMermaidPreviewResponse>(Json, ct);
                Assert.Equal(id, diagram.SnapshotId);
                Assert.NotNull(diagram.ResourceCoverage);
                Assert.Equal(id, diagram.ResourceCoverage.EvidenceArtifactId);
                Assert.Equal(exported, AssertRows(diagram.ResourceCoverage, conflict));
                return;
            }
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
        Assert.Fail($"SecureNow did not persist resource coverage for snapshot {id:D}. Last coverage state: {lastCoverageState ?? "unknown"}.");
    }

    private static ResourceAnalysisCoverageRow? AssertRows(ResourceAnalysisCoverageDetail coverage, bool conflict)
    {
        var rows = coverage.Rows.Where(row => row.Reason == Conflict).ToArray();
        if (!conflict)
        {
            Assert.Empty(rows);
            return null;
        }
        var disputed = Assert.Single(rows);
        Assert.Equal("AllowBlobPublicAccess", disputed.Dimension);
        Assert.Null(disputed.FindingCount);
        return disputed;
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
        select.CommandText = """
            SELECT PinnedEvidencePackagePinsJson FROM dbo.Runs
            WHERE RunId = @run AND TenantId = @tenant AND WorkspaceId = @workspace AND ScopeProjectId = @project
            """;
        select.Parameters.AddWithValue("@run", Guid.Parse(run));
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        select.Parameters.AddWithValue("@workspace", ScopeIds.DefaultWorkspace);
        select.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);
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
            WHERE TenantId = @tenant AND WorkspaceId = @workspace AND ProjectId = @project AND EventType = @eventType
                AND TRY_CONVERT(uniqueidentifier, JSON_VALUE(DataJson, '$.packageId')) = @package
            """;
        select.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        select.Parameters.AddWithValue("@project", ScopeIds.DefaultProject);
        select.Parameters.AddWithValue("@workspace", ScopeIds.DefaultWorkspace);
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
            foreach (string companion in new[]
            {
                "federated-credentials.json", "entra-group-memberships.json", "application-owners.json",
                "directory-role-assignments.json", "graph-app-role-assignments.json",
                "adf-linked-services.json", "adf-datasets.json", "adf-pipeline-flows.json",
            })
                Replace(companion, "[]");

            void Replace(string name, string value)
            {
                archive.GetEntry(name)?.Delete();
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

    private sealed class Fnd116SqlApiFactory() : ArchLucidApiFactory(sqlAuthorityStorage: true)
    {
        protected override void ApplySqlCatalogCustomSettings(Dictionary<string, string?> settings)
        {
            base.ApplySqlCatalogCustomSettings(settings);
            settings["AnalysisExecution:EnableDurableSecureNowRecovery"] = "true";
            // Only the versioned recovery path writes the scoped resource-coverage receipt.
            settings["AnalysisExecution:EnableDependencyAwareAnalysisReuse"] = "true";
        }
    }

    private sealed record Capture(Guid PackageId, Guid SnapshotId, byte[] Bytes);
}
