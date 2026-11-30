namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

internal interface IVerifiedMaliciousDependencyCatalogSource
{
    Task<VerifiedDependencyCatalog?> ReadAsync(RuntimeObservationRequest request, CancellationToken ct);
}
