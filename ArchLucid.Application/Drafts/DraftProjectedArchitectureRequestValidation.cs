using ArchLucid.Contracts.Requests;

using FluentValidation;

namespace ArchLucid.Application.Drafts;

/// <summary>Validation context for a request projected from the authorized, persisted draft.</summary>
public static class DraftProjectedArchitectureRequestValidation
{
    private const string DraftIdKey = nameof(DraftProjectedArchitectureRequestValidation);
    private const string DraftSource = "draft-intake";

    /// <summary>Apply only after the server has loaded the scoped draft and verified readiness.</summary>
    public static ValidationContext<ArchitectureRequest> CreateContext(ArchitectureRequest request, Guid draftId)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!MatchesDraft(request, draftId))
            throw new InvalidOperationException("The projected request does not match the draft being submitted.");

        ValidationContext<ArchitectureRequest> context = new(request);
        context.RootContextData[DraftIdKey] = draftId;
        return context;
    }

    /// <summary>The validation context is supplied by the server, never by the request body.</summary>
    public static bool IsTrustedProjection(ValidationContext<ArchitectureRequest> context) =>
        context.RootContextData.TryGetValue(DraftIdKey, out object? value) && value is Guid draftId
        && MatchesDraft(context.InstanceToValidate, draftId);

    private static bool MatchesDraft(ArchitectureRequest request, Guid draftId) =>
        draftId != Guid.Empty
        && string.Equals(request.RequestId, DraftSpawnedArchitectureRequestId.FromDraftId(draftId), StringComparison.Ordinal)
        && string.Equals(request.RequestSource, DraftSource, StringComparison.Ordinal);
}
