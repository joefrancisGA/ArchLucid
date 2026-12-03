using ArchLucid.Core.Scoping;

namespace ArchLucid.Decisioning.Feasibility;

/// <summary>
/// Advisory check for one Azure recommendation prerequisite, not an ADR 0050 hard verdict
/// or permission to deploy. The caller must resolve the evidence from an authorized source.
/// </summary>
internal static class AzureRemediationPrerequisite
{
    internal enum Status { Satisfied, Unavailable, Unverified }

    internal sealed record Requirement(ProjectScopeKey Scope, string Region, string Capability);

    internal sealed record Observation(Requirement Requirement, bool Available,
        Guid EvidenceId, DateTimeOffset ObservedAt, DateTimeOffset ExpiresAt);

    internal sealed record Assessment(Status Verdict, Guid? EvidenceId, string NextStep);

    internal static Assessment Evaluate(Requirement requirement, Observation? observation, DateTimeOffset at)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        if (requirement.Scope is null || string.IsNullOrWhiteSpace(requirement.Region)
            || string.IsNullOrWhiteSpace(requirement.Capability))
            throw new ArgumentException("The prerequisite requires a project, region and capability.", nameof(requirement));

        if (observation is null || observation.Requirement != requirement || observation.EvidenceId == Guid.Empty
            || observation.ObservedAt > at || observation.ExpiresAt <= at)
            return new(Status.Unverified, null, "Collect current capability evidence for this project and region.");

        return observation.Available
            ? new(Status.Satisfied, observation.EvidenceId, "Continue the remaining remediation preflight checks.")
            : new(Status.Unavailable, observation.EvidenceId, "Check an allowed alternative region or remediation.");
    }
}
