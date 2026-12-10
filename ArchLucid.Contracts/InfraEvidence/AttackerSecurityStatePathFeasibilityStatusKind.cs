namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>FND-153 — whole-path feasibility within the stated model (not observed exploitation).</summary>
public static class AttackerSecurityStatePathFeasibilityStatusKind
{
    public const string Feasible = "feasible";

    public const string Infeasible = "infeasible";

    public const string Unknown = "unknown";

    public const string Inconclusive = "inconclusive";
}