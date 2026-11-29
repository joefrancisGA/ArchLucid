namespace ArchLucid.Application.InfraEvidence.OperationalImpact;

public enum OperationalAvailability
{
    Unknown,
    Available,
    Unavailable,
}

public enum OperationalSafety
{
    Unknown,
    Safe,
    Unsafe,
}

public sealed record OperationalDependencyNode(
    string Id,
    OperationalAvailability State,
    bool Critical,
    IReadOnlyList<IReadOnlyList<string>> Requires);

public sealed record OperationalScenario(
    IReadOnlyList<OperationalDependencyNode> Nodes,
    IReadOnlyList<string> Removed,
    bool TopologyComplete);

public sealed record OperationalSafetyPolicy(
    IReadOnlyList<string> Protected,
    int MaxCriticalOutages,
    bool? Preflight,
    bool? Rollback,
    bool? Approval);

public sealed class OperationalImpactAssessment
{
    internal OperationalImpactAssessment(
        IReadOnlyDictionary<string, OperationalAvailability> services,
        int minimumCriticalOutages,
        int maximumCriticalOutages,
        bool topologyComplete)
    {
        Services = services;
        MinimumCriticalOutages = minimumCriticalOutages;
        MaximumCriticalOutages = maximumCriticalOutages;
        TopologyComplete = topologyComplete;
    }

    public IReadOnlyDictionary<string, OperationalAvailability> Services { get; }
    public int MinimumCriticalOutages { get; }
    public int MaximumCriticalOutages { get; }
    public bool TopologyComplete { get; }
}

public sealed record OperationalSafetyReview(
    OperationalSafety Decision,
    IReadOnlyList<string> Reasons);
