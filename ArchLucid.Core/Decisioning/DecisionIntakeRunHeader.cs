namespace ArchLucid.Core.Decisioning;

/// <summary>Scoped run header fields required to resolve Socratic intake provenance without Persistence types in Decisioning.</summary>
public sealed record DecisionIntakeRunHeader(
    Guid TenantId,
    Guid WorkspaceId,
    Guid ScopeProjectId,
    DateTime? ArchivedUtc,
    string? ArchitectureRequestId);
