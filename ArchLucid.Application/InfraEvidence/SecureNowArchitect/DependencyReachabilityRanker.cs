namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class DependencyReachabilityRanker
{
    private static readonly Dictionary<string, string> CapabilityToResource = new(StringComparer.Ordinal)
    {
        ["storage.read"] = "azure:storage:blob",
        ["storage.write"] = "azure:storage:blob",
        ["keyvault.secrets.get"] = "azure:keyvault:secret",
        ["graph.read"] = "azure:entra:directory",
        ["compute.deploy"] = "azure:compute:workload",
        ["site-recovery.replicate"] = "azure:site-recovery:protected-item",
    };

    internal static (string EvidenceClass, IReadOnlyList<string> Resources, IReadOnlyList<string> Containment)
        Rank(DependencyIdentityExposure exposure)
    {
        ArgumentNullException.ThrowIfNull(exposure);

        if (exposure.GrantedCapabilities.Count == 0)
        {
            return (
                DependencyReachabilityEvidenceClass.UnknownEvidence,
                [],
                ["Collect identity binding and inventory snapshot before ranking reachability."]);
        }

        string[] resources = exposure.GrantedCapabilities
            .Select(cap => CapabilityToResource.TryGetValue(cap, out string? mapped) ? mapped : "azure:unknown:" + cap)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        List<string> containment =
        [
            "Revoke or narrow federated credential subject and audience conditions for the bound identity.",
            "Remove granted roles that exceed build-only least privilege until dependency is remediated.",
        ];

        if (resources.Any(r => r.Contains("site-recovery", StringComparison.Ordinal)))
        {
            containment.Add("Isolate Site Recovery replication endpoints from production management planes.");
        }

        return (DependencyReachabilityEvidenceClass.PotentialReachability, resources, containment);
    }
}
