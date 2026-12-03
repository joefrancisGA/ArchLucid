using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Feasibility;

using static ArchLucid.Decisioning.Feasibility.AzureRemediationPrerequisite;

namespace ArchLucid.Application.InfraEvidence.RemediationInstances;

/// <summary>
/// Reads verified observations through the application evidence boundary. The authorized project and
/// target subscription are supplied by the application, never by a verdict or by returned evidence.
/// No execution authority is granted by this reader.
/// </summary>
internal sealed class AzureRemediationAdvisoryReader(IAzureRemediationAdvisoryEvidenceSource evidence, TimeProvider clock)
{
    internal sealed record Advice(Assessment RegionalCapability, Assessment SubscriptionEntitlement);

    internal async Task<Advice> ReadAsync(ScopeContext authorizedScope, Guid subscriptionId, string region,
        string capability, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(authorizedScope);
        ArgumentOutOfRangeException.ThrowIfEqual(subscriptionId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(region);
        ArgumentException.ThrowIfNullOrWhiteSpace(capability);
        cancellationToken.ThrowIfCancellationRequested();

        var project = authorizedScope.ToProjectScopeKey();
        var capabilityRequirement = new Requirement(project, region, capability);
        var entitlementRequirement = new EntitlementRequirement(project, subscriptionId, region, capability);

        AzureRemediationAdvisoryEvidence? observed = await evidence.ReadAsync(entitlementRequirement,
            cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var at = clock.GetUtcNow();

        return new(
            AzureRemediationPrerequisite.Evaluate(capabilityRequirement, observed?.Capability, at),
            EvaluateEntitlement(entitlementRequirement, observed?.Entitlement, at));
    }
}

/// <summary>Separate recorded observations, with no inferred entitlement from capability.</summary>
internal sealed record AzureRemediationAdvisoryEvidence(Observation? Capability, EntitlementObservation? Entitlement);

internal interface IAzureRemediationAdvisoryEvidenceSource
{
    Task<AzureRemediationAdvisoryEvidence?> ReadAsync(EntitlementRequirement target, CancellationToken cancellationToken);
}
