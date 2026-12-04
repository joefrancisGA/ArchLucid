using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;

namespace ArchLucid.Application.Findings;

/// <summary>
///     Applies authoritative trust labels to <see cref="FindingInspectResponse" /> read models.
/// </summary>
public static class FindingInspectTrustLabelEnricher
{
    public static FindingInspectResponse Enrich(FindingInspectResponse response, IFindingTrustLabelMapper mapper)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(mapper);

        static List<string> BuildEvidenceRefs(FindingInspectResponse inspectResponse)
        {
            if (inspectResponse.Evidence.Count == 0)
            {
                return [];
            }

            string? excerpt = inspectResponse.Evidence
                .Select(item => item.Excerpt)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

            return string.IsNullOrWhiteSpace(excerpt) ? [] : [excerpt];
        }

        ArchitectureFinding finding = new()
        {
            PolicyRuleId = response.DecisionRuleId,
            EvidenceRefs = BuildEvidenceRefs(response),
            ConfidenceLevel = response.ConfidenceLevel,
            EvaluationConfidenceScore = response.EvaluationConfidenceScore,
        };

        AgentTrustContext context = FindingInspectTrustContextResolver.Resolve(response);
        FindingTrustSummary summary = mapper.Map(finding, context);

        string? runModeLabel = response.RunStructuralExecutionMode is StructuralExecutionMode mode
            ? StructuralExecutionModeLabels.ToDisplayLabel(mode)
            : null;

        string? runModeDetail = response.RunStructuralExecutionMode is StructuralExecutionMode detailMode
            ? StructuralExecutionModeLabels.ToOperatorDetail(detailMode)
            : null;

        if (runModeLabel is not null
            && response.RunStructuralExecutionMode is StructuralExecutionMode persistedMode
            && !StructuralExecutionModeHonesty.DisplayLabelMatchesPersistedMode(persistedMode, runModeLabel))
        {
            throw new InvalidOperationException(
                "Run execution mode label would promote a non-Real mode to Real (TB-971).");
        }

        return response.CopyWithTrustPresentation(
            response.TemporalConclusionHold is null ? summary.Label.ToString() : null,
            response.TemporalConclusionHold is null ? summary.ShortReason : "Evidence timing does not support a conclusive decision.",
            runModeLabel,
            runModeDetail);
    }
}
