using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using ArchLucid.Api.Models;
using ArchLucid.Api.Tests.TestDtos;
using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Agents;
using ArchLucid.Contracts.User;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Application.Runs.Finalization;
using ArchLucid.Contracts.Manifest;
using ArchLucid.Core.GoldenCorpus;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Tests;

/// <summary>
///     Simulator create regression and end-to-end comparison against locked <c>cohort.json</c> expectations.
/// </summary>
[Trait("Category", "Slow")]
[Trait("Suite", "GoldenCohort")]
public sealed class GoldenCohortSimulatorDriftTests(ArchLucidApiFactory factory) : IntegrationTestBase(factory)
{
    private static readonly ScopeContext DefaultScope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject,
    };

    [Fact]
    public async Task Simulator_create_seals_the_run_with_its_strengthened_knowledge_model()
    {
        GoldenCohortItem item = new()
        {
            Id = "create-ownership-regression",
            Title = "Baseline Azure web workload (single region)",
        };

        using HttpResponseMessage response = await Client.PostArchitectureRequestForTestAsync(
            GoldenCohortArchitectureRequestFactory.FromCohortItem(item));
        CreateRunResponseDto created = await response.ReadJsonForTestAsync<CreateRunResponseDto>(JsonOptions);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        using IServiceScope services = Factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord header = await runs.GetByIdAsync(DefaultScope, Guid.Parse(created.Run.RunId), CancellationToken.None)
            ?? throw new InvalidOperationException("The create response did not reference a persisted run.");

        header.GoldenManifestId.Should().NotBeNull();
        header.GraphSnapshotId.Should().NotBeNull();
        header.FindingsSnapshotId.Should().NotBeNull();
        header.PinnedKnowledgeModelContentHashSha256.Should().HaveCount(32);
        IArchitectureKnowledgeModelAccess knowledgeModels =
            services.ServiceProvider.GetRequiredService<IArchitectureKnowledgeModelAccess>();
        var model = await knowledgeModels.GetForLoadedRunAsync(DefaultScope, header);
        model.Should().NotBeNull();
        model!.ModelId.Should().Be(header.KnowledgeModelId);
    }

    [SkippableFact]
    public async Task Simulator_path_matches_locked_baseline_when_enabled()
    {
        Skip.IfNot(
            string.Equals(
                Environment.GetEnvironmentVariable("ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCKED"),
                "true",
                StringComparison.OrdinalIgnoreCase));

        string cohortPath = Path.Combine(AppContext.BaseDirectory, "golden-cohort", "cohort.json");
        Assert.True(File.Exists(cohortPath),
            $"Missing {cohortPath} (link tests/golden-cohort/cohort.json in project).");

        GoldenCohortDocument document = GoldenCohortDocument.Load(cohortPath);
        bool hasPlaceholder = document.Items.Any(static item =>
            string.Equals(
                item.ExpectedCommittedManifestSha256.Trim(),
                GoldenCohortBaselineConstants.UnlockedManifestSha256Placeholder,
                StringComparison.OrdinalIgnoreCase));

        if (hasPlaceholder)
        {
            Assert.Fail(
                "ARCHLUCID_GOLDEN_COHORT_BASELINE_LOCKED is true but cohort.json still contains SHA placeholders. "
                + "Clear the repository variable or run `archlucid golden-cohort lock-baseline --write` after owner approval (PENDING_QUESTIONS item 33).");
        }

        // Simulator SHA lock is Guided/eval (ADR 0086), not Working career export. Default workspace
        // mode is Working, which applies the 47-engine career-export floor and blocks finalize.
        HttpResponseMessage workspaceModeResponse = await Client.PutAsync(
            "/v1/user/preferences/workspace-mode",
            JsonContent(new SetWorkspaceModeRequest { Mode = WorkspaceModeValues.Guided }));
        await workspaceModeResponse.EnsureSuccessForTestAsync();

        int cap = document.Items.Count;
        string? capRaw = Environment.GetEnvironmentVariable("ARCHLUCID_GOLDEN_COHORT_DRIFT_ITEM_CAP");

        if (int.TryParse(capRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCap) && parsedCap > 0
            && parsedCap < cap)
            cap = parsedCap;

        List<GoldenCohortDriftRow> rows = [];
        int unavailableCategoryChecks = 0;

        for (int i = 0; i < cap; i++)
        {
            GoldenCohortItem item = document.Items[i];

            HttpResponseMessage createResponse = await Client.PostArchitectureRequestForTestAsync(GoldenCohortArchitectureRequestFactory.FromCohortItem(item));

            CreateRunResponseDto? created =
                await createResponse.ReadJsonForTestAsync<CreateRunResponseDto>(JsonOptions);
            created.Should().NotBeNull();

            string runId = created.Run.RunId;

            await ExecuteForTestAsync(runId);
            HttpResponseMessage commitResponse = await Client.PostFinalizeForTestAsync(Factory, runId);
            CommitRunResponse commitPayload =
                await commitResponse.ReadJsonForTestAsync<CommitRunResponse>(JsonOptions);
            GoldenManifest manifest = commitPayload.Manifest;

            manifest.Should().NotBeNull();

            GetRunResponseDto runPayload = await Client.GetRunReviewForTestAsync(runId, JsonOptions);

            RunRecord header = HarnessRunRecordFactory.FromRunDto(runPayload.Run);

            GoldenManifestCreateTimePinCommitment? createTimePins =
                RunHeaderCreateTimePinCommitmentFactory.TryFromRunHeader(header);

            IReadOnlyList<CommittedArtifactInventoryFingerprintRow>? inventoryRows = null;

            if (commitPayload.CommittedArtifactInventory.Count > 0)
            {
                List<Core.Manifest.Sections.CommittedArtifactInventoryEntry> entries =
                    commitPayload.CommittedArtifactInventory
                        .Select(static row =>
                            new Core.Manifest.Sections.CommittedArtifactInventoryEntry
                            {
                                ArtifactName = row.ArtifactName,
                                ContentType = row.ContentType,
                                ContentHashSha256 = row.ContentHashSha256,
                                Producer = row.Producer,
                                CapturedUtc = row.CapturedUtc,
                            })
                        .ToList();

                inventoryRows = CommittedArtifactInventoryFingerprintProjector.FromEntries(entries);
            }

            // Named arg keeps ArchitectureReviewRobustnessWave15 Suggestion141 source probe honest.
            string actualSha = GoldenManifestFingerprint.ComputeContentSha256Hex(
                manifest,
                createTimePins,
                committedArtifactInventory: inventoryRows ?? []);
            string expectedSha = item.ExpectedCommittedManifestSha256.Trim();
            bool shaMatches = string.Equals(actualSha, expectedSha, StringComparison.OrdinalIgnoreCase);

            SortedSet<string> expectedCategories = new(StringComparer.Ordinal);

            foreach (string c in item.ExpectedFindingCategories.Where(c => !string.IsNullOrWhiteSpace(c)))
            {
                expectedCategories.Add(c.Trim());
            }

            (string actualCategories, bool categoryMatches) = CompareLegacyCategories(runPayload.Results, expectedCategories);
            if (runPayload.Results.Count == 0)
            {
                unavailableCategoryChecks++;
                actualCategories += ". " + await DescribeAuthoritySnapshotAsync(Guid.Parse(runId));
            }

            rows.Add(
                new GoldenCohortDriftRow(
                    item.Id,
                    expectedSha,
                    actualSha,
                    shaMatches,
                    string.Join(", ", expectedCategories),
                    actualCategories,
                    categoryMatches));
        }

        string preamble =
            "Simulator path: POST /v1/architecture/request → execute → commit; "
            + "SHA from `GoldenManifestFingerprint.ComputeContentSha256Hex` (excludes RunId/CreatedUtc/DecisionTraceIds); "
            + "The category oracle still uses persisted legacy agent results. Authority findings are diagnostic only. "
            + "An unavailable category check fails the gate but is not evidence of category drift.";

        string markdown = GoldenCohortDriftMarkdown.BuildReport(TimeProvider.System.GetUtcNow(), rows, preamble);
        // Compact table stays under FluentAssertions MaxLines so all 20 SHA actuals appear in CI logs.
        string compact = GoldenCohortDriftMarkdown.BuildCompactShaTable(rows);
        if (unavailableCategoryChecks > 0)
        {
            // Keep the compact table at its current line count and distinguish unavailable checks from measured mismatches.
            compact = compact.TrimEnd()
                + $" Of the failed category checks, {unavailableCategoryChecks.ToString(CultureInfo.InvariantCulture)} were unavailable."
                + Environment.NewLine;
        }

        Console.WriteLine(compact);
        await WriteDriftDiagnosticsAsync(markdown, compact, rows, unavailableCategoryChecks == 0);

        rows.Should().OnlyContain(static r => r.ShaMatches && r.CategoryMatches, compact);
    }

    internal static (string Actual, bool Matches) CompareLegacyCategories(
        IReadOnlyCollection<AgentResult> results,
        SortedSet<string> expectedCategories)
    {
        if (results.Count == 0)
            return ("Unavailable (no legacy agent results)", false);

        SortedSet<string> categories = GoldenCohortFindingCategoryAggregator.DistinctCategories(results);

        return (string.Join(", ", categories), categories.SetEquals(expectedCategories));
    }

    private async Task<string> DescribeAuthoritySnapshotAsync(Guid runId)
    {
        using IServiceScope services = Factory.Services.CreateScope();
        IRunRepository runs = services.ServiceProvider.GetRequiredService<IRunRepository>();
        RunRecord? stored = await runs.GetByIdAsync(DefaultScope, runId, CancellationToken.None);
        if (stored?.FindingsSnapshotId is not Guid snapshotId)
            return "Authority findings snapshot was not attached to the run.";

        IFindingsSnapshotRepository findings = services.ServiceProvider.GetRequiredService<IFindingsSnapshotRepository>();
        FindingsSnapshot? snapshot = await findings.GetByIdAsync(DefaultScope, snapshotId, CancellationToken.None);
        if (snapshot is null || snapshot.RunId != runId || snapshot.CoverageOutputUnavailable)
            return "Authority findings snapshot was not available for the scoped run.";

        string categories = string.Join(", ", snapshot.Findings
            .Select(static finding => finding.Category.Trim())
            .Where(static category => category.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static category => category, StringComparer.Ordinal));

        return FormattableString.Invariant(
            $"Authority snapshot ({snapshot.GenerationStatus}): {snapshot.Findings.Count} findings, {snapshot.ChecklistCoverage.Count} checklist, {snapshot.WithheldFindings.Count} withheld, {snapshot.EngineFailures.Count} engine failures, {snapshot.InsightDensityCuration?.HeldCheckLedgerEntries.Count ?? 0} held-input groups. Categories: {(categories.Length > 0 ? categories : "none")}.");
    }

    private async Task WriteDriftDiagnosticsAsync(
        string markdown,
        string compact,
        IReadOnlyList<GoldenCohortDriftRow> rows,
        bool canWriteRelockActuals)
    {
        string? reportRoot = Environment.GetEnvironmentVariable("ARCHLUCID_GOLDEN_COHORT_DRIFT_REPORT_ROOT");

        if (!string.IsNullOrWhiteSpace(reportRoot))
            await WriteDriftReportFilesAsync(reportRoot, markdown, rows, canWriteRelockActuals);

        string? summaryPath = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");

        if (string.IsNullOrWhiteSpace(summaryPath))
            return;

        await File.AppendAllTextAsync(
            summaryPath,
            markdown + Environment.NewLine + compact + Environment.NewLine);
    }

    internal static async Task WriteDriftReportFilesAsync(
        string reportRoot,
        string markdown,
        IReadOnlyList<GoldenCohortDriftRow> rows,
        bool canWriteRelockActuals)
    {
        Directory.CreateDirectory(reportRoot);
        string actualsPath = Path.Combine(reportRoot, "golden-cohort-drift-actuals.json");

        // Incomplete measurements cannot be used to re-lock, including on a repeated report root.
        if (!canWriteRelockActuals)
            File.Delete(actualsPath);

        await File.WriteAllTextAsync(Path.Combine(reportRoot, "golden-cohort-drift-latest.md"), markdown);

        if (canWriteRelockActuals)
        {
            string actualsJson = JsonSerializer.Serialize(
                rows.Select(static r => new { id = r.ItemId, committedManifestSha256 = r.ActualSha.ToLowerInvariant() }),
                CreateApiJsonOptions());
            await File.WriteAllTextAsync(actualsPath, actualsJson);
        }
    }
}
