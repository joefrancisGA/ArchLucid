using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Budgeting;

namespace ArchLucid.Application.Reviews;

internal enum ReviewWorkMode { Exact, Approximate }
internal enum ReviewWorkStop { Completed, BudgetExhausted, Cancelled, EvidenceUnavailable }

/// <summary>A deterministic receipt for a bounded run. Finality is not a finding verdict.</summary>
internal sealed record ReviewWorkReceipt
{
    internal ReviewWorkReceipt(string inputRevision, string rulesRevision, ReviewWorkMode mode,
        ReviewWorkUnits budget, ReviewWorkUnits consumed, ReviewWorkStop stop, bool allRequiredEvidenceVerified,
        ReviewCriticalPlanPin? criticalPlan = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(rulesRevision);
        if (!Enum.IsDefined(mode) || !Enum.IsDefined(stop) || !budget.IsValid
            || !consumed.IsValid || !consumed.Fits(budget))
        {
            throw new ArgumentException("Receipt mode, stop and measured work must be valid.");
        }

        if (criticalPlan is { } pin && (pin.PlanId == Guid.Empty || pin.Scope is null
            || pin.InputRevision != inputRevision || pin.RulesRevision != rulesRevision))
        {
            throw new ArgumentException("Critical proof must bind the plan identity and both revisions.", nameof(criticalPlan));
        }

        CriticalPlan = criticalPlan;
        InputRevision = inputRevision;
        RulesRevision = rulesRevision;
        Mode = mode;
        Budget = budget;
        Consumed = consumed;
        Stop = stop;
        AllRequiredEvidenceVerified = allRequiredEvidenceVerified;
    }

    internal ReviewCriticalPlanPin? CriticalPlan { get; }
    internal string InputRevision { get; }
    internal string RulesRevision { get; }
    internal ReviewWorkMode Mode { get; }
    internal ReviewWorkUnits Budget { get; }
    internal ReviewWorkUnits Consumed { get; }
    internal ReviewWorkStop Stop { get; }
    internal bool AllRequiredEvidenceVerified { get; }
    internal bool CanSupportFinalVerdict =>
        Mode == ReviewWorkMode.Exact && Stop == ReviewWorkStop.Completed && AllRequiredEvidenceVerified;

    internal string Fingerprint() => Convert.ToHexString(SHA256.HashData(ToCanonicalUtf8()));

    internal byte[] ToCanonicalUtf8() => CriticalPlan is { } plan
        ? JsonSerializer.SerializeToUtf8Bytes(new
        {
            Schema = 2,
            plan.PlanId,
            plan.Scope.TenantId,
            plan.Scope.WorkspaceId,
            plan.Scope.ProjectId,
            InputRevision,
            RulesRevision,
            Mode = Mode.ToString(),
            Budget,
            Consumed,
            Stop = Stop.ToString(),
            AllRequiredEvidenceVerified,
        })
        : JsonSerializer.SerializeToUtf8Bytes(new
        {
            Schema = 1,
            InputRevision,
            RulesRevision,
            Mode = Mode.ToString(),
            Budget,
            Consumed,
            Stop = Stop.ToString(),
            AllRequiredEvidenceVerified,
        });
}
