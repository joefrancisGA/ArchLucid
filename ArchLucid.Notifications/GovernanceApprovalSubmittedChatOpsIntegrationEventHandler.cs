using System.Text.Json;

using ArchLucid.Core.Integration;

namespace ArchLucid.Notifications;

/// <summary>
///     Delivers actionable Slack/Teams cards when <see cref="IntegrationEventTypes.GovernanceApprovalSubmittedV1" /> is
///     consumed from Service Bus.
/// </summary>
public sealed class GovernanceApprovalSubmittedChatOpsIntegrationEventHandler(
    IGovernanceApprovalSubmittedChatOpsHook chatOpsHook) : IIntegrationEventHandler
{
    private static readonly JsonSerializerOptions SPayloadJson = new() { PropertyNameCaseInsensitive = true };

    private readonly IGovernanceApprovalSubmittedChatOpsHook _chatOpsHook =
        chatOpsHook ?? throw new ArgumentNullException(nameof(chatOpsHook));

    /// <inheritdoc />
    public string EventType => IntegrationEventTypes.GovernanceApprovalSubmittedV1;

    /// <inheritdoc />
    public async Task HandleAsync(ReadOnlyMemory<byte> utf8JsonPayload, CancellationToken cancellationToken)
    {
        GovernanceApprovalSubmittedPayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<GovernanceApprovalSubmittedPayload>(
                utf8JsonPayload.Span,
                SPayloadJson);
        }
        catch (JsonException ex)
        {
            throw new FormatException("Governance approval submitted payload was not valid JSON.", ex);
        }

        if (payload is null)
            throw new FormatException("Governance approval submitted payload deserialized to null.");

        if (string.IsNullOrWhiteSpace(payload.ApprovalRequestId))
            throw new FormatException("Governance approval submitted payload is missing approvalRequestId.");

        GovernanceApprovalSubmittedChatOpsNotice notice = new()
        {
            TenantId = payload.TenantId,
            WorkspaceId = payload.WorkspaceId,
            ProjectId = payload.ProjectId,
            ApprovalRequestId = payload.ApprovalRequestId,
            RunId = payload.RunId ?? string.Empty,
            SourceEnvironment = payload.SourceEnvironment,
            TargetEnvironment = payload.TargetEnvironment,
            RequestedBy = payload.RequestedBy,
        };

        await _chatOpsHook.NotifyAsync(notice, cancellationToken).ConfigureAwait(false);
    }

    private sealed record GovernanceApprovalSubmittedPayload(
        int SchemaVersion,
        Guid TenantId,
        Guid WorkspaceId,
        Guid ProjectId,
        string? ApprovalRequestId,
        string? RunId,
        string? SourceEnvironment,
        string? TargetEnvironment,
        string? RequestedBy);
}