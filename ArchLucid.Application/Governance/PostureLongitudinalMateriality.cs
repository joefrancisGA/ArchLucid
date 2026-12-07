namespace ArchLucid.Application.Governance;

/// <summary>Pure longitudinal threshold and recovery helpers for shadow posture alerting.</summary>
internal static class PostureLongitudinalMateriality
{
    internal static bool MeetsAnyMaterialityThreshold(PostureAlertPreview.Policy policy, PostureAlertPreview.Observation signal)
    {
        if (signal.ConfirmedCritical)
            return true;
        if (signal.AbsoluteExposure >= policy.AbsoluteThreshold || signal.BaselineDelta >= policy.BaselineDeltaThreshold)
            return true;
        if (policy.WindowDeltaThreshold is { } windowThreshold && signal.WindowDelta is { } windowDelta &&
            windowDelta >= windowThreshold)
            return true;
        if (policy.ChangePerDayThreshold is { } rateThreshold && signal.ChangePerDay is { } rate &&
            rate >= rateThreshold)
            return true;
        return policy.MinObservedAboveBaseline is { } persistenceThreshold &&
            signal.ObservedAboveBaselineSpan is { } span && span >= persistenceThreshold;
    }

    internal static bool VerifiedBelowAllThresholds(PostureAlertPreview.Policy policy, PostureAlertPreview.Observation signal)
    {
        if (signal.ConfirmedCritical)
            return false;
        if (signal.AbsoluteExposure >= policy.AbsoluteThreshold || signal.BaselineDelta >= policy.BaselineDeltaThreshold)
            return false;
        if (policy.WindowDeltaThreshold is { } windowThreshold)
        {
            if (signal.WindowDelta is not { } windowDelta || windowDelta >= windowThreshold)
                return false;
        }

        if (policy.ChangePerDayThreshold is { } rateThreshold)
        {
            if (signal.ChangePerDay is not { } rate || rate >= rateThreshold)
                return false;
        }

        if (policy.MinObservedAboveBaseline is { } persistenceThreshold)
        {
            if (signal.ObservedAboveBaselineSpan is not { } span || span >= persistenceThreshold)
                return false;
        }

        return true;
    }
}