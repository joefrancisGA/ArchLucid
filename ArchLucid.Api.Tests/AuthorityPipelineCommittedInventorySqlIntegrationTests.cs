using System.Net;
using System.Text.Json;

using ArchLucid.Api.Models;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using Microsoft.Data.SqlClient;

using Xunit.Abstractions;

namespace ArchLucid.Api.Tests;

[Trait("Category", "Integration")]
[Trait("Suite", "Core")]
[Collection("ArchLucidEnvMutation")]
public sealed class AuthorityPipelineCommittedInventorySqlIntegrationTests(ITestOutputHelper output)
{
    [SkippableFact]
    public async Task Fresh_sql_review_finalization_replays_the_sealed_artifact_inventory()
    {
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory);
        JsonSerializerOptions jsonOptions = IntegrationTestBase.CreateApiJsonOptions();
        string runId = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, jsonOptions, TestRequestIds.ForScenario("SQL-SEALED-INVENTORY"));

        using HttpResponseMessage finalize = await client.PostFinalizeForTestAsync(factory, runId);
        CommitRunResponse first = await finalize.ReadJsonForTestAsync<CommitRunResponse>(jsonOptions);

        first.Manifest.RunId.Should().Be(runId);
        first.CommittedArtifactInventory.Select(row => row.ArtifactName).Should().BeEquivalentTo(
            ["golden-manifest", "findings-snapshot", "decision-trace", "artifact-bundle"]);
        foreach (CommitRunCommittedArtifactInventoryEntry row in first.CommittedArtifactInventory)
        {
            Convert.FromHexString(row.ContentHashSha256).Should().HaveCount(32);
        }

        // No idempotency key. Finalize must read and verify the persisted inventory again.
        using HttpResponseMessage replay = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(runId), null);
        CommitRunResponse repeated = await replay.ReadJsonForTestAsync<CommitRunResponse>(jsonOptions);

        repeated.Manifest.Should().BeEquivalentTo(first.Manifest);
        repeated.CommittedArtifactInventory.Should().BeEquivalentTo(first.CommittedArtifactInventory);

        // Change a persisted snapshot field that is hashed even when there are zero findings.
        await ChangeFindingsSnapshotTimestampAsync(factory, runId, CancellationToken.None);
        using HttpResponseMessage changed = await client.PostAsync(
            IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(runId), null);
        Assert.Equal(HttpStatusCode.Conflict, changed.StatusCode);
        Assert.Contains("findings-snapshot", await changed.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [SkippableFact]
    public async Task Repeat_finalize_rejects_a_corrupt_persisted_inventory_hash()
    {
        ReportStage("bootstrap");
        await using ArchLucidApiFactory factory = new(sqlAuthorityStorage: true);
        using CancellationTokenSource budget = new(TimeSpan.FromMinutes(2));
        CancellationToken ct = budget.Token;
        using HttpClient client = await IntegrationTestSqlClientBootstrap.CreateSqlIntegrationClientAsync(factory, ct);
        ReportStage("create-review");
        string runId = await IntegrationTestRunLifecycleSupport.CreateArchitectureRunForTestAsync(
            client, IntegrationTestBase.CreateApiJsonOptions(), TestRequestIds.ForScenario("SQL-CORRUPT-INVENTORY"), ct);
        ReportStage("initial-finalize");
        using HttpResponseMessage finalize = await client.PostFinalizeForTestAsync(factory, runId, cancellationToken: ct);
        ReportStage(FormattableString.Invariant($"initial-status {(int)finalize.StatusCode}"));
        await finalize.EnsureSuccessForTestAsync();

        string finalizeUrl = IntegrationTestRunLifecycleSupport.FinalizeReviewRelativeUrl(runId);
        ReportStage("control-repeat-finalize");
        using HttpResponseMessage control = await client.PostAsync(finalizeUrl, null, ct);
        ReportStage(FormattableString.Invariant($"control-repeat-status {(int)control.StatusCode}"));
        await control.EnsureSuccessForTestAsync();

        ReportStage("prepare-fixture");
        await using SqlConnection connection = new(factory.SqlConnectionString);
        await connection.OpenAsync(ct);
        using SqlCommand corrupt = connection.CreateCommand();
        corrupt.CommandText = """
            UPDATE manifest
            SET HasherBoundJson = JSON_MODIFY(manifest.HasherBoundJson,
                'strict $.CommittedArtifactInventory[0].ContentHashSha256', @wrongHash)
            FROM dbo.GoldenManifests AS manifest
            INNER JOIN dbo.Runs AS run
                ON run.GoldenManifestId = manifest.ManifestId
                AND run.TenantId = manifest.TenantId
            WHERE run.RunId = @runId;
            """;
        corrupt.Parameters.AddWithValue("@runId", Guid.Parse(runId));
        corrupt.Parameters.AddWithValue("@wrongHash", new string('0', 64));
        int rowsChanged = await corrupt.ExecuteNonQueryAsync(ct);
        ReportStage(FormattableString.Invariant($"fixture-row-count {rowsChanged}"));
        rowsChanged.Should().Be(1, "only this disposable test run may be modified");

        ReportStage("repeat-finalize");
        using HttpResponseMessage replay = await client.PostAsync(finalizeUrl, null, ct);
        ReportStage(FormattableString.Invariant($"repeat-status {(int)replay.StatusCode}"));
        // The HTTP contract exposes a generic conflict. AuthorityCommitRecoveryVerifierTests
        // isolates the inventory mismatch check without depending on response wording.
        replay.StatusCode.Should().Be(HttpStatusCode.Conflict);
        ReportStage("cleanup");
    }

    private static async Task ChangeFindingsSnapshotTimestampAsync(ArchLucidApiFactory factory, string runId, CancellationToken ct)
    {
        await using SqlConnection sql = new(factory.SqlConnectionString);
        await sql.OpenAsync(ct);
        await using SqlCommand update = sql.CreateCommand();
        update.CommandText = """
            UPDATE snapshot SET CreatedUtc = DATEADD(second, 1, snapshot.CreatedUtc)
            FROM dbo.FindingsSnapshots snapshot
            INNER JOIN dbo.Runs run ON run.FindingsSnapshotId = snapshot.FindingsSnapshotId
                AND run.TenantId = snapshot.TenantId AND run.WorkspaceId = snapshot.WorkspaceId
                AND run.ScopeProjectId = snapshot.ProjectId
            WHERE run.RunId = @run AND run.TenantId = @tenant;
            """;
        update.Parameters.AddWithValue("@run", Guid.Parse(runId));
        update.Parameters.AddWithValue("@tenant", ScopeIds.DefaultTenant);
        Assert.Equal(1, await update.ExecuteNonQueryAsync(ct));
    }

    private void ReportStage(string stage) => output.WriteLine($"ARCHLUCID_SQL_INVENTORY_STAGE {stage}");
}
