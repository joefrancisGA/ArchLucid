using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>FND-160: conservative reporting when severity is plausible but not verified or search/budget is limited.</summary>
public static class ExposureSeverityHonestyProjector
{
    public static ExposureSeverityHonesty Project(
        FindingSeverity? verifiedSeverity,
        FindingSeverity maximumPlausibleSeverity,
        bool coverageComplete,
        bool budgetOrSearchLimited,
        string? deferredWorkSummary = null)
    {
        if (!Enum.IsDefined(maximumPlausibleSeverity))
        {
            throw new ArgumentException("Plausible severity must be defined.", nameof(maximumPlausibleSeverity));
        }

        bool hasVerified = verifiedSeverity is FindingSeverity verified && Enum.IsDefined(verified);
        bool verifiedAndComplete = hasVerified && coverageComplete && !budgetOrSearchLimited;

        ExposureConfidenceBand band = verifiedAndComplete
            ? ExposureConfidenceBand.Verified
            : maximumPlausibleSeverity is FindingSeverity.Critical or FindingSeverity.Error
                ? ExposureConfidenceBand.BoundedPlausible
                : ExposureConfidenceBand.Inconclusive;

        bool requiresEscalation = maximumPlausibleSeverity is FindingSeverity.Critical
            && (!verifiedAndComplete || (hasVerified && verifiedSeverity < FindingSeverity.Critical));

        return new ExposureSeverityHonesty(
            verifiedSeverity,
            maximumPlausibleSeverity,
            band,
            coverageComplete,
            budgetOrSearchLimited,
            requiresEscalation,
            deferredWorkSummary);
    }
}