using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Structural gate aligned with <c>evaluate_systemic_remediation.py</c> compare preconditions (not expected-world match).</summary>
public static class SystemicRemediationAssuranceHarnessShapeValidator
{
    private const int MaxInstances = 12;
    private const int MaxActions = 10;
    private const int MaxCheckpoints = 12;
    private const int MaxBenefit = MaxInstances * 100;

    private static readonly HashSet<string> AllowedStates = new(StringComparer.Ordinal)
    {
        "open",
        "pending",
        "effective",
        "regressed",
        "unaffected",
        "recurrence-prevented",
    };

    private static readonly HashSet<string> AllowedMilestones = new(StringComparer.Ordinal)
    {
        "source-corrected",
        "plan-approved",
        "deployed-corrected",
        "runtime-effective",
        "recurrence-prevented",
    };

    public static SystemicRemediationAssuranceHarnessShapeValidationResult Validate(
        SystemicRemediationAssuranceReceiptResponse receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        List<string> violations = [];

        if (receipt.SchemaVersion != 1)
        {
            violations.Add("schema_version_not_one");
        }

        if (string.IsNullOrWhiteSpace(receipt.Scope))
        {
            violations.Add("scope_missing");
        }

        if (receipt.AuthorizesExecution)
        {
            violations.Add("authorizes_execution_must_be_false");
        }

        if (receipt.Worlds.Count is < 1 or > 3)
        {
            violations.Add("world_count_out_of_bounds");
        }

        HashSet<string> worldIds = new(StringComparer.Ordinal);

        foreach (SystemicRemediationAssuranceWorldReceipt world in receipt.Worlds)
        {
            if (!worldIds.Add(world.WorldId))
            {
                violations.Add("duplicate_world_id");
            }

            ValidateWorld(world, violations);
        }

        return new SystemicRemediationAssuranceHarnessShapeValidationResult
        {
            IsValid = violations.Count == 0,
            Violations = violations.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList(),
            PromotionAuthorized = false,
        };
    }

    private static void ValidateWorld(SystemicRemediationAssuranceWorldReceipt world, List<string> violations)
    {
        if (world.Attribution.Count is < 1 or > MaxInstances)
        {
            violations.Add("attribution_count_out_of_bounds");
        }

        foreach (KeyValuePair<string, string> entry in world.Attribution)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || string.IsNullOrWhiteSpace(entry.Value))
            {
                violations.Add("attribution_token_invalid");
            }
        }

        if (world.Plan is null)
        {
            violations.Add("plan_missing");
            return;
        }

        if (world.Plan.Selected.Count > MaxActions)
        {
            violations.Add("selected_actions_out_of_bounds");
        }

        if (world.Plan.CoveredInstances.Count > MaxInstances)
        {
            violations.Add("covered_instances_out_of_bounds");
        }

        if (world.Plan.Benefit is < 0 or > MaxBenefit)
        {
            violations.Add("benefit_out_of_bounds");
        }

        if (world.Checkpoints.Count > MaxCheckpoints)
        {
            violations.Add("checkpoints_out_of_bounds");
        }

        HashSet<string> attributionKeys = world.Attribution.Keys.ToHashSet(StringComparer.Ordinal);

        foreach (SystemicRemediationAssuranceCheckpointReceipt checkpoint in world.Checkpoints)
        {
            if (checkpoint.At is < 0 or > MaxCheckpoints)
            {
                violations.Add("checkpoint_tick_out_of_bounds");
            }

            if (checkpoint.Instances.Count > MaxInstances)
            {
                violations.Add("checkpoint_instance_count_out_of_bounds");
            }

            foreach (KeyValuePair<string, SystemicRemediationAssuranceInstanceCheckpointReceipt> decision in checkpoint.Instances)
            {
                if (!attributionKeys.Contains(decision.Key))
                {
                    violations.Add("checkpoint_instance_not_in_attribution");
                }

                if (!AllowedStates.Contains(decision.Value.State))
                {
                    violations.Add("instance_state_not_harness_aligned");
                }

                if (decision.Value.Milestones.Count > AllowedMilestones.Count)
                {
                    violations.Add("milestones_out_of_bounds");
                }

                foreach (string milestone in decision.Value.Milestones)
                {
                    if (!AllowedMilestones.Contains(milestone))
                    {
                        violations.Add("milestone_not_harness_aligned");
                    }
                }
            }
        }
    }
}