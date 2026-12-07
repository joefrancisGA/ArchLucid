using ArchLucid.Application.Analysis;
using ArchLucid.Application.Diffs;

namespace ArchLucid.Application.Determinism;

/// <summary>
///     Checks the determinism of an architecture run by replaying it multiple times and comparing
///     agent results and manifest output across iterations. Returns a <see cref = "DeterminismCheckResult"/>
///     indicating whether the run produces consistent output.
/// </summary>
public sealed class DeterminismCheckService(
    IReplayRunService replayRunService,
    IAgentResultDiffService agentResultDiffService,
    IManifestDiffService manifestDiffService) : IDeterminismCheckService
{
    /// <inheritdoc/>
    public async Task<DeterminismCheckResult> RunAsync(DeterminismCheckRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.RunId);

        if (request.Iterations < 2)
            throw new ArgumentOutOfRangeException(nameof(request), "Iterations must be at least 2.");

        DeterminismCheckResult output = new() { SourceRunId = request.RunId, Iterations = request.Iterations, ExecutionMode = request.ExecutionMode };
        ReplayRunResult baseline = await replayRunService.ReplayAsync(request.RunId, request.ExecutionMode, request.CommitReplays,
            request.CommitReplays ? DeterminismVersionConstants.BaselineVersion : null, cancellationToken);
        output.BaselineReplayRunId = baseline.ReplayRunId;
        bool observedDrift = false;
        for (int i = 1; i <= request.Iterations; i++)
        {
            ReplayRunResult replay = await replayRunService.ReplayAsync(request.RunId, request.ExecutionMode, request.CommitReplays,
                request.CommitReplays ? DeterminismVersionConstants.IterationVersion(i) : null, cancellationToken);
            AgentResultDiffResult agentDiff = agentResultDiffService.Compare(baseline.ReplayRunId, baseline.Results, replay.ReplayRunId, replay.Results);
            bool hasAgentDrift = HasAgentDrift(agentDiff);
            observedDrift |= hasAgentDrift;
            DeterminismIterationResult iteration = new()
            {
                IterationNumber = i, ReplayRunId = replay.ReplayRunId, MatchesBaselineAgentResults = !hasAgentDrift
            };
            if (hasAgentDrift)
                iteration.AgentDriftWarnings.Add("Agent results differ from baseline replay.");
            if (baseline.Manifest is not null && replay.Manifest is not null)
            {
                ManifestDiffResult manifestDiff = manifestDiffService.Compare(baseline.Manifest, replay.Manifest);
                bool hasManifestDrift = ManifestDiffMateriality.HasMaterialChanges(manifestDiff);
                observedDrift |= hasManifestDrift;
                iteration.MatchesBaselineManifest = !hasManifestDrift;
                if (hasManifestDrift)
                    iteration.ManifestDriftWarnings.Add("Manifest differs from baseline replay.");
            }
            else if (baseline.Manifest is null && replay.Manifest is null)
            {
                iteration.MatchesBaselineManifest = false;
                iteration.ManifestDriftWarnings.Add(DeterminismExportHonestyCopy.NeitherReplayStoredManifestCopy);
            }
            else
            {
                // One run produced a manifest and the other did not — this is drift.
                observedDrift = true;
                iteration.MatchesBaselineManifest = false;
                iteration.ManifestDriftWarnings.Add("Manifest presence is asymmetric: one replay produced a manifest while the other did not.");
            }

            output.IterationResults.Add(iteration);
        }

        output.IsDeterministic = output.IterationResults.All(x => x is { MatchesBaselineAgentResults: true, MatchesBaselineManifest: true });
        if (!output.IsDeterministic)
            output.Warnings.Add(observedDrift
                ? "Determinism check detected replay drift."
                : "Determinism could not be established: neither the baseline replay nor its comparison replays stored a manifest.");
        return output;
    }

    /// <summary>
    ///     Returns <c>true</c> when any agent delta in <paramref name = "diff"/> contains at least one
    ///     added or removed claim, evidence ref, finding, required control, warning, or a confidence change.
    /// </summary>
    private static bool HasAgentDrift(AgentResultDiffResult diff)
    {
        return diff.AgentDeltas.Any(d => d.AddedClaims.Count > 0 || d.RemovedClaims.Count > 0 || d.AddedEvidenceRefs.Count > 0 ||
                                         d.RemovedEvidenceRefs.Count > 0 || d.AddedFindings.Count > 0 || d.RemovedFindings.Count > 0 ||
                                         d.AddedRequiredControls.Count > 0 || d.RemovedRequiredControls.Count > 0 || d.AddedWarnings.Count > 0 ||
                                         d.RemovedWarnings.Count > 0 || // ReSharper disable once CompareOfFloatsByEqualityOperator
                                         d.LeftConfidence != d.RightConfidence);
    }
}
