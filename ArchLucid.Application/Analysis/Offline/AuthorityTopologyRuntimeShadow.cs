using ArchLucid.Application.Findings;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Governance.PolicyPacks;
using ArchLucid.Core.Http;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Analysis;

/// <summary>Observes one configured durable Authority run. Does not return a checkpoint or publication decision.</summary>
public sealed class AuthorityTopologyRuntimeShadow
{
    internal const string RunIdKey = "AnalysisExecution:AuthorityTopologyShadowRunId";
    internal static TimeSpan RequiredRemaining => TimeSpan.FromSeconds(6);
    private static readonly Action<ILogger, string, Guid, string, string, double, Exception?> Report = LoggerMessage.Define<string, Guid, string, string, double>(
        LogLevel.Information, new EventId(8401, "AuthorityTopologyShadow"),
        "Authority topology shadow. Projection={Projection} EngineBuild={EngineBuild} Outcome={Outcome} Reason={Reason} ElapsedMs={ElapsedMs}");
    private readonly IConfiguration _configuration;
    private readonly IEffectiveGovernanceLoader _governance;
    private readonly IOptions<RoiCostEvidenceFreshnessOptions> _freshness;
    private readonly TimeProvider _clock;
    private readonly ILogger<AuthorityTopologyRuntimeShadow> _logger;
    private readonly AuthorityTopologyShadowAdapter _adapter;

    public AuthorityTopologyRuntimeShadow(IConfiguration configuration, IEffectiveGovernanceLoader governance,
        IOptions<RoiCostEvidenceFreshnessOptions> freshness, TimeProvider clock, ILogger<AuthorityTopologyRuntimeShadow> logger,
        IScopeContextProvider scopeProvider, IRunRepository runs, IGraphSnapshotRepository graphs, IAnalysisRecoveryRepository checkpoints)
        : this(configuration, governance, freshness, clock, logger, new(scopeProvider, runs, graphs, checkpoints, clock))
    {
    }

    internal AuthorityTopologyRuntimeShadow(IConfiguration configuration, IEffectiveGovernanceLoader governance,
        IOptions<RoiCostEvidenceFreshnessOptions> freshness, TimeProvider clock, ILogger<AuthorityTopologyRuntimeShadow> logger,
        AuthorityTopologyShadowAdapter adapter)
    {
        _configuration = configuration;
        _governance = governance;
        _freshness = freshness;
        _clock = clock;
        _logger = logger;
        _adapter = adapter;
    }

    internal bool IsSelected(Guid runId) => runId != Guid.Empty
        && Guid.TryParseExact(_configuration[RunIdKey], "D", out Guid configured) && configured == runId;

    internal async Task ObserveAsync(AuthorityPipelineContext context, FindingAnalysisContext input,
        Func<IDisposable> beginGovernanceScope, CancellationToken ct)
    {
        if (ct.IsCancellationRequested || !IsSelected(context.Run.RunId))
            return;

        long started = _clock.GetTimestamp();
        using OutboundOperationDeadline deadline = new(_clock, TimeSpan.FromSeconds(1), ct);
        AuthorityTopologyComparison result;
        try
        {
            ProjectScopeKey scope = ProjectScopeKey.From(context.Scope);
            result = await CompareAsync(context, input, scope, beginGovernanceScope, deadline.Token);
            if (deadline.IsExpired)
                result = Inconclusive("shadow_budget_exhausted");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (OperationCanceledException)
        {
            result = Inconclusive(deadline.IsExpired ? "shadow_budget_exhausted" : "shadow_read_cancelled");
        }
        catch (Exception)
        {
            // No payload or exception message in this diagnostic. The authoritative path never consumes the result.
            result = Inconclusive("shadow_unavailable");
        }

        if (ct.IsCancellationRequested)
            return;

        try
        {
            Report(_logger, AuthorityTopologyOfflineComparison.ProjectionVersion, AuthorityTopologyOfflineComparison.EngineBuild,
                result.Outcome.ToString(), result.Reason, _clock.GetElapsedTime(started).TotalMilliseconds, null);
        }
        catch (Exception)
        {
            // An optional diagnostic sink cannot block the authoritative run.
        }
    }

    private async Task<AuthorityTopologyComparison> CompareAsync(AuthorityPipelineContext context, FindingAnalysisContext input,
        ProjectScopeKey scope, Func<IDisposable> beginGovernanceScope, CancellationToken ct)
    {
        var run = context.Run;
        var snapshot = context.FindingsSnapshot;
        var graph = context.GraphSnapshot;
        DateTime now = _clock.GetUtcNow().UtcDateTime;
        int staleAfterDays = _freshness.Value.StaleAfterDays;
        // This slice only accepts the recorded Azure coverage for the exact pinned package, not absence of warnings as proof.
        if (!context.UsesDurableRecovery || !_adapter.IsActive(scope)
            || input.RunId != run.RunId || input.ContextSnapshotId != run.ContextSnapshotId
            || snapshot is null || graph is null || graph.RunId != run.RunId || graph.ContextSnapshotId != input.ContextSnapshotId
            || graph.GraphSnapshotId != run.GraphSnapshotId || snapshot.GraphSnapshotId != graph.GraphSnapshotId
            || snapshot.RunId != run.RunId || snapshot.ContextSnapshotId != input.ContextSnapshotId
            || !snapshot.HasRecordedGenerationStatus || snapshot.GenerationStatus != FindingsSnapshotGenerationStatus.Complete
            || snapshot.CoverageOutputUnavailable || snapshot.EngineFailures.Count != 0 || snapshot.ResourceAnalysisCoverageIncomplete
            || AuthorityAnalysisCoverage.HasUnresolvedEvidenceConflict(snapshot)
            || !input.HasCreateTimeEvidencePinCommitment || input.EvidencePins.Count != 1
            || input.EvidencePin is not { PackageId: Guid pinId, CollectionUtc: DateTime collected, Provider: RunEvidencePackagePinService.AzureProvider }
            || pinId == Guid.Empty || collected == default || collected > now ||
            EffectfulFindingEngineCollectionFreshness.ShouldSuppressInventoryFindingsForAzure(input, now, staleAfterDays)
            || snapshot.ResourceCoverage is not { Schema: ResourceAnalysisCoverageProjection.Schema, State: AnalysisCoverageStates.Complete } coverage
            || coverage.EvidenceArtifactId != pinId
            || run.PinnedPolicyPackIdsHashSha256 is not { Length: 32 } policyPin
            || run.PinnedEvidencePackagePinsHashSha256 is not { Length: 32 } evidencePin
            || AuthorityTopologyGraphProjection.Capture(graph) is not { } active)
            return Inconclusive("runtime_prerequisites_unverified");

        using IDisposable governanceScope = beginGovernanceScope();
        var policy = PolicyPackExpectationFacetParser.Parse(await _governance.LoadEffectiveContentAsync(
            scope.TenantId, scope.WorkspaceId, scope.ProjectId, ct));
        var preparation = new AuthorityTopologyShadowPreparation(scope, input, policy,
            Convert.ToHexString(policyPin), Convert.ToHexString(evidencePin),
            AnalysisDependencyFingerprint.Digest(new { coverage.Schema, coverage.State, coverage.EvidenceArtifactId, coverage.Counts }),
            AnalysisDependencyFingerprint.Digest(new { staleAfterDays, AuthorityTopologyOfflineComparison.EngineBuild }),
            AuthorityTopologyCoverage.VerifiedComplete);
        return await _adapter.ObserveRuntimePredecessorAsync(scope, run.RunId, preparation, active.OrderedDigest, ct);
    }

    private static AuthorityTopologyComparison Inconclusive(string reason) =>
        new(AuthorityTopologyComparisonOutcome.Inconclusive, reason);
}
