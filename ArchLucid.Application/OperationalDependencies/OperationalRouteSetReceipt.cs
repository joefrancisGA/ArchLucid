namespace ArchLucid.Application.OperationalDependencies;

/// <summary>A trusted observer's result for one bounded client-to-datastore route search.</summary>
public sealed record OperationalRouteSetObservation(string ClientId, string TargetId, string? LinkId,
    bool PublicRouteObserved, bool IndependentPrivateRouteObserved, bool SelectedResolverExcluded,
    bool AllRoutesAccountedFor, string EvidenceId);

public sealed record OperationalRouteSetReceipt(OperationalPrivateRouteReceiptContext Context, DateTimeOffset FromUtc,
    DateTimeOffset ToUtc, DateTimeOffset ObservedAt, DateTimeOffset ExpiresAt,
    IReadOnlyList<OperationalRouteSetObservation> Observations);

/// <summary>Reads authenticated pre-existing evidence. Never initiates collection or accepts a caller's assertions.</summary>
public interface IOperationalRouteSetReceiptSource
{
    Task<OperationalRouteSetReceipt?> ReadAsync(OperationalPrivateRouteReceiptContext context, CancellationToken cancellationToken);
}
