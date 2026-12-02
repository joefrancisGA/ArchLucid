using System.Text.Json;

using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Infrastructure;

namespace ArchLucid.Persistence.Advisory;

/// <inheritdoc cref="IRecommendationWorkflowService" />
public sealed class RecommendationWorkflowService(IRecommendationRepository repository) : IRecommendationWorkflowService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <inheritdoc />
    public async Task PersistPlanAsync(
        ImprovementPlan plan,
        Guid tenantId,
        Guid workspaceId,
        Guid projectId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(plan);

        ScopeContext scope = new()
        {
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
        };

        foreach (ImprovementRecommendation recommendation in plan.Recommendations)
        {
            RecommendationRecord? existing = await repository.GetByIdAsync(scope, recommendation.RecommendationId, ct);

            RecommendationRecord record = new()
            {
                RecommendationId = recommendation.RecommendationId,
                TenantId = tenantId,
                WorkspaceId = workspaceId,
                ProjectId = projectId,
                RunId = plan.RunId,
                ComparedToRunId = plan.ComparedToRunId,
                Title = recommendation.Title,
                Category = recommendation.Category,
                Rationale = recommendation.Rationale,
                SuggestedAction = recommendation.SuggestedAction,
                Urgency = recommendation.Urgency,
                ExpectedImpact = recommendation.ExpectedImpact,
                PriorityScore = recommendation.PriorityScore,
                Status = RecommendationStatus.Proposed,
                CreatedUtc = plan.GeneratedUtc,
                LastUpdatedUtc = plan.GeneratedUtc,
                SupportingFindingIdsJson = JsonSerializer.Serialize(recommendation.SupportingFindingIds, JsonOptions),
                SupportingDecisionIdsJson = JsonSerializer.Serialize(recommendation.SupportingDecisionIds, JsonOptions),
                SupportingArtifactIdsJson = JsonSerializer.Serialize(recommendation.SupportingArtifactIds, JsonOptions),
                SourceEvidenceLinksJson = RecommendationSourceEvidenceLinksComposer.ComposeJson(
                    recommendation.SupportingFindingIds,
                    recommendation.SupportingDecisionIds,
                    recommendation.SupportingArtifactIds),
            };

            if (existing is not null && !string.Equals(existing.Status, RecommendationStatus.Proposed, StringComparison.Ordinal))
            {
                record.Status = existing.Status;
                record.CreatedUtc = existing.CreatedUtc;
                record.ReviewedByUserId = existing.ReviewedByUserId;
                record.ReviewedByUserName = existing.ReviewedByUserName;
                record.ReviewComment = existing.ReviewComment;
                record.ResolutionRationale = existing.ResolutionRationale;
                record.LastUpdatedUtc = TimeProvider.System.UtcNowDateTime();
            }

            await repository.UpsertAsync(record, ct);
        }
    }

    /// <inheritdoc />
    public async Task<RecommendationRecord?> ApplyActionAsync(
        ScopeContext scope,
        Guid recommendationId,
        string userId,
        string userName,
        RecommendationActionRequest request,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(scope);
        PersistenceTenantScope.RequireScopedTenant(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(userName);
        ArgumentNullException.ThrowIfNull(request);

        RecommendationRecord? recommendation = await repository.GetByIdAsync(scope, recommendationId, ct);
        if (recommendation is null)
            return null;

        string? newStatus = request.Action switch
        {
            RecommendationActionType.Accept => RecommendationStatus.Accepted,
            RecommendationActionType.Reject => RecommendationStatus.Rejected,
            RecommendationActionType.Defer => RecommendationStatus.Deferred,
            RecommendationActionType.MarkImplemented => RecommendationStatus.Implemented,
            _ => null
        };
        if (newStatus is null)
            return recommendation;

        recommendation.Status = newStatus;
        recommendation.ReviewedByUserId = userId;
        recommendation.ReviewedByUserName = userName;
        recommendation.ReviewComment = request.Comment;
        recommendation.ResolutionRationale = request.Rationale;
        recommendation.LastUpdatedUtc = TimeProvider.System.UtcNowDateTime();

        await repository.UpsertAsync(recommendation, ct);
        return recommendation;
    }
}
