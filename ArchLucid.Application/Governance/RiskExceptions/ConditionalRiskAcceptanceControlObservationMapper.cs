using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Governance;

internal static class ConditionalRiskAcceptanceControlObservationMapper
{
    internal static IReadOnlyList<bool> FromEvaluation(AuditControlEvaluationRecord? evaluation)
    {
        if (evaluation is null)
            return [];

        return evaluation.Outcome switch
        {
            AuditEvaluationOutcome.TechnicallySupported => [true],
            AuditEvaluationOutcome.TechnicallyNotSupported => [false],
            _ => [],
        };
    }
}