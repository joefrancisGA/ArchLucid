using static ArchLucid.Core.InfraEvidence.AnalyticalCapabilities.ResourceAnalysisCoverage;

namespace ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;

/// <summary>Joins real per-resource receipts to version-bound capabilities without scheduling or rerunning an engine.</summary>
public sealed class ResourceAnalysisCoverageEvaluator(AnalyticalCapabilityRegistry registry)
{
    private const string UnmappedDimension = "unmapped-resource";

    public Report Assess(Binding authorized, Inventory inventory, Engine engine, IEnumerable<Receipt> receipts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authorized);
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(receipts);

        if (inventory.Binding != authorized || !Valid(authorized))
            return new(null, Capture.Unknown, [], false);

        var registration = registry.Registrations.SingleOrDefault(row => row.Deployment.Release.Engine.Product == engine.Release.Engine.Product
            && string.Equals(row.Deployment.Release.Engine.Id, engine.Release.Engine.Id, StringComparison.OrdinalIgnoreCase));
        var dimensions = (registration?.Declaration.Rules ?? [])
            .Where(r => r.Provider == engine.Provider).GroupBy(r => r.ResourceType, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Select(r => r.SecurityDimension).Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal).ToArray(), StringComparer.OrdinalIgnoreCase);
        var proof = receipts.Where(r => r.Binding == authorized && r.Engine == engine)
            .ToLookup(r => (Key(r.ResourceId), Key(r.Dimension)));
        var duplicated = inventory.Resources.GroupBy(row => Key(row.Id)).Where(g => g.Count() > 1)
            .Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
        List<Cell> cells = [];

        foreach (var resource in inventory.Resources.OrderBy(r => r.Id, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(r => r.Id, StringComparer.Ordinal).ThenBy(r => r.Type, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(resource.Id) || duplicated.Contains(Key(resource.Id)))
            {
                cells.Add(new(resource, null, State.Unknown, Reason.AmbiguousInventoryIdentity, null, null));
                continue;
            }

            string[] checks = dimensions.GetValueOrDefault(resource.Type) ?? [UnmappedDimension];

            foreach (string check in checks)
            {
                var candidates = proof[(Key(resource.Id), check)].Take(2).ToArray();
                cells.Add(AssessCell(resource, engine, check, candidates));
            }
        }

        return new(authorized, inventory.Capture, Array.AsReadOnly(cells.ToArray()), true);
    }

    private Cell AssessCell(Resource resource, Engine engine, string dimension, Receipt[] receipts)
    {
        string? name = dimension == UnmappedDimension ? null : dimension;
        var receipt = receipts.Length == 1 ? receipts[0] : null;
        var assessment = registry.Lookup(new(engine.Release, engine.Provider, resource.Type, dimension,
            engine.Schema, engine.ModuleBuildId), receipt?.Observations);
        Cell Result(State state, Reason reason, int? count = null) =>
            new(resource, name, state, reason, count, assessment.Deployment);

        if (receipts.Length > 1)
            return Result(State.Unknown, Reason.AmbiguousReceipt);

        if (assessment.Applicability == AnalyticalCapability.Applicability.Unsupported)
            return Result(State.Unsupported, Reason.CapabilityUnsupported);

        if (assessment.Applicability == AnalyticalCapability.Applicability.NotApplicable)
            return Result(State.NotApplicable, Reason.ExplicitExclusion);

        if (receipt is { Execution: Execution.Failed or Execution.TimedOut })
            return Result(State.Failed, receipt.Execution == Execution.TimedOut ? Reason.TimedOut : Reason.ExecutionFailed);

        if (receipt?.Gap is EvidenceGap.PermissionDenied or EvidenceGap.IncompleteCollection or EvidenceGap.InvalidInput)
            return Result(State.Partial, receipt.Gap switch
            {
                EvidenceGap.PermissionDenied => Reason.PermissionDenied,
                EvidenceGap.InvalidInput => Reason.InvalidInput,
                _ => Reason.IncompleteCollection,
            });

        if (receipt is { Execution: Execution.Skipped })
            return Result(State.Unknown, Reason.Skipped);

        if (assessment.Applicability != AnalyticalCapability.Applicability.Applicable)
            return Result(State.Unknown, receipt is null && assessment.Reason == AnalyticalCapability.Reason.ApplicabilityFactUnknown
                ? Reason.NotRun : Reason.ApplicabilityUnknown);

        if (receipt is { Execution: Execution.Partial })
            return Result(State.Partial, Reason.ExecutionPartial);

        if (assessment.Evidence == AnalyticalCapability.EvidenceStatus.Missing)
            return Result(State.Partial, Reason.MissingEvidence);

        if (assessment.Evidence != AnalyticalCapability.EvidenceStatus.Complete)
            return Result(State.Unknown, Reason.UnknownEvidence);

        if (receipt is not { Execution: Execution.Completed })
            return Result(State.Unknown, Reason.NotRun);

        if (receipt.FindingCount is not int count || count < 0 || engine.ModuleBuildId is null)
            return Result(State.Unknown, Reason.InvalidOrUnboundReceipt);

        return Result(count == 0 ? State.EvaluatedWithoutFindings : State.EvaluatedWithFindings, Reason.VerifiedEvaluation, count);
    }

    private static string Key(string value) => value.ToLowerInvariant();

    private static bool Valid(Binding binding) => binding.Scope is not null
        && binding.EvidenceFingerprint is { Length: 64 } && binding.EvidenceFingerprint.All(Uri.IsHexDigit);
}
