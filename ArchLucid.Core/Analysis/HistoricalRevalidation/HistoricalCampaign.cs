using ArchLucid.Core.Analysis.HistoricalImpact;

namespace ArchLucid.Core.Analysis.HistoricalRevalidation;

/// <summary>Campaign state is separate from the original sealed analysis and from customer notification.</summary>
public static class HistoricalCampaign
{
    public const int MaxItems = 64;
    public const int MaxSources = 1024;
    public const int MaxPlanBytes = 1024 * 1024;
    public const int MaxResultBytes = 512 * 1024;
    public const int MaxRecordsPerItem = 256;

    public enum Severity { Low, Medium, High, Critical }

    public enum Disposition
    {
        VerifiedRevalidation,
        VerificationDisagreed,
        HistoricalEvidenceUnavailable,
        LineageUnresolved,
        AuthorizationChanged,
        DeadlineExceeded,
        RetryExhausted
    }

    public sealed record Defect(Guid Id, HistoricalLineage.Defect Signature, Severity Severity,
        string CorrectedVersion, string CorrectedSha256);

    public sealed record Request(Guid Id, Guid DefectId, DateTimeOffset DeadlineUtc, int ItemLimit, int SourceLimit);

    public sealed record Priority(bool CriticalExposure, bool CustomerDecisionAffected, DateTimeOffset? DecisionDeadlineUtc);

    public sealed record Item(Guid Id, HistoricalImpactProjection.Product Product, Guid SourceId,
        HistoricalLineage.ImpactState Exposure, Priority Priority, IReadOnlyList<string> ExposedStages,
        IReadOnlyList<string> UnaffectedStages, bool StageInventoryTruncated);

    public sealed record Plan(Request Request, Defect Defect, string ActorId, DateTimeOffset AdmittedUtc,
        IReadOnlyList<Item> Items, bool SourceScanTruncated, bool ItemSelectionTruncated);

    public sealed record Result(Guid ItemId, Disposition Disposition, string Reason, DateTimeOffset RecordedUtc,
        string? DescriptorSha256 = null, string? CorrectionImage = null,
        IReadOnlyList<string>? Reused = null, IReadOnlyList<string>? Recomputed = null, string? CorrectedOutputSha256 = null, string? OutputReference = null);

    public enum Admission { Created, Existing, Conflict }
}
