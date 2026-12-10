namespace ArchLucid.Contracts.Findings.DetectionAccuracy;

/// <summary>
///     Internal operator-outcome label for detector calibration. Not a customer-facing commitment metric.
/// </summary>
public enum FindingDetectionAccuracyLabel
{
    Unset = 0,

    /// <summary>Operator accepted the risk; the detector may still have surfaced a valid concern.</summary>
    AcceptedRisk = 1,

    /// <summary>Operator rejected as not applicable without an independent refutation signal.</summary>
    OperatorRejectedNotApplicable = 2,

    /// <summary>Independent evidence refuted the finding (falsification or verification).</summary>
    EvidenceBackedFalsePositive = 3,
}