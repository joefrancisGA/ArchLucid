using ArchLucid.Core.Scoping;

using Microsoft.Extensions.Logging;

namespace ArchLucid.Application.Governance;

/// <summary>FND-137 → FND-138/139 product lifecycle evaluation after selection.</summary>
public sealed class ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator(
    ConditionalRiskAcceptancePostSelectionLifecycleService lifecycleService)
{
    public Task EvaluateAndLogPreviewAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> selectedRiskExceptionIds,
        ILogger logger,
        CancellationToken cancellationToken = default) =>
        lifecycleService.EvaluatePersistAndPreviewAsync(scope, selectedRiskExceptionIds, logger, cancellationToken);
}