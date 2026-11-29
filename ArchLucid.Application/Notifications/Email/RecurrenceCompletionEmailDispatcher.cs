using ArchLucid.Application.Notifications.Email.Models;
using ArchLucid.Application.Operator;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Diagnostics;
using ArchLucid.Core.Notifications;
using ArchLucid.Core.Notifications.Email;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Notifications.Email;

/// <inheritdoc cref="IRecurrenceCompletionEmailDispatcher" />
public sealed class RecurrenceCompletionEmailDispatcher(
    IEmailTemplateRenderer templateRenderer,
    IEmailProvider emailProvider,
    ISentEmailLedger sentEmailLedger,
    IOptionsMonitor<EmailNotificationOptions> emailOptionsMonitor,
    ILogger<RecurrenceCompletionEmailDispatcher> logger) : IRecurrenceCompletionEmailDispatcher
{
    public const string TemplateId = "RecurrenceCompletion";


    private readonly IOptionsMonitor<EmailNotificationOptions> _emailOptionsMonitor =
        emailOptionsMonitor ?? throw new ArgumentNullException(nameof(emailOptionsMonitor));

    private readonly IEmailProvider _emailProvider = emailProvider ?? throw new ArgumentNullException(nameof(emailProvider));

    private readonly ILogger<RecurrenceCompletionEmailDispatcher> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    private readonly ISentEmailLedger _sentEmailLedger = sentEmailLedger ?? throw new ArgumentNullException(nameof(sentEmailLedger));

    private readonly IEmailTemplateRenderer _templateRenderer =
        templateRenderer ?? throw new ArgumentNullException(nameof(templateRenderer));

    /// <inheritdoc />
    public async Task<bool> TryDispatchAsync(
        Guid tenantId,
        Guid scheduleId,
        Guid triggeredRunId,
        string scheduleName,
        int newFindingCount,
        int resolvedFindingCount,
        Guid sourceRunId,
        IReadOnlyList<string> toMailboxes,
        Guid? architectureId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));

        ArgumentNullException.ThrowIfNull(toMailboxes);
        ArgumentNullException.ThrowIfNull(scheduleName);

        if (string.IsNullOrWhiteSpace(scheduleName))
            throw new ArgumentException("Schedule name is required.", nameof(scheduleName));

        string normalizedScheduleName = scheduleName.Trim();
        string displayScheduleName = EmailHeaderFragmentSanitizer.Sanitize(normalizedScheduleName);

        List<string> normalizedMailboxes = [];

        foreach (string mailbox in toMailboxes)
        {
            if (string.IsNullOrWhiteSpace(mailbox))
                continue;

            normalizedMailboxes.Add(mailbox.Trim());
        }

        if (normalizedMailboxes.Count == 0)
            return false;

        EmailNotificationOptions emailOptions = _emailOptionsMonitor.CurrentValue;
        string productName = EmailProductDisplayNameResolver.Resolve(emailOptions);

        string? operatorBase = EmailBrandingUrls.TryNormalizeOperatorBaseAuthority(emailOptions.OperatorBaseUrl);

        string runHex = triggeredRunId.ToString("N");
        string runDetailUrl = operatorBase is null
            ? WorkingOperatorReviewLinks.BuildReviewWorkspaceRelativePath(runHex, architectureId)
            : WorkingOperatorReviewLinks.BuildReviewWorkspaceUrl(operatorBase, runHex, architectureId);
        string compareUrl = RecurrenceCompletionOperatorLinks.BuildCompareUrl(operatorBase, sourceRunId, triggeredRunId);

        RecurrenceCompletionEmailModel model = new()
        {
            ProductName = productName,
            ScheduleName = displayScheduleName,
            NewFindingCount = newFindingCount,
            ResolvedFindingCount = resolvedFindingCount,
            RunDetailUrl = runDetailUrl,
            CompareUrl = compareUrl,
            LogoImageUrl = EmailBrandingUrls.TryBuildLogoImageUrl(operatorBase),
        };

        string idempotencyKey = $"recurrence-completion:{tenantId:N}:{scheduleId:N}:{runHex}";
        Task<(string Html, string Text)>? renderedBody = null;
        string subject =
            $"{productName}: your scheduled architecture review is ready — {newFindingCount} new finding(s)";

        return await MultiRecipientEmailDispatch.TrySendToMailboxesAsync(
            tenantId,
            idempotencyKey,
            TemplateId,
            normalizedMailboxes,
            _sentEmailLedger,
            _emailProvider,
            async (mailbox, ct) =>
            {
                (string html, string text) = await (renderedBody ??= RenderBodyAsync(model, ct)).ConfigureAwait(false);
                return new EmailMessage
                {
                    To = mailbox,
                    Subject = subject,
                    HtmlBody = html,
                    TextBody = text,
                    IdempotencyKey = MultiRecipientEmailDispatch.BuildMailboxIdempotencyKey(idempotencyKey, mailbox),
                    Tags = new EmailMessageTags
                    {
                        TenantId = tenantId,
                        EventType = TemplateId,
                    },
                };
            },
            (ex, mailbox) =>
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    // Mailbox is reduced to domain inside Core (EmailDomainForLogs).
                    // codeql[cs/exposure-of-sensitive-information]
                    SanitizedLoggerEmailDispatchExtensions.LogErrorRecurrenceEmailSendFailed(
                        _logger,
                        ex,
                        tenantId,
                        scheduleId,
                        mailbox);
                }
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<(string Html, string Text)> RenderBodyAsync(
        RecurrenceCompletionEmailModel model,
        CancellationToken cancellationToken)
    {
        string html = await _templateRenderer.RenderHtmlAsync(TemplateId, model, cancellationToken).ConfigureAwait(false);
        string text = await _templateRenderer.RenderTextAsync(TemplateId, model, cancellationToken).ConfigureAwait(false);
        return (html, text);
    }
}
