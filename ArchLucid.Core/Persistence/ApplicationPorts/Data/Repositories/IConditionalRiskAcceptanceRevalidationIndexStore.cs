using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

public enum ConditionalRiskAcceptanceRevalidationKeyKind : byte
{
    Finding = 1,
    Control = 2,
    Resource = 3,
    Surface = 4,
}

public interface IConditionalRiskAcceptanceRevalidationIndexStore
{
    Task ReplaceProjectScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow> bindings,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ConditionalRiskAcceptanceRevalidationBindingRow>> ListBindingsAsync(
        ProjectScopeKey scope,
        CancellationToken cancellationToken = default);
}

/// <summary>Durable projection row for FND-137 selection (not a coverage decision).</summary>
public sealed record ConditionalRiskAcceptanceRevalidationBindingRow(
    Guid RiskExceptionId,
    string FindingId,
    string ControlId,
    Guid ResourceId,
    IReadOnlyList<string> SurfaceTokens,
    DateTimeOffset ExpiresAtUtc,
    string PolicyRevision);