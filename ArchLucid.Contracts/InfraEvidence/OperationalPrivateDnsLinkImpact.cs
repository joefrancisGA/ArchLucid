namespace ArchLucid.Contracts.InfraEvidence;

/// <summary>A captured zone/VNet association. A named Azure link resource may not be present in the source.</summary>
public sealed record OperationalPrivateDnsLinkOption(
    string Id, string ZoneId, string NetworkId, string Label, OperationalDependencyCoverageCitation Evidence);

/// <summary>Routes under one or more modeled changes. None of the results establishes overall service continuity.</summary>
public sealed record OperationalPrivateDnsLinkImpact(
    string Status, OperationalPrivateDnsLinkOption Link, string? PublicAccessTargetId,
    OperationalDependencyCoverageCitation? PublicAccessEvidence, IReadOnlyList<string> Limitations,
    IReadOnlyList<OperationalPrivateDnsClientImpact> Clients);

public sealed record OperationalPrivateDnsClientImpact(
    string ClientId, string ClientLabel, string DatastoreId, string DatastoreLabel,
    IReadOnlyList<string> VerifiedRoutes, string DnsChange, string? PublicAccessChange, string? CombinedChange,
    IReadOnlyList<OperationalDependencyCoverageCitation> Evidence);
