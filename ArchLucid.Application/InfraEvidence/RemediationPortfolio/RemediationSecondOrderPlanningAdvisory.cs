using ArchLucid.Application.InfraEvidence.OperationalImpact;

namespace ArchLucid.Application.InfraEvidence.RemediationPortfolio;

/// <summary>FND-149 second-order operational planning advisory for approval UI surfaces. Does not authorize execution.</summary>
public sealed record RemediationSecondOrderPlanningAdvisory(
    string Verdict,
    bool BlocksApproval,
    IReadOnlyList<string> Reasons)
{
    public bool AuthorizesExecution => false;

    internal static RemediationSecondOrderPlanningAdvisory NotReviewed() =>
        new("not_reviewed", BlocksApproval: false, Reasons: []);

    internal static RemediationSecondOrderPlanningAdvisory FromGate(SecondOrderRemediationSafetyGate.Verdict decision, IReadOnlyList<string> reasons)
    {
        string verdict = decision switch
        {
            SecondOrderRemediationSafetyGate.Verdict.Eligible => "eligible",
            SecondOrderRemediationSafetyGate.Verdict.Hold => "hold",
            SecondOrderRemediationSafetyGate.Verdict.Blocked => "blocked",
            SecondOrderRemediationSafetyGate.Verdict.Unknown => "unknown",
            _ => "unknown",
        };

        bool blocks = decision is SecondOrderRemediationSafetyGate.Verdict.Blocked or SecondOrderRemediationSafetyGate.Verdict.Hold;

        return new(verdict, blocks, reasons);
    }
}