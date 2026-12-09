using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Contracts.Governance;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.Data.Repositories;

internal static class ConditionalApprovalBasisCodec
{
    private const int SupportedSchema = 1;
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal static RiskExceptionConditionalApprovalBasis? Read(ProjectScopeKey scope, Guid exceptionId,
        string findingId, int revision, int? predecessor, int? schema, string? json, byte[]? digest)
    {
        if (schema != SupportedSchema || revision <= 0 || (revision == 1 ? predecessor.HasValue : predecessor != revision - 1) ||
            json is not { Length: > 0 and <= 16384 } || digest is not { Length: 32 } ||
            !CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(json)), digest))
            return null;

        try
        {
            var record = JsonSerializer.Deserialize<RiskExceptionConditionalApprovalBasis>(json, Wire);
            if (record is null || record.SchemaVersion != schema || record.Revision != revision || record.PreviousRevision != predecessor ||
                record.RiskExceptionId != exceptionId || record.FindingId != findingId ||
                !scope.Matches(record.TenantId, record.WorkspaceId, record.ProjectId) ||
                !ValidText(record.OwnerUserId, 256) || !ValidText(record.ApproverUserId, 256) ||
                string.Equals(record.OwnerUserId, record.ApproverUserId, StringComparison.OrdinalIgnoreCase) ||
                record.ApprovalReceiptId == Guid.Empty || record.ResourceId == Guid.Empty || !Enum.IsDefined(record.OriginalSeverity) ||
                record.ApprovedUtc == default || record.ApprovedUtc.Offset != TimeSpan.Zero || record.ExpiresUtc.Offset != TimeSpan.Zero ||
                record.ApprovedUtc >= record.ExpiresUtc || !ValidText(record.BusinessJustification, 2048) ||
                !ValidText(record.PolicyRevision, 256) || !ValidText(record.PolicyLimitReference, 500) ||
                !ValidText(record.OriginalExposure, 512) || !ValidText(record.AssetCriticality, 256) ||
                !ValidText(record.AcceptedEvidenceReference, 500) || !ValidText(record.CompensatingControlId, 256) ||
                record.AcceptedEvidenceSha256 is not { Length: 64 } hash || !hash.All(char.IsAsciiHexDigit))
                return null;
            return record;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static bool ValidText(string? value, int max) => value is { Length: > 0 } &&
        value.Length <= max && !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);

    internal static bool TryEncode(
        RiskExceptionConditionalApprovalBasis basis,
        out string json,
        out byte[] hash)
    {
        ArgumentNullException.ThrowIfNull(basis);
        json = string.Empty;
        hash = [];

        if (basis.SchemaVersion != SupportedSchema
            || basis.RiskExceptionId == Guid.Empty
            || basis.ResourceId == Guid.Empty
            || basis.ApprovalReceiptId == Guid.Empty
            || !ValidText(basis.FindingId, 200))
        {
            return false;
        }

        json = JsonSerializer.Serialize(basis, Wire);

        if (json.Length is <= 0 or > 16384)
            return false;

        hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        ProjectScopeKey scope = ProjectScopeKey.Create(basis.TenantId, basis.WorkspaceId, basis.ProjectId);

        return Read(
            scope,
            basis.RiskExceptionId,
            basis.FindingId,
            basis.Revision,
            basis.PreviousRevision,
            basis.SchemaVersion,
            json,
            hash) is not null;
    }
}
