using ArchLucid.Application.InfraEvidence.RemediationPrioritization;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

internal static class RankingScoring
{
    private static readonly Dictionary<string, RemediationAutomationLevel> Automation = Enum.GetValues<RemediationAutomationLevel>()
        .ToDictionary(value => value.ToString(), StringComparer.OrdinalIgnoreCase);

    public static CutoffComparison.Row Score(Finding finding, Dictionary<RemediationRiskFactor, decimal> weights,
        Dictionary<RemediationRiskFactor, decimal>? candidateWeights)
    {
        var record = new OperationalSecurityFindingRecord
        {
            Severity = finding.Severity, Exposure = finding.Exposure, Exploitability = finding.Exploitability,
            BusinessCriticality = finding.BusinessCriticality, BlastRadius = finding.BlastRadius,
        };
        var metadata = (finding.Metadata ?? []).Select(item => new OperationalSecurityFindingMetadataRecord
        {
            MetadataKey = item.Key, MetadataValue = item.Value,
        }).ToArray();
        RemediationAutomationLevel? automation = string.IsNullOrWhiteSpace(finding.Automation) ? null
            : Automation.TryGetValue(finding.Automation.Trim(), out var value) ? value : (RemediationAutomationLevel)(-1);
        decimal LegacyScore(Dictionary<RemediationRiskFactor, decimal> profileWeights) =>
            RemediationRiskScoreEvaluator.Evaluate(record, metadata, finding.HasActiveException,
                finding.LegacyCompensatingControlsPresent ? "present" : null, automation, finding.RollbackDefined == true, profileWeights).TotalScore;
        var advisory = RemediationRiskScoreEvaluator.EvaluateAdvisory(record, metadata,
            finding.VerifiedCompensatingControls, automation, finding.RollbackDefined, weights);
        return new(finding, LegacyScore(weights), advisory, candidateWeights is null ? null : LegacyScore(candidateWeights));
    }
}

internal static class RankingTiers
{
    public static string[][] Group(IEnumerable<CutoffComparison.Row> rows, Func<CutoffComparison.Row, decimal?> score) =>
        rows.Select(row => (row.Finding.Id, Score: score(row))).Where(row => row.Score.HasValue)
            .GroupBy(row => row.Score).OrderByDescending(group => group.Key)
            .Select(group => group.Select(row => row.Id).Order(StringComparer.Ordinal).ToArray()).ToArray();
}