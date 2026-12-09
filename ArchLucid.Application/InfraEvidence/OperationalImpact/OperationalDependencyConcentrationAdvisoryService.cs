using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

/// <summary>FND-148 advisory wrapper over internal concentration evaluator.</summary>
public static class OperationalDependencyConcentrationAdvisoryService
{
    public static OperationalDependencyConcentrationPreviewResponse? TryPreview(
        ProjectScopeKey scope,
        Guid snapshotId,
        OperationalDependencyConcentrationPreviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(request);

        if (snapshotId == Guid.Empty || request.Nodes.Count is < 1 or > 128 || request.Contingencies.Count is < 1 or > 24)
        {
            return null;
        }

        List<OperationalDependencyNode> nodes = request.Nodes
            .Select(row => new OperationalDependencyNode(
                row.Id,
                OperationalAvailability.Available,
                row.Critical,
                row.Requires.Select(group => (IReadOnlyList<string>)group.ToArray()).ToArray()))
            .ToList();

        OperationalScenario baseline = new(nodes, [], request.TopologyComplete);
        ProjectSnapshotScopeKey snapshotScope = ProjectSnapshotScopeKey.Create(scope, snapshotId);

        List<OperationalDependencyContingency> contingencies = request.Contingencies
            .Select(row => new OperationalDependencyContingency(row.UnavailableDependencyIds))
            .ToList();

        OperationalConcentrationReview? review = OperationalDependencyConcentration.Assess(
            snapshotScope,
            snapshotScope,
            baseline,
            contingencies);

        if (review is null)
        {
            return null;
        }

        return new OperationalDependencyConcentrationPreviewResponse
        {
            CompleteTopology = review.CompleteTopology,
            Cases = review.Cases
                .Select(row => new OperationalDependencyConcentrationPreviewCase
                {
                    UnavailableDependencyIds = row.UnavailableDependencies.ToList(),
                    DefiniteNewCriticalOutages = row.DefiniteNewCriticalOutages.ToList(),
                    PossibleNewCriticalOutages = row.PossibleNewCriticalOutages.ToList(),
                })
                .ToList(),
            AuthorizesExecution = false,
        };
    }

    public static OperationalDependencyConcentrationGraphPreviewResponse? TryPreviewFromRecordedGraph(
        ProjectScopeKey scope,
        Guid snapshotId,
        OperationalDependencyGraph graph,
        int maxContingencies = OperationalDependencyConcentrationGraphScenarioBuilder.DefaultMaxContingencies,
        bool includeAutoN2Contingencies = false,
        IReadOnlyList<IReadOnlyList<string>>? explicitN2Pairs = null)
    {
        OperationalDependencyConcentrationGraphScenarioBuilder.BuildResult? built =
            OperationalDependencyConcentrationGraphScenarioBuilder.TryBuild(
                graph,
                maxContingencies,
                explicitN2Pairs,
                includeAutoN2Contingencies);

        if (built is null)
        {
            return null;
        }

        OperationalDependencyConcentrationPreviewResponse? preview = built.Request is null
            ? null
            : TryPreview(scope, snapshotId, built.Request);

        if (built.Request is not null && preview is null)
        {
            return null;
        }

        return new OperationalDependencyConcentrationGraphPreviewResponse
        {
            CompletenessGaps = built.CompletenessGaps.ToList(),
            Preview = preview,
            AuthorizesExecution = false,
        };
    }
}