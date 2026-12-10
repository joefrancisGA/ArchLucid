using ArchLucid.Contracts.Analysis;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.InfraEvidence.PilotIngress;

namespace ArchLucid.Application.InfraEvidence.PilotIngress;

public static class PilotIngressPathAnalysisCompletionEvaluator
{
    public static PathAnalysisCompletionStateV1 Evaluate(AnalysisCoverageSummary? coverage)
    {
        if (coverage is null)
            return PathAnalysisCompletionStateV1.Unverified;

        AnalysisStageCoverage? pathEngines = coverage.Stages
            .FirstOrDefault(stage => string.Equals(stage.Stage, "path_engines", StringComparison.Ordinal));

        bool pathEnginesComplete = pathEngines?.State == AnalysisCoverageStates.Complete
            && coverage.State == AnalysisCoverageStates.Complete;

        if (!pathEnginesComplete)
        {
            if (pathEngines?.State is AnalysisCoverageStates.Failed or AnalysisCoverageStates.Incomplete
                || coverage.State is AnalysisCoverageStates.Failed or AnalysisCoverageStates.Incomplete)
                return PathAnalysisCompletionStateV1.TrustedIncomplete;

            return PathAnalysisCompletionStateV1.Unverified;
        }

        if (coverage.Freshness == AnalysisCoverageStates.Stale)
            return PathAnalysisCompletionStateV1.TrustedIncomplete;

        return PathAnalysisCompletionStateV1.TrustedComplete;
    }

    public static bool IsFresh(AnalysisCoverageSummary? coverage) =>
        coverage is not null
        && coverage.Freshness is not AnalysisCoverageStates.Stale
        && coverage.Freshness is not AnalysisCoverageStates.Unknown;
}