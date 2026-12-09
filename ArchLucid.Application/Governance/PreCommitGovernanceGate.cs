using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Governance;
using ArchLucid.Contracts.Persistence.TechnologyLedger;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Governance.PolicyPacks;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Models;
using ArchLucid.Decisioning.Validation;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Microsoft.Extensions.Options;

using Disposition = ArchLucid.Contracts.Findings.FindingDisposition;

namespace ArchLucid.Application.Governance;

/// <summary>
///     Blocks commit when an enabled assignment enforces a severity threshold and persisted findings meet that bar.
/// </summary>
public sealed class PreCommitGovernanceGate(
    IOptions<PreCommitGovernanceGateOptions> options,
    IScopeContextProvider scopeContextProvider,
    IRunRepository runRepository,
    IFindingsSnapshotRepository findingsSnapshotRepository,
    IPolicyPackAssignmentRepository policyPackAssignmentRepository,
    ISchemaValidationService schemaValidationService,
    IOptions<AuthorityCommitSchemaValidationOptions> authorityCommitSchemaValidationOptions,
    ITechnologyLedgerRepository technologyLedgerRepository,
    ITechnologyConsistencyFindingEngine technologyConsistencyFindingEngine,
    IOptions<TechnologyConsistencyFindingEngineOptions> technologyConsistencyFindingEngineOptions,
    IFindingEvidenceLinkageFindingEngine findingEvidenceLinkageFindingEngine,
    IOptions<FindingEvidenceLinkageFindingEngineOptions> findingEvidenceLinkageFindingEngineOptions,
    IFindingReviewTrailRepository findingReviewTrailRepository,
    ConditionalRiskAcceptanceFindingDispositionSuppressionResolver? conditionalSuppressionResolver = null)
    : IPreCommitGovernanceGate
{
    private readonly IOptions<AuthorityCommitSchemaValidationOptions> _authorityCommitSchemaValidationOptions =
        authorityCommitSchemaValidationOptions ?? throw new ArgumentNullException(nameof(authorityCommitSchemaValidationOptions));

    private readonly IFindingsSnapshotRepository _findingsSnapshotRepository =
        findingsSnapshotRepository ?? throw new ArgumentNullException(nameof(findingsSnapshotRepository));

    private readonly IOptions<PreCommitGovernanceGateOptions> _options = options ?? throw new ArgumentNullException(nameof(options));

    private readonly IPolicyPackAssignmentRepository _policyPackAssignmentRepository =
        policyPackAssignmentRepository ?? throw new ArgumentNullException(nameof(policyPackAssignmentRepository));

    private readonly IRunRepository _runRepository = runRepository ?? throw new ArgumentNullException(nameof(runRepository));

    private readonly ISchemaValidationService _schemaValidationService =
        schemaValidationService ?? throw new ArgumentNullException(nameof(schemaValidationService));

    private readonly IScopeContextProvider _scopeContextProvider = scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ITechnologyLedgerRepository _technologyLedgerRepository =
        technologyLedgerRepository ?? throw new ArgumentNullException(nameof(technologyLedgerRepository));

    private readonly ITechnologyConsistencyFindingEngine _technologyConsistencyFindingEngine =
        technologyConsistencyFindingEngine ?? throw new ArgumentNullException(nameof(technologyConsistencyFindingEngine));

    private readonly IOptions<TechnologyConsistencyFindingEngineOptions> _technologyConsistencyFindingEngineOptions =
        technologyConsistencyFindingEngineOptions ?? throw new ArgumentNullException(nameof(technologyConsistencyFindingEngineOptions));

    private readonly IFindingEvidenceLinkageFindingEngine _findingEvidenceLinkageFindingEngine =
        findingEvidenceLinkageFindingEngine ?? throw new ArgumentNullException(nameof(findingEvidenceLinkageFindingEngine));

    private readonly IOptions<FindingEvidenceLinkageFindingEngineOptions> _findingEvidenceLinkageFindingEngineOptions =
        findingEvidenceLinkageFindingEngineOptions ?? throw new ArgumentNullException(nameof(findingEvidenceLinkageFindingEngineOptions));

    private readonly IFindingReviewTrailRepository _findingReviewTrailRepository =
        findingReviewTrailRepository ?? throw new ArgumentNullException(nameof(findingReviewTrailRepository));

    private readonly ConditionalRiskAcceptanceFindingDispositionSuppressionResolver? _conditionalSuppressionResolver =
        conditionalSuppressionResolver;

    /// <inheritdoc/>
    public Task<PreCommitGateResult> EvaluateAsync(string runId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(runId);
        return SimulateSyntheticFindingsInternalAsync(runId, null, 0, null, null, requireScopedRun: false, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<PreCommitGateResult> EvaluateAsync(string runId, string goldenManifestWireJson, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(runId);
        ArgumentException.ThrowIfNullOrWhiteSpace(goldenManifestWireJson);
        return SimulateSyntheticFindingsInternalAsync(runId, null, 0, goldenManifestWireJson, null, requireScopedRun: false, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<PreCommitGateResult> EvaluateAsync(
        string runId,
        string goldenManifestWireJson,
        PreCommitGovernancePreloadedData? preloadedData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(runId);
        ArgumentException.ThrowIfNullOrWhiteSpace(goldenManifestWireJson);
        return SimulateSyntheticFindingsInternalAsync(runId, null, 0, goldenManifestWireJson, preloadedData, requireScopedRun: false, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<PreCommitGateResult> SimulateSyntheticFindingsAsync(string runId, FindingSeverity syntheticSeverity, int syntheticCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(runId);
        return syntheticCount < 0
            ? throw new ArgumentOutOfRangeException(nameof(syntheticCount), syntheticCount, "Count must be non-negative.")
            : SimulateSyntheticFindingsInternalAsync(runId, syntheticSeverity, syntheticCount, null, null, requireScopedRun: true, cancellationToken);
    }

    /// <summary>Reject invalid global threshold configuration before evaluating assignments.</summary>
    public static PreCommitGateResult? ValidateGlobalThresholdConfiguration(string? threshold)
    {
        if (!PreCommitGateThresholdParser.IsInvalidConfiguredThreshold(threshold))
            return null;

        return new PreCommitGateResult
        {
            Blocked = true,
            Reason = "Commit blocked: global pre-commit governance threshold is invalid."
        };
    }

    private async Task<PreCommitGateResult> SimulateSyntheticFindingsInternalAsync(
        string runId,
        FindingSeverity? syntheticSeverity,
        int syntheticCount,
        string? goldenManifestWireJson,
        PreCommitGovernancePreloadedData? preloadedData,
        bool requireScopedRun,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        if (goldenManifestWireJson is not null && _authorityCommitSchemaValidationOptions.Value.ValidateGoldenManifestSchema)
        {
            SchemaValidationResult manifestSchemaResult = _schemaValidationService.ValidateGoldenManifestJson(goldenManifestWireJson);

            if (!manifestSchemaResult.IsValid)
                throw new GoldenManifestSchemaValidationException(manifestSchemaResult);
        }

        PreCommitGateResult? preflight = ValidateRunIdForGovernance(runId, _options.Value.PreCommitGateEnabled);
        if (preflight is not null)
            return preflight;

        if (_options.Value.PreCommitGateEnabled)
        {
            PreCommitGateResult? configurationFailure = ValidateGlobalThresholdConfiguration(_options.Value.PreCommitGateThreshold);
            if (configurationFailure is not null)
                return configurationFailure;
        }

        Guid runKey = Guid.Parse(runId);
        ScopeContext scope = _scopeContextProvider.GetCurrentScope();

        bool needsRunHeader = preloadedData?.ScopePolicyPackAssignments is null
            || preloadedData.FindingsSnapshotFindings is null
            || requireScopedRun;

        RunRecord? runHeader = needsRunHeader
            ? await _runRepository.GetByIdAsync(scope, runKey, cancellationToken).ConfigureAwait(false)
            : null;

        IReadOnlyList<PolicyPackAssignment> assignments = preloadedData?.ScopePolicyPackAssignments
            ?? (runHeader is not null
                ? await RunHeaderPinnedPolicyPackAssignmentFactory
                    .ResolveCommitTimeAssignmentsWithEnforcementAsync(
                        runHeader,
                        scope,
                        _policyPackAssignmentRepository,
                        cancellationToken)
                    .ConfigureAwait(false)
                : []);

        PolicyPackAssignment[] enforcingAssignments = assignments
            .Where(static a => a.IsEnabled && (a.BlockCommitOnCritical || a.BlockCommitMinimumSeverity.HasValue))
            .OrderByDescending(static a => a.AssignedUtc)
            .ToArray();

        List<Finding> findings;

        if (preloadedData?.FindingsSnapshotFindings is { } preloadedFindings)
        {
            findings = preloadedFindings.Count > 0 ? preloadedFindings.ToList() : [];
        }
        else
        {
            if (runHeader is null)
                return requireScopedRun
                    ? throw new RunNotFoundException(runId)
                    : PreCommitGateResult.Allowed();

            if (runHeader.FindingsSnapshotId.HasValue)
            {
                FindingsSnapshot? snapshot = await _findingsSnapshotRepository.GetByIdAsync(scope, runHeader.FindingsSnapshotId.Value, cancellationToken);
                findings = snapshot?.Findings is { Count: > 0 } ? snapshot.Findings.ToList() : [];
            }
            else
            {
                findings = [];
            }
        }

        if (syntheticSeverity is { } sev && syntheticCount > 0)
        {
            for (int i = 0; i < syntheticCount; i++)
                findings.Add(CreateSyntheticFinding(runId, i, sev));
        }

        await PreCommitSupplementalFindingsAppender.AppendAsync(
            runId,
            scope,
            findings,
            _technologyLedgerRepository,
            _technologyConsistencyFindingEngine,
            _technologyConsistencyFindingEngineOptions.Value,
            _findingEvidenceLinkageFindingEngine,
            _findingEvidenceLinkageFindingEngineOptions.Value,
            cancellationToken).ConfigureAwait(false);

        IReadOnlyDictionary<string, Disposition> latestDispositions =
            await PreFinalizeLatestDispositionLoader.LoadAsync(
                _findingReviewTrailRepository,
                scope,
                findings,
                cancellationToken).ConfigureAwait(false);

        HashSet<string> conditionalSuppressedFindingIds = [];

        if (_conditionalSuppressionResolver is not null)
        {
            conditionalSuppressedFindingIds = await _conditionalSuppressionResolver.ResolveSuppressedFindingIdsAsync(
                scope.ToProjectScopeKey(),
                findings.Select(finding => finding.FindingId),
                cancellationToken).ConfigureAwait(false);
        }

        if (enforcingAssignments.Length > 0)
            return PreCommitGateEvaluator.EvaluateAllAssignments(
                findings,
                enforcingAssignments,
                _options.Value,
                latestDispositions,
                conditionalSuppressedFindingIds);

        FindingSeverity? globalThreshold = PreCommitGateThresholdParser.TryParseMinimumSeverity(_options.Value.PreCommitGateThreshold);

        if (globalThreshold is null)
            return PreCommitGateResult.Allowed();

        return PreCommitGateEvaluator.Evaluate(
            findings,
            blockCommitOnCritical: false,
            blockCommitMinimumSeverity: (int)globalThreshold.Value,
            policyPackIdLabel: "global-pre-commit-threshold",
            _options.Value.WarnOnlySeverities,
            latestDispositions,
            conditionalSuppressedFindingIds);
    }

    /// <summary>
    ///     Returns a terminal result for disabled governance or an invalid run identifier.
    ///     A valid run identifier with governance enabled must continue through the gate.
    /// </summary>
    public static PreCommitGateResult? ValidateRunIdForGovernance(string runId, bool governanceEnabled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        if (!governanceEnabled)
            return PreCommitGateResult.Allowed();

        if (!Guid.TryParse(runId, out Guid runKey) || runKey == Guid.Empty)
            return new PreCommitGateResult
            {
                Blocked = true,
                Reason = "Commit blocked: run id is invalid for pre-commit governance evaluation."
            };

        return null;
    }

    private static Finding CreateSyntheticFinding(string runId, int index, FindingSeverity severity)
    {
        return new Finding
        {
            FindingId = $"synthetic-precommit-{index}-{Guid.NewGuid():N}",
            FindingType = "SyntheticPreCommitSimulation",
            Category = "GovernanceSimulation",
            EngineType = "Synthetic",
            Severity = severity,
            Title = "Synthetic finding (pre-commit simulation)",
            Rationale = $"Ephemeral-only; not persisted. Run {runId}.",
            RunIdRef = runId
        };
    }
}
