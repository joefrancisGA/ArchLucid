namespace ArchLucid.Application.InfraEvidence;

/// <summary>Analysis-recovery stage ids for FND-154 bounded reachability checkpoints.</summary>
public static class AttackerSecurityStateBoundedReachabilityRecoveryStages
{
    public const string Pipeline = "attacker-state";

    public static string BoundedReachability(Guid pathId) => $"bounded-reachability:{pathId:D}";
}