using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal static class CloudAdvisoryIdentityBlastRadiusCorrelator
{
    internal static IReadOnlyList<DependencyIdentityExposure> Correlate(
        ScopeContext scope,
        RuntimeObservationRequest request,
        VerifiedRuntimeAdvisory advisory,
        IReadOnlyList<VerifiedDependencyIdentityBinding> bindings,
        DateTimeOffset now,
        TimeSpan maximumAge)
    {
        ArgumentNullException.ThrowIfNull(advisory);

        if (scope.TenantId == Guid.Empty || request.TenantId != scope.TenantId || bindings.Count == 0)
            return [];

        string syntheticEvidenceId = advisory.EvidenceId + ":" + advisory.AdvisoryId;
        DependencyObservation observation = new(
            advisory.Product,
            advisory.Distribution,
            advisory.IntroducedInclusive,
            DependencyEvidenceKind.Installed,
            syntheticEvidenceId,
            now);

        DependencyMatch match = new(DependencyMatchState.Affected, [advisory.AdvisoryId], syntheticEvidenceId);
        return DependencyIdentityBlastRadiusAssessment.Assess(scope, request, observation, match, bindings, now, maximumAge);
    }
}
