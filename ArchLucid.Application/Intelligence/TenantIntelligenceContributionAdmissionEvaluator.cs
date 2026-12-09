using ArchLucid.Contracts.Intelligence;

namespace ArchLucid.Application.Intelligence;

/// <summary>FND-181 slice 1: consent and schema gate before tenant-local contribution intake.</summary>
public static class TenantIntelligenceContributionAdmissionEvaluator
{
    private static readonly HashSet<string> AllowedPurposes = new(StringComparer.Ordinal)
    {
        "pattern-insights-aggregate",
        "shared-metadata-training",
    };

    public static TenantIntelligenceContributionAdmissionVerdict Evaluate(TenantIntelligenceContributionEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        List<string> blocking = [];

        if (string.IsNullOrWhiteSpace(envelope.TenantId))
        {
            blocking.Add("tenant_unspecified");
        }

        if (string.IsNullOrWhiteSpace(envelope.ContributionEpoch))
        {
            blocking.Add("contribution_epoch_unspecified");
        }

        if (string.IsNullOrWhiteSpace(envelope.CoarseSignalType))
        {
            blocking.Add("signal_type_unspecified");
        }

        if (!AllowedPurposes.Contains(envelope.Purpose))
        {
            blocking.Add("purpose_not_allowed");
        }

        if (string.Equals(envelope.Purpose, "shared-metadata-training", StringComparison.Ordinal)
            && !envelope.TrainingPurposeOptIn)
        {
            blocking.Add("training_opt_in_required");
        }

        return new TenantIntelligenceContributionAdmissionVerdict
        {
            Admitted = blocking.Count == 0,
            BlockingReasons = blocking.Order(StringComparer.Ordinal).ToList(),
        };
    }
}