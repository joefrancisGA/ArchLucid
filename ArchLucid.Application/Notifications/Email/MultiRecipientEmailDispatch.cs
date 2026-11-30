using System.Runtime.ExceptionServices;

using ArchLucid.Core.Identity;
using ArchLucid.Core.Notifications;
using ArchLucid.Core.Notifications.Email;

namespace ArchLucid.Application.Notifications.Email;

/// <summary>
///     Sends templated email to multiple mailboxes with per-recipient ledger idempotency so partial
///     send failures can retry only the remaining recipients.
/// </summary>
internal static class MultiRecipientEmailDispatch
{
    internal static string BuildMailboxIdempotencyKey(string idempotencyKeyPrefix, string mailbox) =>
        idempotencyKeyPrefix + ":" + mailbox.ToLowerInvariant();

    /// <summary>Renders once per dispatch, only when the ledger has a pending mailbox.</summary>
    internal static Task<bool> TrySendTemplatedToMailboxesAsync(
        Guid tenantId,
        string idempotencyKeyPrefix,
        string templateId,
        IReadOnlyList<string> mailboxes,
        ISentEmailLedger sentEmailLedger,
        IEmailProvider emailProvider,
        IEmailTemplateRenderer templateRenderer,
        object model,
        Func<string, string, string, EmailMessage> buildMessage,
        Action<Exception, string>? logSendFailure,
        CancellationToken cancellationToken)
    {
        Task<(string Html, string Text)>? renderedBody = null;

        return TrySendToMailboxesAsync(
            tenantId,
            idempotencyKeyPrefix,
            templateId,
            mailboxes,
            sentEmailLedger,
            emailProvider,
            async (mailbox, ct) =>
            {
                (string html, string text) = await (renderedBody ??= RenderBodyAsync(ct)).ConfigureAwait(false);
                return buildMessage(mailbox, html, text);
            },
            logSendFailure,
            cancellationToken);

        async Task<(string Html, string Text)> RenderBodyAsync(CancellationToken ct)
        {
            string html = await templateRenderer.RenderHtmlAsync(templateId, model, ct).ConfigureAwait(false);
            string text = await templateRenderer.RenderTextAsync(templateId, model, ct).ConfigureAwait(false);
            return (html, text);
        }
    }

    internal static Task<bool> TrySendToMailboxesAsync(
        Guid tenantId,
        string idempotencyKeyPrefix,
        string templateId,
        IReadOnlyList<string> mailboxes,
        ISentEmailLedger sentEmailLedger,
        IEmailProvider emailProvider,
        Func<string, EmailMessage> buildMessage,
        Action<Exception, string>? logSendFailure,
        CancellationToken cancellationToken) =>
        TrySendToMailboxesAsync(
            tenantId,
            idempotencyKeyPrefix,
            templateId,
            mailboxes,
            sentEmailLedger,
            emailProvider,
            (mailbox, _) => Task.FromResult(buildMessage(mailbox)),
            logSendFailure,
            cancellationToken);

    internal static async Task<bool> TrySendToMailboxesAsync(
        Guid tenantId,
        string idempotencyKeyPrefix,
        string templateId,
        IReadOnlyList<string> mailboxes,
        ISentEmailLedger sentEmailLedger,
        IEmailProvider emailProvider,
        Func<string, CancellationToken, Task<EmailMessage>> buildMessageAsync,
        Action<Exception, string>? logSendFailure,
        CancellationToken cancellationToken)
    {
        ExceptionDispatchInfo? firstSendFailure = null;
        bool recordedAny = false;
        bool skippedAllAsAlreadyRecorded = true;
        List<string> distinctMailboxes = DistinctValidNormalizedMailboxes(mailboxes);

        if (distinctMailboxes.Count == 0)
            return false;

        foreach (string mailbox in distinctMailboxes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string mailboxIdempotencyKey = BuildMailboxIdempotencyKey(idempotencyKeyPrefix, mailbox);
            SentEmailLedgerEntry ledgerEntry = new(
                mailboxIdempotencyKey,
                tenantId,
                templateId,
                emailProvider.ProviderName,
                null);

            if (await sentEmailLedger.IsRecordedAsync(tenantId, mailboxIdempotencyKey, cancellationToken).ConfigureAwait(false))
                continue;

            skippedAllAsAlreadyRecorded = false;
            EmailMessage message = await buildMessageAsync(mailbox, cancellationToken).ConfigureAwait(false);

            try
            {
                await emailProvider.SendAsync(message, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logSendFailure?.Invoke(ex, mailbox);
                firstSendFailure ??= ExceptionDispatchInfo.Capture(ex);
                continue;
            }

            // The provider confirmed the send. Persist the ledger before honoring caller cancellation.
            if (await sentEmailLedger.TryRecordSentAsync(ledgerEntry, CancellationToken.None).ConfigureAwait(false))
                recordedAny = true;
        }

        firstSendFailure?.Throw();

        if (skippedAllAsAlreadyRecorded && distinctMailboxes.Count > 0)
            return true;

        return recordedAny;
    }

    private static List<string> DistinctValidNormalizedMailboxes(IReadOnlyList<string> mailboxes)
    {
        List<string> distinct = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        foreach (string mailbox in mailboxes)
        {
            if (!IdentityEmailNormalizer.TryNormalize(mailbox, out string normalizedMailbox, out _))
                continue;

            if (!seen.Add(normalizedMailbox))
                continue;

            distinct.Add(normalizedMailbox);
        }

        return distinct;
    }
}
