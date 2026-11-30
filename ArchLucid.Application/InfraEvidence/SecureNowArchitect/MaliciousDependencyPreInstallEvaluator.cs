namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class MaliciousDependencyPreInstallEvaluator
{
    internal static MaliciousDependencyPreInstallGateResult Evaluate(
        AuthorizedDependencyAssessmentResult assessment,
        string mode,
        DateTimeOffset now,
        IReadOnlyList<MaliciousDependencyInstallPolicyException>? exceptions)
    {
        ArgumentNullException.ThrowIfNull(assessment);
        string normalizedMode = string.IsNullOrWhiteSpace(mode) ? MaliciousDependencyInstallPolicyMode.Audit : mode.Trim();

        if (normalizedMode is not MaliciousDependencyInstallPolicyMode.Audit and not MaliciousDependencyInstallPolicyMode.Block)
            normalizedMode = MaliciousDependencyInstallPolicyMode.Audit;

        if (!assessment.AllInventoriesParsedCompletely)
        {
            return new(normalizedMode, true, []);
        }

        HashSet<string> allowedExceptions = BuildExceptionSet(exceptions, now);
        List<MaliciousDependencyPreInstallDecision> decisions = [];

        foreach (MaliciousDependencyActionableFinding finding in assessment.ActionableFindings)
        {
            string version = finding.Version ?? string.Empty;
            string key = ExceptionKey(finding.Ecosystem, finding.Package, version);
            string advisoryId = finding.AdvisoryIds.FirstOrDefault() ?? "unknown";
            bool excepted = allowedExceptions.Contains(key);

            if (excepted)
            {
                decisions.Add(new(finding.Ecosystem, finding.Package, version, "Allow", advisoryId,
                    "Reviewed exception active."));
                continue;
            }

            if (normalizedMode == MaliciousDependencyInstallPolicyMode.Block)
            {
                decisions.Add(new(finding.Ecosystem, finding.Package, version, "Block", advisoryId,
                    "Verified malicious version blocked before install."));
                continue;
            }

            decisions.Add(new(finding.Ecosystem, finding.Package, version, "Audit", advisoryId,
                "Verified malicious version recorded without blocking."));
        }

        return new(normalizedMode, false, decisions);
    }

    private static HashSet<string> BuildExceptionSet(
        IReadOnlyList<MaliciousDependencyInstallPolicyException>? exceptions,
        DateTimeOffset now)
    {
        HashSet<string> set = new(StringComparer.OrdinalIgnoreCase);
        if (exceptions is null)
            return set;

        foreach (MaliciousDependencyInstallPolicyException row in exceptions)
        {
            if (row is null || row.ValidUntilUtc <= now || string.IsNullOrWhiteSpace(row.ReviewedBy))
                continue;

            set.Add(ExceptionKey(row.Ecosystem, row.Package, row.Version));
        }

        return set;
    }

    private static string ExceptionKey(string ecosystem, string package, string version) =>
        $"{ecosystem}|{package}|{version}";
}
