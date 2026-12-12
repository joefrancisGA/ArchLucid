namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>Reporting line for FND-008 runtime follow-up when wiring verification into posture reporting (#10615).</summary>
public static class PostureResidualExposureReporting
{
    public const string ChangeVerifiedExposureRemains = "change verified, exposure remains";
    public const string ChangeVerifiedExposureUnknown = "change verified, exposure unknown";

    public static string Describe(bool changeVerified, bool? residualExposurePresent, bool residualCheckInconclusive)
    {
        if (!changeVerified)
            return "change not verified; exposure status unchanged in reporting.";

        if (residualCheckInconclusive)
            return ChangeVerifiedExposureUnknown;

        if (residualExposurePresent is true)
            return ChangeVerifiedExposureRemains;

        if (residualExposurePresent is false)
            return "change verified; no remaining modeled exposure in scoped snapshot.";

        return "residual exposure unavailable; limitation shown without inferring closure.";
    }
}