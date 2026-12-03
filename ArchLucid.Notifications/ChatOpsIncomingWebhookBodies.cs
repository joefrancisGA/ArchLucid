using System.Net;

namespace ArchLucid.Notifications;

/// <summary>Vendor JSON bodies for Slack and Microsoft Teams <em>incoming</em> webhooks (simple one-way POST).</summary>
public static class ChatOpsIncomingWebhookBodies
{
    /// <summary>Slack incoming webhook: single <c>text</c> field with mrkdwn-style emphasis.</summary>
    public static object ForSlack(ChatOpsWebhookMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        string safeTitle = ChatOpsSlackMrkdwnEscaper.EscapeFormattingMetacharacters(message.Title);

        string headline = BuildSlackHeadline(message, safeTitle);

        string text = CombineBlocks(
            headline,
            EscapeSupportingParagraphForSlack(message.SupportingParagraph),
            message.Body);

        return new
        {
            text
        };
    }

    /// <summary>
    ///     Slack Block Kit message with Approve and Reject interactive action buttons, for use when an
    ///     <paramref name="approvalRequestId" /> is provided. The action values are encoded as
    ///     <c>governance_approve:{approvalRequestId}</c> and <c>governance_reject:{approvalRequestId}</c>.
    /// </summary>
    public static object ForSlackWithGovernanceActions(ChatOpsWebhookMessage message, string approvalRequestId)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(approvalRequestId);

        string safeTitle = ChatOpsSlackMrkdwnEscaper.EscapeFormattingMetacharacters(message.Title);

        string headline = BuildSlackHeadline(message, safeTitle);

        string body = CombineBlocks(
            headline,
            EscapeSupportingParagraphForSlack(message.SupportingParagraph),
            ChatOpsSlackMrkdwnEscaper.EscapeFormattingMetacharacters(message.Body));

        return new
        {
            blocks = new object[]
            {
                new
                {
                    type = "section",
                    text = new { type = "mrkdwn", text = body }
                },
                new
                {
                    type = "actions",
                    elements = new object[]
                    {
                        new
                        {
                            type = "button",
                            text = new { type = "plain_text", text = "Approve", emoji = true },
                            style = "primary",
                            value = $"governance_approve:{approvalRequestId}",
                            action_id = "governance_approve"
                        },
                        new
                        {
                            type = "button",
                            text = new { type = "plain_text", text = "Reject", emoji = true },
                            style = "danger",
                            value = $"governance_reject:{approvalRequestId}",
                            action_id = "governance_reject"
                        },
                        new
                        {
                            type = "button",
                            text = new { type = "plain_text", text = "Request changes", emoji = true },
                            value = $"governance_changes_requested:{approvalRequestId}",
                            action_id = "governance_changes_requested"
                        }
                    }
                }
            }
        };
    }

    /// <summary>Teams legacy Office 365 Connector incoming webhook expects <c>title</c> and <c>text</c> fields.</summary>
    public static object ForTeams(ChatOpsWebhookMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        string title = BuildTeamsTitle(message);

        string text =
            TeamsTextBlock(
                string.IsNullOrWhiteSpace(message.SupportingParagraph)
                    ? null
                    : message.SupportingParagraph!.Trim(),
                message.Body.Trim());

        return new
        {
            title,
            text
        };
    }

    /// <summary>
    ///     Teams MessageCard with HMAC-protected <c>HttpPOST</c> governance actions. Tokens are verified on the inbound
    ///     interactivity route; replay within the token window is safe because identical review retries are idempotent.
    /// </summary>
    public static object ForTeamsWithGovernanceActions(
        ChatOpsWebhookMessage message,
        string interactivityCallbackAbsoluteUri,
        string approveToken,
        string rejectToken,
        string requestChangesToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(interactivityCallbackAbsoluteUri);
        ArgumentException.ThrowIfNullOrWhiteSpace(approveToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(rejectToken);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestChangesToken);

        string title = BuildTeamsTitle(message);

        string text =
            TeamsTextBlock(
                string.IsNullOrWhiteSpace(message.SupportingParagraph)
                    ? null
                    : message.SupportingParagraph!.Trim(),
                message.Body.Trim());

        return new
        {
            type = "MessageCard",
            context = "http://schema.org/extensions",
            title,
            text,
            potentialAction = new object[]
            {
                BuildTeamsHttpPostAction("Approve", interactivityCallbackAbsoluteUri, approveToken),
                BuildTeamsHttpPostAction("Reject", interactivityCallbackAbsoluteUri, rejectToken),
                BuildTeamsHttpPostAction("Request changes", interactivityCallbackAbsoluteUri, requestChangesToken),
            }
        };
    }

    private static object BuildTeamsHttpPostAction(string name, string targetUri, string token) =>
        new
        {
            type = "HttpPOST",
            name,
            target = targetUri,
            body = System.Text.Json.JsonSerializer.Serialize(new { token }),
        };

    private static string? EscapeSupportingParagraphForSlack(string? supporting)
    {

        if (string.IsNullOrWhiteSpace(supporting))
        {
            return supporting;
        }

        return ChatOpsSlackMrkdwnEscaper.EscapeSupportingParagraphMetacharacters(supporting.Trim());
    }

    private static string CombineBlocks(string paragraphHeadline, string? supporting, string body)
    {
        body = body.Trim();
        paragraphHeadline = paragraphHeadline.Trim();

        return string.IsNullOrWhiteSpace(supporting)
            ? $"{paragraphHeadline}\n\n{body}"
            : $"{paragraphHeadline}\n{supporting.Trim()}\n\n{body}";
    }

    private static string TeamsTextBlock(string? supporting, string body)
    {
        body = body.Trim();

        return string.IsNullOrWhiteSpace(supporting) ? body : $"{supporting.Trim()}\n\n{body}";
    }

    private static string BuildSlackHeadline(ChatOpsWebhookMessage message, string safeTitle)
    {
        string? sanitizedSeverity = TrySanitizeSeverityLabel(message.SeverityLabel);

        if (sanitizedSeverity is null)
            return FormattableString.Invariant($"*{safeTitle}*");

        return FormattableString.Invariant(
            $"*[{ChatOpsSlackMrkdwnEscaper.EscapeFormattingMetacharacters(sanitizedSeverity)}]* {safeTitle}");
    }

    private static string BuildTeamsTitle(ChatOpsWebhookMessage message)
    {
        string encodedTitle = WebUtility.HtmlEncode(message.Title);

        string? sanitizedSeverity = TrySanitizeSeverityLabel(message.SeverityLabel);

        if (sanitizedSeverity is null)
            return encodedTitle;

        string encodedSeverity = WebUtility.HtmlEncode(ChatOpsWebhookUserFragments.SanitizeUserLine(sanitizedSeverity));

        return FormattableString.Invariant($"[{encodedSeverity}] {encodedTitle}");
    }

    private static string? TrySanitizeSeverityLabel(string? severityLabel)
    {
        if (string.IsNullOrWhiteSpace(severityLabel))
            return null;

        string sanitized = SanitizeBracketedSeverityLabel(severityLabel);

        if (string.IsNullOrWhiteSpace(sanitized))
            return null;

        return sanitized;
    }

    private static string SanitizeBracketedSeverityLabel(string severityLabel)
    {
        string withoutBrackets = severityLabel
            .Trim()
            .Replace("[", string.Empty, StringComparison.Ordinal)
            .Replace("]", string.Empty, StringComparison.Ordinal);

        return CollapseAsciiWhitespace(withoutBrackets);
    }

    private static string CollapseAsciiWhitespace(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
