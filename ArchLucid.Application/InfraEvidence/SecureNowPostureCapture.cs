using ArchLucid.Application.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Projects verified SecureNow evidence, without writing to the source or endorsing reachability.</summary>
public sealed class SecureNowPostureCapture(SecureNowDependencyInputs inputs, ISecureNowAnalysisRecoveryJobs jobs,
    IAzureInventorySnapshotRepository snapshots, SecureNowResourceCoverageArtifact coverage,
    IPostureObservationLedger ledger, IScopeContextProvider scopeProvider, TimeProvider clock,
    ILogger<SecureNowPostureCapture> logger)
{
    internal async Task CapturePublishedAsync(Guid snapshotId, CancellationToken ct)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            if (await CaptureAsync(snapshotId, budget.Token) == PostureLedger.WriteResult.Conflict)
                logger.LogWarning("Conflicting SecureNow posture replay for snapshot {SnapshotId}.", snapshotId);
        }
        catch (Exception error) when (error is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning("SecureNow posture observation was not recorded for snapshot {SnapshotId}. Error={ErrorType}.",
                snapshotId, error.GetType().Name);
        }
    }

    public async Task<PostureLedger.WriteResult> CaptureAsync(Guid snapshotId, CancellationToken ct)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        ProjectScopeKey project = ProjectScopeKey.From(scope);
        ProjectSnapshotScopeKey key = ProjectSnapshotScopeKey.Create(project, snapshotId);
        var job = await jobs.TryGetAsync(project, snapshotId, ct);
        if (job is not { Outcome: "succeeded" } || job.SnapshotId != snapshotId ||
            !project.Matches(job.TenantId, job.WorkspaceId, job.ProjectId))
            return PostureLedger.WriteResult.SourceUnavailable;

        var witness = await inputs.ReadHistoricalPathWitnessAsync(scope, snapshotId, ct);
        if (witness is not { } verified || verified.RecoveryVersion != job.InputVersion ||
            !Guid.TryParseExact(verified.Capture.SubscriptionId, "D", out Guid subscription) || subscription == Guid.Empty ||
            !PostureLedger.IsSha256(verified.Receipt.SettingsSha256) ||
            !PostureLedger.IsSha256(verified.Receipt.AlgorithmSetVersion) ||
            verified.Capture.CapturedUtc is not { } captured || captured > clock.GetUtcNow().UtcDateTime ||
            verified.Rows.Length > PostureLedger.MaxSupports)
            return PostureLedger.WriteResult.SourceUnavailable;

        var inventory = await snapshots.TryGetCanonicalSnapshotDetailAsync(scope, snapshotId, ct);
        if (inventory is null || inventory.Header.SnapshotId != snapshotId ||
            !project.Matches(inventory.Header.TenantId, inventory.Header.WorkspaceId, inventory.Header.ProjectId) ||
            inventory.Header.CapturedUtc != captured ||
            SecureNowDependencyInputs.Evidence(inventory.Header) != verified.Receipt.Evidence ||
            inventory.Resources.Count != verified.Capture.ResourceCount ||
            inventory.Resources.Any(resource => resource.TenantId != key.TenantId || resource.SnapshotId != key.SnapshotId))
            return PostureLedger.WriteResult.SourceUnavailable;

        // Bind read-time coverage to the archived receipt, rather than the current policy or current time.
        // An unavailable dependency is not a sealed incomplete observation: don't claim the immutable key for it.
        var coverageDetail = await coverage.TryReadAsync(key, verified.Receipt.ResourceAnalysisCoverageDigest, ct);
        if (coverageDetail is null)
            return PostureLedger.WriteResult.SourceUnavailable;

        bool complete = verified.Receipt.ResourceAnalysisCoverageIncomplete is false &&
            coverageDetail is { State: AnalysisCoverageStates.Complete or AnalysisCoverageStates.NotApplicable };
        var (exposures, resolved) = ProjectPaths(key, verified.Rows, inventory.Resources);

        string settingsSha256 = verified.Receipt.SettingsSha256!;
        string algorithmSetVersion = verified.Receipt.AlgorithmSetVersion!;
        string coverageModule = CoverageModuleBuildLabel(verified.Receipt.ResourceAnalysisCoverageModuleBuildId);
        var comparison = new PostureProjectionComponents(
            ScoreModelId: "securenow.intended-exposure-count",
            ComparisonPolicyId: $"settings:{settingsSha256}",
            ExposureIdentityId: "path-terminal-asset-v1",
            CriticalityMethodId: "unavailable",
            CoverageSemanticsId: $"coverage:{coverageModule}");
        var binding = new PostureCaptureBinding(
            algorithmSetVersion,
            settingsSha256,
            verified.Receipt.Configuration ?? string.Empty,
            verified.Capture.CaptureMethod.ToString(),
            verified.Capture.CaptureVersion ?? string.Empty,
            verified.Capture.CollectorVersion ?? string.Empty,
            coverageModule);
        string projection = PostureObservationProjection.Digest(comparison, binding, PostureLedger.FormatCurrent);
        return await ledger.AppendAsync(project, new(snapshotId, subscription, DateTime.SpecifyKind(captured, DateTimeKind.Utc),
            projection, AnalysisDependencyFingerprint.Digest(verified.Receipt), complete && resolved, exposures,
            PostureLedger.FormatCurrent, comparison, binding), ct);
    }

    internal static (PostureLedger.Exposure[] Exposures, bool Complete) ProjectPaths(ProjectSnapshotScopeKey key,
        IReadOnlyList<SecurityEvidencePathWithHops> rows, IReadOnlyList<AzureInventoryResourceRecord> resources)
    {
        var assets = resources.Where(row => row.TenantId == key.TenantId && row.SnapshotId == key.SnapshotId)
            .GroupBy(row => row.AzureResourceId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count() == 1 ? group.Single().CloudResourceId : null,
                StringComparer.OrdinalIgnoreCase);
        bool complete = true;
        List<PostureLedger.Exposure> result = [];
        foreach (var row in rows.Where(row => row.Path.PathKind == PathKind.IntendedReachability))
        {
            var terminal = row.Hops.MaxBy(hop => hop.HopOrdinal);
            if (!key.Project.Matches(row.Path.TenantId, row.Path.WorkspaceId, row.Path.ProjectId) ||
                row.Path.SnapshotId != key.SnapshotId || row.Path.PathId == Guid.Empty ||
                terminal is null || row.Hops.Any(hop => hop.PathId != row.Path.PathId || hop.TenantId != key.TenantId ||
                    hop.HopConfidenceBand == PathConfidenceBand.InsufficientEvidence) ||
                row.Path.PathConfidenceBand == PathConfidenceBand.InsufficientEvidence ||
                !assets.TryGetValue(terminal.ToNodeId, out Guid? asset) || asset is null || asset == Guid.Empty)
            {
                complete = false;
                continue;
            }

            result.Add(new(asset.Value, [row.Path.PathId], PostureLedger.IntendedExposureScenarioId));
        }

        return (result.ToArray(), complete);
    }

    private static string CoverageModuleBuildLabel(Guid? moduleBuildId) =>
        moduleBuildId is { } value && value != Guid.Empty ? value.ToString("D") : "unknown";
}
