namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class MaliciousDependencyFindingPresenter
{
    public static IReadOnlyList<string> Summarize(MaliciousDependencyActionableFinding finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        if (finding.State != DependencyMatchState.Affected)
            return [];

        string version = string.IsNullOrWhiteSpace(finding.Version) ? "unknown-version" : finding.Version.Trim();
        string advisoryList = finding.AdvisoryIds.Count == 0
            ? "unmapped-advisory"
            : string.Join(",", finding.AdvisoryIds);
        string line = string.Join(';',
            finding.Ecosystem.Trim().ToLowerInvariant(),
            finding.Package.Trim().ToLowerInvariant(),
            version,
            finding.EvidenceKind.ToString().ToLowerInvariant(),
            advisoryList,
            finding.EvidenceId.Trim(),
            finding.ObservedAt.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
        return [line];
    }
}
