using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal sealed class RuntimeAdvisoryIdentityBlastRadiusService(
    IVerifiedDependencyIdentityBindingSource bindings,
    TimeProvider clock)
{
    public async Task<IReadOnlyList<MaliciousDependencyIdentityExposureSummary>> AssessAsync(
        ScopeContext scope,
        RuntimeObservationRequest request,
        VerifiedRuntimeAdvisory advisory,
        TimeSpan maximumAge,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (scope.TenantId == Guid.Empty || request.TenantId != scope.TenantId || maximumAge <= TimeSpan.Zero)
            return [];

        IReadOnlyList<VerifiedDependencyIdentityBinding>? rows = await bindings.ReadAsync(request, ct);
        if (rows is null || rows.Count == 0)
            return [];

        DateTimeOffset now = clock.GetUtcNow();
        IReadOnlyList<DependencyIdentityExposure> exposures = CloudAdvisoryIdentityBlastRadiusCorrelator.Correlate(
            scope, request, advisory, rows, now, maximumAge);

        return exposures.Select(MaliciousDependencyIdentityBlastRadiusPresenter.ToSummary).ToArray();
    }
}
