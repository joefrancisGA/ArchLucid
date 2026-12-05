namespace ArchLucid.Application.InfraEvidence.EvidenceContradictions;

internal static class EvidenceContradictionEngineeringCasePaths
{
    internal static string Impacts(Guid caseId) =>
        FormattableString.Invariant($"/v1/internal/engineering/coverage-gaps/{caseId:D}/impacts");
}