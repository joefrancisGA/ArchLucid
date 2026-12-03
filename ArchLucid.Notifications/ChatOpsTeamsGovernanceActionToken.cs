using System.Security.Cryptography;
using System.Text;

namespace ArchLucid.Notifications;

/// <summary>
///     Short-lived HMAC tokens for Microsoft Teams governance card actions. Payload is
///     <c>{action}|{approvalRequestId}|{expiresUnix}</c> — replay within the validity window is acceptable because
///     identical review transitions are idempotent.
/// </summary>
public static class ChatOpsTeamsGovernanceActionToken
{
    private const int MaxTokenAgeSeconds = 300;
    private const char PayloadSeparator = '|';

    public static bool TryCreate(
        string signingSecret,
        string action,
        string approvalRequestId,
        TimeProvider timeProvider,
        out string token)
    {
        token = string.Empty;

        if (string.IsNullOrWhiteSpace(signingSecret))
            return false;

        if (string.IsNullOrWhiteSpace(action))
            return false;

        if (string.IsNullOrWhiteSpace(approvalRequestId))
            return false;

        long expiresUnix = timeProvider.GetUtcNow().ToUnixTimeSeconds() + MaxTokenAgeSeconds;
        string payload = string.Join(
            PayloadSeparator,
            action.Trim(),
            approvalRequestId.Trim(),
            expiresUnix.ToString(System.Globalization.CultureInfo.InvariantCulture));

        string signature = ComputeSignature(signingSecret, payload);
        token = $"{payload}.{signature}";

        return true;
    }

    public static bool TryValidate(
        string signingSecret,
        string? token,
        TimeProvider timeProvider,
        out ChatOpsTeamsGovernanceActionClaims claims)
    {
        claims = null!;

        if (string.IsNullOrWhiteSpace(signingSecret))
            return false;

        if (string.IsNullOrWhiteSpace(token))
            return false;

        int separatorIndex = token.LastIndexOf('.');

        if (separatorIndex <= 0 || separatorIndex >= token.Length - 1)
            return false;

        string payload = token[..separatorIndex];
        string providedSignature = token[(separatorIndex + 1)..];
        string expectedSignature = ComputeSignature(signingSecret, payload);

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(providedSignature)))
        {
            return false;
        }

        string[] parts = payload.Split(PayloadSeparator);

        if (parts.Length != 3)
            return false;

        string action = parts[0];
        string approvalRequestId = parts[1];

        if (!long.TryParse(parts[2], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long expiresUnix))
            return false;

        long nowUnix = timeProvider.GetUtcNow().ToUnixTimeSeconds();

        if (nowUnix > expiresUnix)
            return false;

        if (expiresUnix > nowUnix + MaxTokenAgeSeconds)
            return false;

        claims = new ChatOpsTeamsGovernanceActionClaims
        {
            Action = action,
            ApprovalRequestId = approvalRequestId,
            ExpiresUnixSeconds = expiresUnix,
        };

        return true;
    }

    private static string ComputeSignature(string signingSecret, string payload)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(signingSecret);
        byte[] messageBytes = Encoding.UTF8.GetBytes(payload);
        byte[] hash = HMACSHA256.HashData(keyBytes, messageBytes);

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}